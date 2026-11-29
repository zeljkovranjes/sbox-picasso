# Breen: ScriptModule.ApplyBatch is quadratic in module size (66 s load for a 5.5 MB addon)

**Package:** Facepunch.Breen 1.0.0-rc.48, as bundled with s&box 26.11.24a.

**Addon:** Picasso, Workshop id 3847505906: 829 .csx files, 5.5 MB, about 838 types, 17k members and 78k statements.

**Symptom:** players report very long loading screens when starting their own server. On a fresh server with one player, publishing the addon's scripts blocks the main thread for about 66 s.

## Measurements

Each run used a fresh `Breen.ScriptModule`, built with the engine's options and resolver, calling `ApplyBatch` with one `ScriptDocument` per file.

| Input | ApplyBatch |
|---|---|
| Picasso as is (829 files) | 66.5 s |
| The same code merged into 29 files | 67.8 s (file count doesn't matter) |
| Picasso plus a renamed second copy (11.1 MB, self-consistent) | **263.4 s (4x for 2x code)** |
| Re-applying a batch that replaces 3 files (168 KB) | 57.2 s (the whole module is prepared again) |
| +838 empty classes | +2 s |
| +838 classes x 25 auto-properties | +15 s |
| +838 methods x 25 trivial statements | +5 s |
| +838 methods with 25 statements, one of them a `foreach` over an int[] | +13 s (8 s more than the same methods without the `foreach`) |

**Memory:** one `ApplyBatch` allocated 10.9 GB, with no gen2 collection, while compiling a 5.5 MB module. GC pauses were 8 s of the total. Top allocations:

| Allocation | Size |
|---|---|
| `object[]` | 3.0 GB |
| boxed `ExpressionType` | 0.6 GB |
| boxed `bool` | 0.5 GB |
| LINQ iterators over `TypeDeclarationSyntax` | about 1.5 GB |

**Other costs:**
- Raising the binding cache capacity from 256 to 1M changed nothing.
- Comments made no difference.
- Codegen for `[Sync]`/`[Rpc]` (`ScriptSystem.GenerateFiles`) costs about 2 s.

## Causes found in the decompiled source

Line numbers refer to ilspycmd output of Breen.dll rc.48.

1. **`Code.HasLambdas`** (`Code.cs:80`) is `Functions.Any( f => f.Lambda != null )` and is not cached.
   - `Emitter.IsPure` checks it for every instruction, through `BudgetRegions`.
   - `CompileTypeMethods` adds every type method to `Functions` before any lambda, so each call scans about 12k entries. That is about 1M instructions x 12k ≈ 1.2e10 delegate calls.
   - It is also evaluated per function in `ModuleCompilationCache.DescribeBody` and `PreparedCode`, and per call at run time in `Script.InvokeInstanceBody` (`Script.cs:1329`, `1847`).
   - `HasAsyncFunctions` and `HasStaticInitializers` have the same shape.
   - **Fix:** compute these once per `Code`.
2. **`Emitter.BuildBody`** (around `Emitter.cs:2900`) refills `inputTypes[j] = state.Names[j].Type` for every name on every instruction: O(instructions x names). The `Emitter` constructor also copies `InputTypes` once per function.
3. **Exception regions** (`PreparedCode.MergeExceptionEdges` / `AfterFinally`, `Code.IsInExceptionRegion`) are scanned linearly per instruction and per site.
   - Every `foreach` in a method opens a region (`Compiler.cs:1389`), even when the enumerator needs no disposal.
   - **Fix:** index regions by pc, and skip regions for non-disposable enumerators.
4. **Per-type scans of the module's emitted list:** `RegisterScriptStorage` and `CaptureTypeMetadata` cost O(types x emitted), and `own.OfType<MethodBase>().Single` runs on each match. `CacheDeclarations` already builds a lookup that would serve here.
5. **The 256-entry linear LRU caches** (`reflectionOperations`, `memberCatalogs`, `types`) thrash on a module this size.
6. **`ApplyBatch` prepares the whole module again** even when only a few files change, so a hotload costs as much as a cold load.

Fixing (1) alone should remove a large part of the 66 s. Without it, no addon above a few MB can load in a reasonable time, and the cost grows with the square of its size.

## Proposed fix for the main cause (Code.cs)

`Functions` and `ScriptClasses` are `init`-only, so these flags can be computed once:

```csharp
// before
internal bool HasLambdas => Functions.Any((LocalFunction function) => function.Lambda != null);
internal bool HasAsyncFunctions => Functions.Any((LocalFunction function) => function.IsAsync);
internal bool HasStaticInitializers => ScriptClasses.Any((ScriptType definition) => (object)definition.Type.TypeInitializer != null);

// after
private bool? hasLambdas, hasAsyncFunctions, hasStaticInitializers;
internal bool HasLambdas => hasLambdas ??= Functions.Any(function => function.Lambda != null);
internal bool HasAsyncFunctions => hasAsyncFunctions ??= Functions.Any(function => function.IsAsync);
internal bool HasStaticInitializers => hasStaticInitializers ??= ScriptClasses.Any(definition => definition.Type.TypeInitializer != null);
```

This also removes a per-call O(functions) scan at run time (`Script.InvokeInstanceBody`, `Script.cs:1329` and `:1847`), which every host-to-script call pays, `OnUpdate` included.

## What we tried on the addon side

- **Rewriting 759 `foreach` loops as indexed `for` loops** (to drop their exception regions) made the load slower: 70.5-71.2 s against 55.0-58.2 s, measured back to back. Each converted loop adds more instructions than its region costs.
- **Removing comments**, **merging files** and **removing the `[Sync]`/`[Rpc]` attributes** (2 s of codegen) don't change the 66 s.
- **Turning 2,892 auto-properties into plain fields** (about 5,800 fewer accessor functions): 56.2-67.0 s against 59.3 s, within run-to-run noise.
- **Data in code** (help tables, word lists, emote tracks) is 3.8% of the statements, so moving it to data files would save about 4 s at most.
- **Loading the scripts in smaller batches** doesn't help either, because every batch prepares the whole module again.

## How to reproduce

Verified as written (2026-11-29, s&box 26.11.24a): run with the editor's MCP `run_csharp`; it printed `829 files: ApplyBatch 67668 ms, 0 diagnostics`.

```csharp
// Times Breen's ScriptModule.ApplyBatch over an addon's .csx files. Run with the editor's MCP run_csharp.
var root = "Z:\\mnt\\projects\\sbox\\addons\\sbox-picasso\\Assets\\Code"; // the addon's folder of .csx files
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var types = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany( a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } } ).ToList();
System.Type Find( string name ) => types.First( t => t.FullName == name );
// The same resolver, global statics and extension types the engine's ScriptSystem uses (Sandbox.Engine ScriptSystem.cs)
var resolver = (Breen.IResolver)System.Activator.CreateInstance( Find( "Sandbox.TypeLibraryScriptResolver" ), flags, null, new object[] { Sandbox.Game.TypeLibrary }, null );
var runtime = new Breen.ScriptSystem( new Breen.ScriptSystemOptions
{
	Resolver = resolver,
	CacheCapacity = 256,
	GlobalStaticTypes = new[] { Find( "Sandbox.Internal.GlobalGameNamespace" ) },
	ExtensionTypes = new[] { Find( "Sandbox.SandboxSystemExtensions" ), typeof( System.Linq.Enumerable ), Find( "Sandbox.MathX" ), Find( "Sandbox.SandboxGameExtensions" ) }
} );
var id = System.Guid.NewGuid().ToString( "N" ).Substring( 0, 8 );
var module = new Breen.ScriptModule( runtime, 10000000, null, null, new Breen.ScriptAssemblyOptions { Name = "Probe" + id }, "ProbeFacade" + id );
var changes = System.IO.Directory.GetFiles( root, "*.csx", System.IO.SearchOption.AllDirectories ).OrderBy( f => f )
	.Select( f => Breen.ScriptFileChange.Add( Breen.ScriptDocument.Parse( System.IO.File.ReadAllText( f ), f.Substring( root.Length + 1 ).Replace( '\\', '/' ).ToLowerInvariant() ) ) ).ToList();
var watch = System.Diagnostics.Stopwatch.StartNew();
module.ApplyBatch( changes, default );
var result = changes.Count + " files: ApplyBatch " + watch.ElapsedMilliseconds + " ms, " + module.Diagnostics.Count + " diagnostics";
module.Dispose();
System.IO.File.WriteAllText( "Z:\\tmp\\main\\repro-out.txt", result );
return result;
```

## Status

Filed as https://github.com/Facepunch/sbox-public/issues/12485 (2026-11-29). Breen 1.0.0-rc.52 on NuGet already caches `HasLambdas`, the main cause. The s&box build we measured (26.11.24a) ships rc.48, so the fix reaches players when s&box moves to rc.52 or later. Re-measure the load then.
