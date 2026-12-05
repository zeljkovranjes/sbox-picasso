# Breen / `.csx` scripting reference

What a `.csx` script in this addon can and can't do. Sources, in order of authority:

1. **s&box engine source** — `Facepunch/sbox-public` @ `d25ddf2` (2026-11-20):
   `engine/Sandbox.Engine/Systems/Scripting/*`, `engine/Sandbox.Reflection/TypeLibrary/TypeLibrary.cs`, the scripting tests, and the official
   `game/addons/sandbox/Assets/tools/decals/DecalTool.csx`.
2. **Breen `1.0.0-rc.48`** (NuGet `Facepunch.Breen`; the version `Sandbox.Engine.csproj` references), decompiled with ilspycmd.
   Every language-feature row below comes from actually running that package (see "Language features").
3. Docs: <https://sbox.game/dev/doc/code/scripting/>, <https://sbox.game/dev/doc/code/scripting/script-files/>.

> **Your installed s&box (Steam build `26596378`, 2026-11-11) ships Breen `rc.14` and has no `.csx` support.**
> Update s&box before testing anything here.

---

## 1. Why `.csx`

A Workshop addon's code has to be `.csx`. When s&box loads one (`WorkshopItems.InstallItemAsync`), it:

- mounts the item's files and checks `metadata.json` against the game (`ParentPackage`);
- runs `ResourceLoader.LoadAllGameResourceAsync`, which publishes every `.csx` in the item.

Nothing on that path loads an assembly, and the test fixture's `ignored.dll` is never mounted
(`ScriptLoadingTests.WorkshopItems.cs`).

`.sent` still exists: Sandbox ships 39 of them. It's the spawn-menu entry (a prefab plus a title); the code behind it is now a `.csx` component.

## 2. File rules

| Rule | Detail |
|---|---|
| Location | Anywhere under `Assets/`. It's a `ScriptResource` (`AssetType Extension = "csx"`, uncompiled), and `.csx` files load before other uncompiled resources. |
| Load order | Within one load, all definitions are published first. Startup (top-level) statements then run in ordinal path order. |
| Hotload | Compatible edits keep instances and field values. Unchanged files keep their state and don't rerun startup code. A file that fails to compile keeps its last accepted version. |
| Cross-file | Files can use types and functions declared in other `.csx` files. |
| `name.server.csx` | Runs only on the original host and isn't replicated. Its source is still in the published package. |
| Multiplayer | The host replicates every ordinary `.csx` (including to players who join later). Clients can't load, replace or remove declarations. |
| Menu | Scripting is unavailable in the menu context. |
| Name clashes | A script type can't share a full name with a type already registered (engine, game, or a C# assembly). |

## 3. What's reachable (host APIs)

`TypeLibraryScriptResolver` limits scripts to the game's **TypeLibrary**, the same catalog ActionGraph and the inspector use:

- **Your own addon/game code and the Sandbox game's code** (all their types, e.g. `ToolMode`, `PlayerInventory` from DecalTool).
- **Engine types marked `[Expose]` / `[Library]` / `[ActionGraphInclude]`**, including subclasses of exposed bases (every `Component`).
  About 800 types; the list is in `breen-exposed-types.tsv`. That list was generated from the older installed build, so it's an approximation.
- **Intrinsic System and math types** (`TypeLibrary.IntrinsicTypes`):
  `object, Math, MathF, Random, Guid, DateTime, DateTimeKind`, all primitives and `string`, `Nullable<>, List<>, Dictionary<,>, HashSet<>, Array,
  IList<>, ICollection<>, IReadOnlyCollection<>, IReadOnlyList<>, IEnumerable(<>), IEnumerator(<>), Enumerable, IDisposable, Task, Task<>,
  CancellationToken(Source), Exception, AggregateException, JsonNode/JsonObject/JsonArray/JsonValue, ValueTuple<…>, MathX, StringToken,
  SafeStringBuilder (StringBuilder redirects here), BaseFileSystem, Logger, Vector2/3/4, Vector2Int/3Int, Rotation, Angles, Transform, Color, Color32,
  ColorHsv, Gradient, Curve, BBox, Ray, Line, Sphere, Capsule, Frustum, Rect, RectInt, Rect3D, Margin, RealTime, RealTimeSince/Until, RangedFloat,
  CurveRange, Length, TextFlag`, the UI style enums, and the inspector attributes (`Property, Range, Step, Title, Description, Icon, Group, Category,
  Order, Header, Space, Hide, ReadOnly, TextArea, Button, Spawnable, Tag, Alias, ClassName, RequireComponent, …`).
- **Restricted members:** `Array` exposes only `Length`; `IList<>` only `Count`.
  `Task` exposes only `IsCompleted / IsCompletedSuccessfully / IsCanceled / IsFaulted / Exception`.
  `Exception` exposes only its constructors, `Message`, `InnerException` and `GetBaseException`.
- **Always allowed:** `ToString / Equals / GetHashCode` on any receiver.
  Callback types `Action`, `Action<T>`, `Func<T>` and `Func<T,TResult>`; only their `Invoke` is callable.
- **Global statics** (`GlobalStaticTypes = GlobalGameNamespace`): `Log`, `Cookie`, `TypeLibrary`, so `Log.Info(…)` works unqualified.
- **Extension methods** (`ExtensionTypes`): `SandboxSystemExtensions` (e.g. `.IsValid()`, `.Clamp()`, `.UnsignedMod()`), **LINQ (`Enumerable`)**, `MathX`, and `SandboxGameExtensions`.
- **Implicit usings** for scripts that use networking codegen: `System, System.Collections.Generic, System.Linq, System.Threading.Tasks, Sandbox`.
  DecalTool also calls `Input`, `Sound`, `Game.Random`, `Time`, `MathX` and `Rotation` with no `using`.
- **Never reachable:**
  - members whose signature involves a ref struct or by-ref, i.e. `Span<T>` APIs and `ref` returns (`IsScriptSafe`);
  - `TaskSource.WaitAll` / `WaitAny`;
  - anything that isn't in the catalog: no reflection beyond TypeLibrary, no `System.IO`, no threads, no `Process`.

Inheritance: a script class can derive from **one** registered, non-sealed host class (e.g. `Component`, `ToolMode`, `GameObjectSystem`), and can override
public and **protected** virtuals (`GetBaseMembers`). Overriding `OnUpdate` / `OnFixedUpdate` / `OnPreRender` subscribes the class to those updates the same way the C# generator does.

## 4. Attributes

| Attribute | In `.csx` |
|---|---|
| `[Property]`, `[Range]`, `[Step]`, `[Title]`, `[Icon]`, `[Group]`, etc. | ✅ inspector metadata works (see DecalTool) |
| `[Sync]`, `[Rpc.Broadcast]`, `[Rpc.Host]`, `[Rpc.Owner]` | ✅ in named `.csx` files; the addon compiler's codegen runs over them (`ScriptSystem.CodeGeneration.cs`) |
| `[Change]`, `[ConVar]`, `[ConCmd]`, any other `[CodeGenerator]` attribute | ❌ rejected: "requires C# code generation and is not supported on script declarations" |
| `[Local]`, `[Global]` on top-level fields | ✅ persist across runs in the local store / `Game.Scripting.Globals` |

> The docs page says to put `[Sync]`/RPC on a C# base class. The current engine source and DecalTool show them working directly in `.csx`.

## 5. Language features (tested, Breen rc.48)

Tested by running each snippet through `Breen.ScriptSystem` with `DefaultResolver`.
Host types differ in s&box (section 3), but the language surface is the same.

**Works**

| Area | Supported |
|---|---|
| Basics | `var`, all numeric types, `decimal`, `char`, hex/`L`/`UL` literals, compound ops (`+= <<= ^= %=`), ternary, `default` |
| Strings | interpolation incl. format (`$"{n:00}"`), raw `"""…"""`, verbatim `@"…"`, escapes (careful with `\0`: a local `"a\0b"` keeps its NUL (Length 3), but PicassoCloudKeys' `const string Label = "picasso-cloud-v1\0"` lost it in the game while real .NET kept it (found 2026-12-03). Keep NULs out of `const` strings) |
| Null | `??`, `??=`, `?.`, `is null` / `is not null`, `as`, explicit casts, `is T name` (type pattern) |
| Control flow | `if`, `for`, `while`, `do`, `foreach` (incl. `Dictionary` → `kv.Value`), `break`/`continue`, `switch` with constant/string/enum cases, switch **expression** with constant arms |
| Errors | `try`/`catch (T e)`/`finally`, `catch … when (…)`, `throw new …`, `using (…)` statement, `using var` declaration (inside a block) |
| Functions | top-level and local functions, expression bodies, recursion, `out` params **on script functions**, named args, `params` on host calls |
| Lambdas | `x => …`, closures, nested lambdas, `Action`/`Func`, method groups (`Func<int,int,int> f = Math.Max`), lambdas passed to host methods (`List.Sort((a,b)=>…)`) |
| LINQ | `Enumerable.Where(list, x => …)` static form; `list.Where(...)` extension form works in s&box (its ExtensionTypes include `Enumerable`) |
| Collections | arrays (`new int[]{…}`, `new int[n]`, `int[,]`, jagged), `List<T>`/`Dictionary<K,V>` with collection and index initializers, object initializers, target-typed `new()`, anonymous types |
| Types | `class` (fields, ctors, auto-props, `{ get; private set; }`, computed props, prop initializers, expression-bodied members, `protected`, `sealed`, private ctors), `static class`, `static readonly` and `const` fields, `enum` (incl. flags ops), inheritance from script **or** host classes with `virtual`/`override`/`base.X()`, implementing host interfaces. `struct` only in one-off scripts (`CreateScript`), **not in `.csx` files** |
| Async | `async Task` / `async Task<T>` named functions awaiting a statically known `Task`. In s&box, continuations resume during the game tick (≤100 per tick). Use `Component.Task.DelaySeconds(…)` etc. (`TaskSource`). Start one with `var task = Work();`: a task discarded with `_ = Work();` never runs (no error), seen 2026-11-28 |
| Top level | `static int n = 0;` keeps its value between runs |

**Does not work** (with the error code you'll see)

| Feature | Code |
|---|---|
| `interface` declarations, `abstract` classes, generic classes/methods, nested types, `record`, `event`, indexers, operator overloads | `SCR_SYNTAX` / `SCR_TYPE` |
| Instance `readonly` fields, mutable `static` fields in classes (use `static readonly`/`const`, or a top-level `static`) | `SCR_SYNTAX` |
| `this(…)` constructor chaining, optional/default parameters, `in`/`params`/`this` parameters | `SCR_TYPE` / `SCR_SYNTAX` |
| Tuples `(1, 2)` and deconstruction | `SCR_SYNTAX` |
| Pattern matching beyond `is T x`: relational (`is > 1 and < 10`), property (`is { Length: 3 }`), `switch` patterns / `when` guards | `SCR_SYNTAX` / `SCR_SWITCH` |
| `out var` / `ref` on **host** methods (e.g. `int.TryParse(s, out var v)`) | `SCR_BIND` |
| Collection expressions `[1, 2, 3]`, index-from-end `a[^1]` | `SCR_SYNTAX` |
| `nameof`, `typeof(...)` in expressions (only allowed inside attribute arguments), `checked`, `lock`, `goto`, `yield`, LINQ query syntax, `unsafe`, `dynamic` | `SCR_SYNTAX` |
| `delegate (…) { }` anonymous methods, `async` lambdas, `async void`, top-level `await`, `Task.Yield()` | `SCR_SYNTAX` / `SCR_ASYNC` |
| `using` aliases / `using static` | `SCR_SYNTAX` |
| Modifiers on top-level variables (other than `static` with type + initializer) | `SCR_SYNTAX` |

**`.csx` files specifically** (named files in one shared module; tested with `ScriptModule.ApplyBatch`):

| Feature | Result |
|---|---|
| Cross-file references to classes, enums, static functions | ✅ |
| `namespace` (block or file-scoped) | ❌ "Cannot declare namespace in script code". Every type is global, so names must be unique against the game's own types too |
| `partial` class split over files | ❌ "'P' is declared in both 'p1.csx' and 'p2.csx'" |
| `struct` | ❌ "Shared modules support class and enum declarations; put shared structs in host code" |
| Get-only auto property `{ get; }` | ❌ use `{ get; private set; }` |

## 6. Limits and runtime errors

| Limit | Value | Error |
|---|---|---|
| Instructions per entry (s&box) | 10,000,000 (runaway guard) | `SCR_BUDGET` |
| Nested script function calls | 128 | `SCR_RECURSION` |
| Nested script invocations (`Game.Scripting` re-entry) | 32 | `InvalidOperationException` |
| Inheritance depth / nested struct layouts | 128 | `SCR_TYPE` |
| Thread | Owning game thread only | `InvalidOperationException` |

Runtime failures surface as coded diagnostics with file/line:

| Error | Code |
|---|---|
| member access on null | `SCR_NULL` |
| divide by zero | `SCR_EXECUTION` |
| `throw null` | `SCR_EXECUTION` |
| overload not found | `SCR_BIND` (the message lists the approved signatures) |

## 7. Minimal component

```csharp
// Assets/scripts/spinner.csx
public sealed class Spinner : Component
{
	[Property, Range( 0f, 720f )] public float Speed { get; set; } = 90f;
	[Sync] public bool Spinning { get; set; } = true;

	protected override void OnUpdate()
	{
		if ( !Spinning ) return;
		WorldRotation *= Rotation.FromYaw( Speed * Time.Delta );
	}

	[Rpc.Broadcast]
	public void Toggle() => Spinning = !Spinning;
}
```

## 7b. UI in `.csx` (tested in the editor, 2026-11-21, engine 26.11.10a)

There is no Razor: `.razor` is compiled by C# codegen, and `.csx` has none. Build panels in code and keep the styles in `.scss` assets.

| What | Result |
|---|---|
| `class X : Panel` building children in its constructor (`AddChild<Panel>("cls")`, `new Label(…)`, `AddClass`, `SetClass` in `Tick`) | ✅ |
| `StyleSheet.Parse(text)` / `StyleSheet.Load("/path.scss")` (live reload) | ✅ (Parse tested here, Load by the engine's `ScriptStyleSheetTests`) |
| `new Sandbox.UI.Button(text, icon, action)` with a lambda or method group; `AddEventListener("onclick", Method)` | ✅ |
| `Button` without the namespace | ❌ binds to `Sandbox.Mapping.Button` even with `using Sandbox.UI;`. **Qualify `Sandbox.UI.Button`** |
| `class X : PanelComponent`, overriding `OnTreeFirstBuilt` | ✅ |
| `[InspectWindow.Tab, Title(…), Order(…)]` on a script panel (a tab in Sandbox's C-menu window) | ✅ attribute lands on the type |
| `[InspectWindow.Tab<SpawnMenuHost.HostOnly>]` (generic attribute) | ❌ "Permission to script class metadata was revoked" |
| Own `SpawnMenuHost.ISpawnMenuCondition` (static abstract `IsVisible`) | ❌ interface member not supported. Show or hide inside the panel instead |

**Sandbox's own controls** (`game/addons/sandbox/Code/UI/Widgets`, plain C# panels) work from `.csx` (tested 2026-11-21):

| Control | Use from `.csx` |
|---|---|
| `UIButton` | `var b = AddChild( new UIButton() ); b.Text = …; b.Icon = …; b.AddEventListener( "onclick", Method );` |
| `UIDropdown` | `Items = new List<UIDropdown.Item> { new UIDropdown.Item( label, value, null ) }` (pass the third argument), `ValueChanged = value => …` |
| `UISheet` | `Target = settingsObject; PropertyFilter = UISheet.PropertiesAndButtons; Rebuild();`. A script class's `[Property]` members become Sandbox rows: `float` + `[Range]` gives a `UISlider`, `bool` a `UICheckbox`, `Color` a `UIColor` |
| Theme | `@import "/UI/Theme.scss";` in our `.scss` gives Sandbox's palette and mixins (`@include ui-section`, `ui-block`, `ui-scroll`, …) |

Also available, not yet tested: `UIModal.Show/Prompt/Confirm`, `UISlider`, `UICheckbox`, `UIColor`, `UIVector`, `UIEnumControl`, `UISeparator`, `UIHintLabel`, `UIResourceGrid`.

**Gotchas found building the menu** (2026-11-21):

| What | Detail |
|---|---|
| Simple names bind to the wrong type | `Button` → `Sandbox.Mapping.Button`, `Stage` → `Sandbox.Rendering.Stage`. Write `Sandbox.UI.Button`, `GameObjectSystem.Stage`. A member named like a type shadows it: a `Rotation` property made `Rotation.From` fail; don't name members after types. |
| Not reachable from scripts | `Application`, `Sandbox.UI.InputFocus`, `ClothingContainer` ("Name '…' is unavailable"). Dress a body with a `Dresser` component (`Source = LocalUser`) instead. |
| `static readonly` arrays in a script class | Threw in the type initializer on hotload. Use instance fields. |
| Host interfaces with `ref` parameters | Can't be implemented (`IHudEvents`, `IPlayerEvents.OnMove`). |
| Script compile errors | Show as console **warnings** (`[Generic] Warn: <file>(line,col): …`), not in `Game.Scripting.Diagnostics`. Watch the console. |
| File watcher under Proton | New and edited `.csx` files were sometimes not picked up. `touch` the file, or publish all scripts in one `Game.Scripting.LoadFiles` batch: files that depend on each other fail when loaded one at a time ("would invalidate the structural dependencies"). |
| Stylesheets under Proton | An edited `.scss` loaded with `StyleSheet.Load` kept serving its old cached rules (new rules simply missing, no error) until the file was `touch`ed. |
| `border-image` slice | A percentage slice (`33%`) is taken of the texture's size, unknown while an SVG loads: each corner drew the whole image. Give the slice in the image's pixels (`40px`). `round` squeezes every repeat to the border's width (thin stripes); `stretch` draws the edge's artwork once along its length. |
| A lambda in a loop over a script class's list | `x => Use( list, x )`, with `list` taken from a script object's property, failed with "The lambda requires a compatible delegate signature". Give the local an explicit type and the lambda an explicit delegate (`System.Action<float> f = …`). |
| Not reachable from scripts (more) | `Sandbox.Mounting.Directory`, `ResourceLibrary`, `ModelMorphs` (use the renderer's `Morphs.Names`), `CookieContainer.Get/Set/GetString/SetString` (use `FileSystem.Data` + `Json`). |
| `UISheet` without a target | Rebuilds its `body` child empty on its first tick; put hand-built groups in the sheet itself. |
| Comparing objects | `a == b` / `a != b` on panels fails at run time ("Binary '==' is unavailable on PicassoSlider"), and `ReferenceEquals` is unavailable too. Compare something else: `HasHovered` (the clicked one), or a unique name. |
| `Panel.ScreenMousePosition` | Compiles, then fails at run time ("Name 'ScreenMousePosition' is unavailable"). Use the panel's `MousePosition` (local, screen pixels) or `Mouse.Position`. |
| `out` arguments, `CultureInfo` | `float.TryParse( …, out var x )` doesn't compile (out only on script methods), and `System.Globalization.CultureInfo` is unavailable. Pass numbers between our own code as integers (e.g. hundred-thousandths). |
| `x?.Invoke( … )` as a lambda body | "A void lambda requires a statement expression". Use a block: `() => { if ( x is not null ) x( … ); }`. It works fine as a statement in a method. |
| Mouse drags | The pressed panel keeps getting `onmousemove` wherever the mouse goes, with `e.HasShift`/`e.HasCtrl` current on each event; `onmouseup` ends it. Events bubble to parents (`Parent.OnEvent`), so a page's `OnMouseDown` sees presses on its children. |
| `DebugOverlay` in play | `Scene.DebugOverlay.Line( a, b, color, overlay: true )` draws in the game view (one frame at duration 0); fine for brief in-world highlights. |
| Drawing lines on screen | `camera.Hud` (HudPainter) is unavailable to scripts, and `camera.BeginHud()` fails ("Scoped values require typed execution": `Painter` is a ref struct). `Sandbox.UI.PanelTransform` is unavailable too. A thin panel turned with `Style.Set( "transform", "rotate( Ndeg )" )` works; cache the strings. |
| `border-image` nine-slice | Uniform px slices worked for a stretched frame, but on small tags each corner slice drew the whole image shrunk, and per-side widths drew the slices offset from the box. For small fixed shapes use `background-image` with `background-size: 100% 100%` instead. |
| `.label` selector | Also matches the engine's `Label` control, so a rule for your own `.label` panel styles the text inside it too. Use another class name. |
| Backgrounds and padding | A panel's background image starts at its padding edge and wraps round; keep padding off a panel whose background is a drawn shape. |
| Hiding the weapon crosshair | Add `"ui"` to the camera's `RenderExcludeTags`: `BaseCombatWeapon.DrawHud` skips such a camera, and nothing else in the engine reads that tag. `IHudEvents` (the game's way) can't be implemented by scripts. |
| 3D to screen | `Scene.Camera.PointToScreenPixels( worldPos )` is in the camera's viewport pixels; multiply by a panel's `ScaleFromScreen` for UI units. Bone positions: `renderer.SceneModel.GetBoneWorldTransform( name )`. |
| `out` on script methods | Declared fine, but calling one (`Foo( a, out var b )`) from a loop failed to compile: "A call with ref or out arguments needs a receiver and value arguments whose types are known here". Return values instead. |
| Model attachments | `model.Attachments.All` is unavailable. Ask the renderer: `renderer.GetAttachment( name ).HasValue`. Bone names: `model.BoneCount` + `model.GetBoneName( i )`. |
| Delegates over engine structs | `System.Action<Vector3, …>` is an unavailable type ("requires unavailable type"); a component holding one may only report "would invalidate the structural dependencies". Delegates over script classes work: pack the values into a small class (`System.Action<PicassoCalloutFocus>`). |
| Naming methods like the engine's | A script `Focus( int )` on a `Panel` subclass (overloading `Panel.Focus()`) broke the reload with only "would invalidate the structural dependencies". Use names the engine type doesn't have. To find which file a structural error comes from, load the batch without one folder or file at a time. |
| Get-only auto-properties | `public List<string> X { get; } = …` doesn't compile in script classes ("Only instance get/set auto-properties are supported"); use `{ get; set; }`. |
| Materials | `Material.Load( path )?.CreateCopy()`, `Set( name, float / Color / Texture )`, `GetTexture( name )`, `GetFeature` / `SetFeature`, `Texture.Transparent` all work. `Material.Flags` is unavailable: find materials by name. `Model.GetMaterials( materialGroup )`, `MaterialGroupCount` and `GetMaterialGroupName( i )` work, so a part's material can be found among the shown skin's. `renderer.SetMaterialOverride( material, target )` replaces every material flagged `target` (the citizen: `"face"` for heads, `"skin"` for the body, `"eyes"`); `null` clears it. A body-group choice exposes only `Name` and the mask. |
| Undeclared names | A script that uses a field or member that doesn't exist (a declaration lost in an edit) still compiles; the line fails only when it runs ("Name '_x' is unavailable in this scope", or "GetMember 'X' is unavailable on T for these arguments"), and the runtime rebinding that follows invalidates every script closure alive: event listeners and `System.Action`s then throw "The script closure is no longer current". After an edit, check each new name is declared before blaming hotload. |

## 7c. Meshes, bitmaps and textures (tested for Paint, 2026-11-21, engine 26.11.10a)

| What | Result |
|---|---|
| `Model.GetVertices()` / `GetIndices()` | ✅ The full-detail meshes only (every mesh whose `LodMask` has bit 1), concatenated in mesh order, indices already offset to the joined vertex array. `Vertex.Position`, `Normal`, `TexCoord0` (a `Vector4`, u/v in x/y; u/v can run outside 0..1 and wrap) read fine. The citizen human male: 51,950 vertices, 294,060 indices. |
| `Model.MeshInfo` | ✅ Per mesh: `Name`, `Vertices`, `LodMask`, `MeshGroupMask` (which body-group choices show it: a renderer draws it when this shares a bit with `renderer.BodyGroups`), `DrawCalls` (`StartIndex`, `Indices`, `BaseVertex`, `Material`). `StartIndex`/`BaseVertex` are 0 per mesh: offset them yourself by summing the earlier full-detail meshes. `Model.GetIndexStart( n )` etc. only describe the first mesh. |
| Bone bind pose | `Model.GetBoneTransform( i )` is the bind pose in model space (same as `Bones.GetBone( name ).LocalTransform`). `renderer.SceneModel.GetBoneWorldTransform( i )` is the posed bone. `Transform.PointToLocal` / `PointToWorld` / `UniformScale` work. |
| `ImmutableArray<T>.Length` | ❌ "GetMember 'Length' is unavailable on ImmutableArray`1" (e.g. `Model.Materials`). Use `foreach`, `.Count()` or `.ToList()`. |
| `renderer.Materials.SetOverride( i, m )` | ❌ "Call 'SetOverride' is unavailable on MaterialAccessor" (the type is `Sandbox.Engine.MaterialAccessor`). Override by target with `SetMaterialOverride( m, "skin" )`. |
| `renderer.MaterialOverride` with target overrides | Setting `MaterialOverride` and then `SetMaterialOverride( m, target )` drew none of the target override: don't mix them. |
| Translucent materials | `Material.Create( name, "shaders/complex.shader" )` + `SetFeature( "F_TRANSLUCENT", 1 )` still drew opaque. A copy of a compiled translucent `complex` material works: the citizen's hair caps (`models/citizen_clothes/hair/hair_longbob/textures/hair_longbob_cap.vmat`), lit, `g_tColor`'s alpha as the opacity. |
| A copy over the same mesh | A `SkinnedModelRenderer` with the same model, `BoneMergeTarget` = the body, and a translucent material draws over the body (or over another bone-merged copy of it) with no z-fighting. Over a *different* mesh in the same place (clothing that brings the legs' skin) it streaks: copy that renderer instead. |
| `Bitmap` | ✅ `new Bitmap( w, h )` (RGBA8888, unpremultiplied), `Clear`, `GetPixel`/`SetPixel`, `GetPixels()` (`Color[]`), `GetPixels32()`, `SetPixels( Color[] )`, `SetFill`/`SetPen`/`SetAntialias`, `DrawRect`/`DrawCircle`/`DrawPolygon( Vector2[] )`, `Resize`, `ToPng()`, `Bitmap.CreateFromBytes( png )` (round-trips alpha exactly), `ToTexture( false )`, `Dispose`. `SetBlendMode` does nothing (commented out in the engine). |
| `Texture` | ✅ `Texture.Create( w, h ).WithData( byte[] ).Finish()`, `texture.Update( bitmap )` (whole texture). The `Update( ReadOnlySpan<…> )` overloads are out of reach (spans). |
| `byte[]` in JSON | `Json.Serialize` writes a `byte[]` property as base64 and `Json.Deserialize` reads it back. `"text".Md5()` works. |
| Instruction budget | A plain loop over 294,000 indices calling `Math.Min` twice ran out of the 10,000,000 instructions; so did comparing two 262,144-pixel `Color[]` arrays in one run. Budget big loops over frames, or count pixels from C# (`Game.Scripting.Run<Color[]>( … )` hands the array out). |

## 7d. Found building Effects (tested 2026-11-21, engine 26.11.10a)

| What | Result |
|---|---|
| `Equals` on script objects | ❌ "Call 'Equals' is unavailable on PicassoFxShape" (so `==`, `ReferenceEquals` and `Equals` are all out for script classes). Give objects an `int Id` to tell them apart. |
| `switch` on a `List<int>` item | ❌ "A switch requires a statically known integral, bool, string, or enum value". Copy it into a typed local first (`int kind = list[i]; switch ( kind )`). The same error comes from a `var` whose type came from a mixed-type call such as `Math.Clamp( someDouble, 0, 1 )`: pass same-typed arguments (`0.0, 1.0`) and type the local. `int[]` items and `int` parameters switch fine. |
| Interpreter cost | A `for` loop of 400,000 iterations with a small `switch` and two array writes ran out of the 10,000,000 instructions (200,000 fit): ~25–50 instructions an iteration. A stack VM written in `.csx` costs ~125 instructions per interpreted instruction (40,000 fit, 80,000 didn't). Budget interpreted code accordingly. |
| `LineRenderer` | ✅ `UseVectorPoints`, `VectorPoints` (a `List<Vector3>`, items set in place), `Color = Color.Red` (implicit `Gradient`), `Width = 2f` (implicit `Curve`), `Face = SceneLineObject.FaceMode.Cylinder`, `StartCap`/`EndCap = SceneLineObject.CapStyle.Rounded`, `Additive`, `Opaque`, `Lighting`, `CastShadows`. ❌ `Loop` ("SetMember 'Loop' is unavailable"): repeat the first point. Several `LineRenderer`s on one object work. |
| `TrailRenderer` | ✅ `LifeTime`, `Width` (float), `Color` (a `Gradient` built with `new Gradient()`, `AddColor( t, c )`, `AddAlpha( t, a )`), `MaxPoints`, `PointDistance`, `Emitting`. ❌ `Additive` (it has `BlendMode` instead). |
| `ParticleEffect` by hand | ✅ `Lifetime = 1000000f` (implicit `ParticleFloat`), `ApplyColor/ApplyAlpha/ApplyShape/ApplyRotation = false`, `StartVelocity = 0f`, `Emit( position, 0f )` returns the `Particle`, whose `Position`, `Velocity`, `Size` (Vector3), `Color`, `Alpha`, `Angles` can be set every frame: a sprite pool driven from script, no emitter. `ParticleSpriteRenderer.Sprite = Sprite.FromTexture( Texture.Load( "textures/particles/base_sprite.vtex" ) )`; `textures/particles/flame/ember.vtex` and `textures/beams/soft.png` also load. |
| Dev models | `models/dev/box.vmdl` is 50 units a side, `models/dev/sphere.vmdl` 64 across; a `ModelRenderer` with `Tint` and `RenderType = ShadowRenderType.Off`. |
| Generic methods | ❌ in script declarations (`static T Parse<T>( … )`); calling host generics (`Json.Deserialize<MyType>`) is fine. |
| Raw string constants | ✅ a `const string X = """ … """;` field (indented raw literal) in a script class. |
| One-off scripts with classes | `Game.Scripting.Run<T>( src )` compiles class declarations but can't make them: "The script type is not registered with an active host". |
| Compile-checking without publishing | `Game.Scripting.Analyze( allFilesConcatenated, null ).Diagnostics` reports parse and binding errors (each with a character `Span`) for a set of script files without publishing them. The editor's file watcher publishes every saved `.csx` at once, so write work in progress outside `Assets/` and copy a set in once it analyzes clean. |
| `LoadFiles` | Can return `success=False published=True`: the files that compiled were published, the others kept their last version. `play_start` republishes from the mounted files, dropping anything only given to `LoadFiles`. |

## 8. Running scripts from C# (`Game.Scripting`)

| API | Use |
|---|---|
| `Run<T>(src)` | One-shot expression; throws `Script.ScriptException` |
| `CreateScript(src, store?)` then `.With(name, v).RunAndReturn<T>()` / `SetArgument` / `Compile()` / `LastError` | Reusable script with named inputs |
| `CreateStore()`, `Globals.Get/Set<T>` | Persistent `[Local]` / `[Global]` values (not saved to disk, not networked) |
| `LoadFile(path, src)`, `RemoveFile(path)`, `LoadFiles(dict)` | Host-side named-file edits. Results are `FileLoadResult { Success, Published, RequiresReload, Diagnostics }` |
| `Analyze(src, inputs)` | Editor completions, diagnostics and signature help without running anything |

## 9. Found building the Dresser, outfits and the workshop (2026-11-21, engine 26.11.10a)

| What | Detail |
|---|---|
| Cloud services | `Sandbox.Services.Database` compiles in a `.csx` file (with `using Sandbox.Services;` or qualified) but fails at run time: "Name 'Database' is unavailable in this script module". `Database.Record` / `Database.Page` are unavailable even at compile time (fields, `await` results). `Storage`, `Http`, `Sandbox.Services.*` in `Game.Scripting.Run` are unavailable. The Sandbox game's own types are reachable (`SpawnlistData`), but its publishing needs `Storage.Entry`. No route to the Steam Workshop or the cloud database from scripts. |
| Steam ids | `SteamId` can't become a `long` (`.Value`, casts, `new SteamId(…)` unavailable). `ToString()` works; `Connection.All` / `Connection.Local.SteamId` / `DisplayName` work; `Game.Overlay.ShowPlayer( connection.SteamId, "workshop" )` works (a connected player's id only). |
| Time and ids | `System.DateTime.UtcNow.Ticks` and `System.Guid.NewGuid()` work; `System.DateTimeOffset` is unavailable. |
| Awaiting | `Task.Delay` and `GameTask.DelaySeconds` aren't awaitable from a static method; a component's `Task.DelaySeconds` is. `await` inside `try`/`catch` isn't supported. Fields of type `Task<…>` over an unavailable type make the class unavailable. |
| Networking | `[Rpc.Host]` / `[Rpc.Broadcast]` on a script component, `Rpc.Caller` (a `Connection`), `GameObject.NetworkSpawn()`, `Networking.IsActive` / `IsHost` all work. |
| Delegates in another object | `other.Callback( x )` (a delegate held in another object's property) fails: Breen reads it as a method. Copy it to a local first, or call `.Invoke( x )`. |
| `Panel.OnButtonEvent` | Overriding it makes the panel's type unavailable ("requires unavailable type"). `OnButtonTyped` works and gets every key; `Input.Keyboard.Down( "shift" )` reads held modifiers. |
| Mesh data | `Model.MeshInfo.Meshes[i].DrawCalls[j]` (`StartIndex`, `Indices`, `BaseVertex`, `Vertices`, `Material`) and `LodMask` work. `GetVertices()` and `GetIndices()` hold the most detailed level's meshes (`LodMask & 1`), every body-group variant, in `Meshes` order (the human male: 51,950 vertices, seven heads among them). Index values are absolute into `GetVertices()`; `BaseVertex` is 0 and `StartIndex` isn't always set (0 on the beard), so a draw call's indices start at the running sum of `Indices` over the level's draw calls. `Model.TryReadDrawCall` / `GetLodDrawCallRange` (out arguments) and `Vertex.BlendIndices` / `BlendWeights` are unavailable. `new ModelBuilder().AddMesh( mesh ).Create()` with `new Mesh( material )`, `CreateVertexBuffer<Vertex>( n, Vertex.Layout, list )`, `CreateIndexBuffer( n, ints )` work. |
| Vertex normals | The human citizen's stored `Vertex.Normal` is unreliable (about 60% point out of its head; 94% on the citizen). Work normals out from the triangles. |
| Materials on a renderer | `renderer.Materials` (`MaterialAccessor`): `Count`, `GetOriginal`, `HasOverride`, `SetOverride( int, Material )` are unavailable. `renderer.MaterialOverride` (whole model) and `renderer.SceneObject.Attributes.Set( name, value )` work. `HighlightOutline` (Color, Width) works. |
| Budget | A full nearest-bone pass over the human body's vertices ran past the 10M instruction budget; sample at most a few thousand vertices per frame. A grid lookup over plain `float[]` arrays costs about 3k instructions (some 1,600–3,200 fit a frame beside other work); a method call per grid cell over ~10k cells is several million. Split heavy work into stages, one a frame. |
| Script constants | A host constant can't start a script `const` (`const ulong All = ulong.MaxValue;` fails): use a field. |
| Hotload | Every reload (also the file watcher publishing a saved file) breaks delegates the engine holds into script code: `GameObjectSystem.Listen` callbacks then throw "Unable to upgrade delegate methods without declaring types" every frame (the editor stalls), and an RPC component's type initializer throws the same. Guard `Listen` with `if ( scene.IsEditor ) return;`. Stopping play first is not enough: the Sandbox game's directory (`Permissions::_declaredFor].Directory.systemsById[]._value.disposables[].action`) and the GameMenu keep every scene system, with its `Listen` delegates and any delegate stored in a field, across play stops, so a reload with play stopped still breaks them and only an editor restart clears it (2026-11-28). Land script changes with play stopped, then restart the editor; never keep a lambda or method delegate in a field of a system or anything it owns (pass the object). Published addons load once and are unaffected. |
| Editor boot loads the Workshop copy | The owner is subscribed to Picasso's own Workshop item (3847505906, installed under `steamapps/workshop/content/590830/`). Booting facepunch.sandbox loads every subscribed addon left enabled after the local project, and its scripts replace the local ones at the same paths; files only local stay (2026-12-05). A booted editor so runs the published scripts until `cycle.sh` reloads from disk, and a local-only file that names something the published copy lacks or keeps private stops that load: "Call 'PicturePath' is unavailable on PicassoFxSpriteDrawer for these arguments" (private in the published copy), "GetMember 'RecentVersion' is unavailable on PicassoScenesPage", logged about two minutes into the boot. It is not a code fault: `check.sh` compiles the same merge and lists it as `warning: boot:`. Publishing clears it, and so does turning the addon off: `sbox/config/workshop-addons.json` key `facepunch.sandbox.3847505906` with Value `"false"`. That file is shared with the normal launch. |
| Class names in stylesheets | A page's `.bar` rule also matched the `.bar` inside `PicassoSlider`; prefer specific class names on page-level panels. |
| `run_csharp` | The editor's `run_csharp` runs inside the editor process: environment variables set for the CLI don't reach it. Script types are reachable only through `Game.Scripting.Run` (a bare `PicassoDresserSystem` doesn't compile there). It may `await Task.Delay`. |
| Case-twin folders (Linux) | Steam on a case-sensitive file system can install `hat/beanie/models` and `hat/Beanie/Models` side by side; lookups take the lowercase one, so files only in the other fail to load (144 of 194 `_m_human` clothing models here; the Sandbox game logs "… is invalid, removing"). Copying the missing `_c` files into the lowercase twin fixes it after an editor restart. |
| A second editor | A second editor in the same Proton prefix as a Steam-launched one (inside the Steam runtime container) crashed with a stack overflow in `WidgetUtil.CreateSwapChain`. Running it in its own prefix (`compatdata/picasso-editor`, Windows .NET copied in) works. |
| Cookies | `Game.Cookies` (`CookieContainer`) is unavailable to scripts: `Get<T>`, `GetString` and `SetString` are refused ("unavailable on CookieContainer"). Use `FileSystem.Data`: it writes to the game's data folder (`data/facepunch/sandbox/`), where the engine also keeps `cookies.json` and where the Player Model Selector keeps its drafts. |
| Weapons | `PlayerInventory.ActiveWeapon` (a `BaseCombatWeapon`) and its `WorldModel` are reachable. `ModelRenderer.SetMaterial( material, triangle )` overrides the draw call holding that triangle on a live, animated renderer (no rebuild); `GetMaterial( triangle )` returns that override (null when none); `ClearMaterialOverrides()` clears. `renderer.Materials` (`MaterialAccessor`) is unavailable. `SceneObject.SetMaterialOverride( material, attribute, value )` runs. |
| Services (re-probed 2026-11-24) | `Sandbox.Services.*` types exist in the engine (Database, Stats, Leaderboards, Reports, Players.Profile, ...) but every one is unavailable to scripts: "Input or type 'Sandbox' is unavailable while resolving 'Sandbox.Services.Database'". The workshop stays host-side, its share records kept under the database's 128 KB row cap so they could move there. |
| Script base classes | A class derived from a script class fails to load ("Could not load type") if its base has any member whose signature names a script type: keep a script base class's members to engine types. A script class can't pass constructor arguments to a script base class. |
| `switch` labels | Labels can't be `const string` fields, only literals (or integer consts); and `switch` needs a typed local (not a `var` from a mixed-type call). A local `const` inside a method breaks the whole batch. |
| Sorting | `list.Sort( lambda )` on a list of script objects doesn't compile ("ambiguous"): sort by hand or by keys. |
| Name hiding | A member named `System` hides the `System` namespace (`System.Action` stops binding). |
| Targeted RPCs | `using ( Rpc.FilterInclude( connection ) ) { SomeRpc(); }` and the predicate form work: send to chosen clients instead of broadcasting. |
| Static members | Script fields must be instance, `const` or `static readonly` (a plain `static` field fails: "Field declaration with modifiers 'static' is not supported"), and properties must be instance ("Properties require valid instance modifiers" stops the whole project publishing). Static methods are fine. The offline compile check (`/tmp/breenui/check.sh`) misses the property case: only the editor's reload reports it. |
| Transforms in hot loops (2026-11-28) | A `Transform` a script method returns, or one written into a `Transform[]`, is copied onto the heap (128 bytes each); reading `tarr[i].Position`, a local `Transform` and `t.PointToWorld( v )` cost nothing. Keep per-frame bones as `Vector3[]`/`Rotation[]` parts and work `PointToWorld` out as `position + rotation * (local * scale)` (the engine's own formula). A script method call costs about 0.2 µs, ten times an inline `Vector3` operation. |
| Large structs that cost heap (2026-11-28, FxPlus5, measured per call in `run_csharp` lambdas) | Big value types (`Transform`, `Vertex`, `SceneTrace`, `SceneTraceResult`) live on the heap whenever Breen needs a slot for them; `Vector3`, `Vector4`, `Rotation`, `Color`, `Angles`, `BBox` don't. A `Transform` local declared without a value (`Transform w; if ( … ) w = a; else w = b;`) or assigned twice: 64 to 448 B a call (every Transform expression after it is copied too); one `var` each branch, never reassigned: 0. `new Transform( … )` given to a scene object's `Transform`: 128 B (set `Position`/`Rotation` instead: 0). `Scene.Trace.Ray( a, b ).….Run()`: 1.5 to 2.8 KB a trace (each chained call copies the builder); a builder kept in a field or captured local and `kept.Ray( a, b ).Run()`: 0. A script method returning a `SceneTraceResult` copies it: read the result where it is run. `new Vertex()` with fields set: 288 B, an array element's fields set: 1.2 KB, `new Vertex( p, n, t, uv )`: 96 B, every `AddVertex` (it takes `in Vertex`). `foreach` over a `List<T>`: 40 B (the enumerator is boxed; arrays are free): use `for`. Free: `GpuBuffer<Vector4>( n, GpuBuffer.UsageFlags.Structured, name )`, `SetData( list, 0 )`, `List<Vector4>` items set, `Attributes.Set( name, buffer )`; per-frame geometry can be records in such a buffer read by the vertex shader (`StructuredBuffer<float4> … < Attribute( "…" ); >`) over vertices made once. |
| Moving a panel that has CSS transitions (2026-11-28) | Any change to its style (`Style.Left` every frame) starts its transitions again: two copies of its whole style plus closures each time (tens of KB a frame for a few panels). Move a plain holder panel instead and keep the transitions on the panel inside it. Setting a style to the value it already has costs nothing. |
| A `Label` with a child (2026-11-28) | A `::after`/`::before` on a `Label` (a pseudo-element is a child) makes the engine lay its text out again every frame: some 580 KB of garbage a frame for a pager's current-page underline. Put such marks on a `Panel` holding the `Label`. |
| Measuring | `run_csharp` can reflect on script types (they are real CLR types with their fields): wrap the `action` of each `Scene.listeners` `TimedCallbackList` entry to time and count allocations per `Listen` callback, invoke a panel's `Tick` or a component's `OnUpdate` directly, and an in-process `EventListener` on `Microsoft-Windows-DotNETRuntime` (keyword 0x1, `GCAllocationTick`) names the types being allocated. |

## Load time (measured 2026-11-29)

Publishing Picasso's scripts (`ScriptModule.ApplyBatch`) takes about 55-67 s and grows with the square of the code: twice the code took four times as long, and one load allocates about 11 GB. The causes are inside Breen rc.48, written up for Facepunch in `breen-load-time-report.md` (a CPU profile shows `Emitter.BudgetRegions`/`IsPure`, `PreparedCode.State.Copy` and exception-edge merging; Breen rc.52 is no faster). Measured on our side, none of these help: removing comments, merging files, dropping `[Sync]`/`[Rpc]` (codegen is about 2 s), smaller batches (each batch prepares the whole module again), `for` instead of `foreach` (slower), or fields instead of auto-properties (within noise). Every line of code still costs load time, so keep new code lean.

The loading screen's `scene` phase (45-68 s in players' logs) is a second Breen compile. The first time any script type is constructed (the first `GameObjectSystem` in `Scene.InitSystems`), `ScriptTypeHost.CheckConstruction` compiles the module's startup program. On Picasso's code that took 43 s in the editor: `Prepare` of the whole module twice (15 s) and the expressions of all 12,567 method bodies again (`BodyExpressions`, 28.6 s against 40.9 s in `ApplyBatch`). Later constructions cost 2 ms to 1 s. Breen's module cache reuses a body from `ApplyBatch` only when `ModuleCompilationCache.DescribeBody` accepts it. It refuses a body with any of: a lambda, a `foreach` over a disposable enumerator, a `try`/`using`, a non-numeric cast, `is T x`, an implicit conversion or a captured local. Most of Picasso's methods have one. The cost is spread evenly (the slowest 1% of bodies are 14% of it), so splitting methods doesn't help, and nothing on our side moves it off the loading screen: every script call needs it first. Measured with `/tmp/main/first.cs`, a probe that runs `ApplyBatch`, then `Activator.CreateInstance` with `CompilationTiming.Observe` set and cleared inside the call (left set, it crashes the editor). Written up in `breen-load-time-report.md`.

Why every body misses (measured 2026-11-29, `/tmp/main/ops.cs`, `flags.cs`, `order.cs`): `DescribeBody` first checks `code.HasLambdas`, and for the startup program that `Code` is the whole module. One lambda anywhere (Picasso has 915) turns the cache off for all 12,567 bodies: 0 hits. The other module-wide checks (`Guards`, `StoreFields`, `GenericExecute`, `Invocation`) are clean. `HasLambdas` is `Functions.Any( f => f.Lambda != null )`, recomputed on every read. It is read per instruction (`Emitter.IsPure`) and on each engine call into a script method (`Script.CallInstance`). Breen appends lambdas after every method (the first is at index 11,652), so each read walks every method. Nothing in a script's layout changes that order. Auto-properties make no functions: 2,857 turned into fields left the bodies at 12,567 and the times within noise.
