/// <summary>
/// Item skins: several saved skins per item (a weapon, keyed by its world model's path, or a cosmetic, keyed by its
/// model's path), the one in use, your own finishes beside the stock ones, everything kept as code
/// (<see cref="PicassoItemSkinSource"/>, <see cref="PicassoItemFinishSource"/>) and saved to <c>picasso/weapons.json</c>.
/// Each frame (after animation) it dresses the weapon in your hands, world model and first-person view model, in its
/// skin, and other players' weapons in theirs (<see cref="ShowOn"/>); item shapes are worked out a stage a frame.
/// Nothing is ever kept twice: imports are matched by the fingerprint of their code.
/// Thin glue over its parts: <see cref="PicassoWeaponStore"/> (saving), <see cref="PicassoWeaponSkins"/>,
/// <see cref="PicassoWeaponFinishes"/>, <see cref="PicassoWeaponHands"/> (your weapon, picking),
/// <see cref="PicassoWeaponTryOns"/>, <see cref="PicassoWeaponPresetUse"/>, <see cref="PicassoWeaponSharing"/> (other
/// players) and <see cref="PicassoWeaponEffectsLink"/> (weapon effects).
/// </summary>
public sealed class PicassoWeaponSystem : GameObjectSystem
{
	/// <summary>The most characters one exported skin (with its effects) or finish may be.</summary>
	public const int MaxShareLength = 32000;
	/// <summary>The most characters <see cref="ExportAll"/> gives (items beyond it are left out).</summary>
	public const int MaxPayloadLength = PicassoWeaponSharing.MaxPayloadLength;

	// The parts, made on first use (Make): every scene gets this system, a card's preview scene too, and making them
	// reads picasso/weapons.json, reads every finish's code and builds the preset library
	bool _made;
	PicassoItemPresets _presets;
	PicassoItemPatterns _patterns;
	PicassoItemSurfaces _surfaces;
	PicassoItemShapes _shapes;
	PicassoItemCanvases _canvases;
	PicassoWeaponStore _store;
	PicassoWeaponSkins _skins;
	PicassoWeaponFinishes _finishes;
	PicassoWeaponHands _hands;
	PicassoWeaponTryOns _tryOns;
	PicassoWeaponPresetUse _presetUse;
	PicassoWeaponSharing _sharing;
	PicassoWeaponEffectsLink _effectsLink;

	public PicassoWeaponSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		// After animation, so a weapon spawned this frame is dressed before it draws
		Listen( GameObjectSystem.Stage.FinishUpdate, 3, Update, "PicassoWeapons" );
	}

	// Makes every part the first time one is asked for (the game's scene: its first frame, or a page before it)
	void Make()
	{
		if ( _made ) return;
		_made = true;
		var scene = Scene;
		_presets = new PicassoItemPresets();
		_patterns = new PicassoItemPatterns();
		_surfaces = new PicassoItemSurfaces();
		_shapes = new PicassoItemShapes();
		_canvases = new PicassoItemCanvases();
		_tryOns = new PicassoWeaponTryOns();
		_store = new PicassoWeaponStore();
		_skins = new PicassoWeaponSkins( scene, _store );
		_finishes = new PicassoWeaponFinishes( _store, _presets );
		_hands = new PicassoWeaponHands( scene, _store, _shapes, NewDresser(), NewDresser() );
		_presetUse = new PicassoWeaponPresetUse( _presets, _skins, _finishes );
		_sharing = new PicassoWeaponSharing( scene, _store, _skins, new PicassoWeaponRemotes( scene, _shapes, _patterns, _surfaces, _presets, _canvases ) );
		_effectsLink = new PicassoWeaponEffectsLink( scene, _skins );
	}

	PicassoWeaponStore Store { get { Make(); return _store; } }
	PicassoWeaponSkins Skins { get { Make(); return _skins; } }
	PicassoWeaponFinishes Finishes { get { Make(); return _finishes; } }
	PicassoWeaponHands Hands { get { Make(); return _hands; } }
	PicassoWeaponTryOns TryOns { get { Make(); return _tryOns; } }
	PicassoWeaponPresetUse PresetUse { get { Make(); return _presetUse; } }
	PicassoWeaponSharing Sharing { get { Make(); return _sharing; } }
	PicassoWeaponEffectsLink EffectsLink { get { Make(); return _effectsLink; } }
	PicassoItemPatterns Patterns { get { Make(); return _patterns; } }

	/// <summary>Your skins and finishes. Change them through this system's methods, which save.</summary>
	public PicassoItemSkinLibrary Library => Store.Library;

	/// <summary>Goes up on every change (for pages to refresh).</summary>
	public int Changes => Store.Changes;

	/// <summary>Goes up when any finish (yours, another player's, an effect's overlay) changes what shows.</summary>
	public int FinishesVersion => Finishes.Version;

	/// <summary>The held weapon's key (its world model's path), "" when you hold none.</summary>
	public string Held => Hands.Held;

	/// <summary>A dresser for any item of yours (a worn cosmetic): show it each frame with <see cref="ActiveLook"/>.</summary>
	public PicassoItemSkinDresser NewDresser()
	{
		var dresser = new PicassoItemSkinDresser( Shapes, Finishes.Catalog, Patterns, Surfaces, Canvases );
		dresser.Mine = true;
		return dresser;
	}

	/// <summary>
	/// An overlay showing brush strokes on an item of yours (<paramref name="mine"/>) or another player's: what a worn
	/// cosmetic's own paint is shown with.
	/// </summary>
	public PicassoItemPaintOverlay NewPaintOverlay( bool mine )
	{
		var overlay = new PicassoItemPaintOverlay( Shapes, Canvases );
		overlay.Mine = mine;
		return overlay;
	}

	/// <summary>Every item shape worked out (shared: the Paint section picks parts on them).</summary>
	public PicassoItemShapes Shapes { get { Make(); return _shapes; } }

	/// <summary>Every item paint canvas in use (shared: the Paint section paints on them).</summary>
	public PicassoItemCanvases Canvases { get { Make(); return _canvases; } }

	/// <summary>The renderer of the weapon in your hands' world model (skinned, or plain as the toolgun's), or null.</summary>
	public ModelRenderer HeldRenderer => Hands.WorldRenderer is not null && Hands.WorldRenderer.IsValid() ? Hands.WorldRenderer : null;

	/// <summary>The world model object of the weapon in your hands (what the game hangs on your hand), or null.</summary>
	public GameObject HeldObject => Hands.WorldObject is not null && Hands.WorldObject.IsValid() ? Hands.WorldObject : null;

	/// <summary>The shared surfaces (for checks: how many are in use and animated).</summary>
	public PicassoItemSurfaces Surfaces { get { Make(); return _surfaces; } }

	/// <summary>The parts of the weapon in your hands (being worked out, or ready), or null: for checks.</summary>
	public PicassoItemShape HeldShape => Hands.World.Shape;

	/// <summary>The held weapon's world model dresser (the Weapons window's gizmo finds a part's prop through it).</summary>
	public PicassoItemSkinDresser HeldDresser => Hands.World;

	/// <summary>The dresser on your weapon's first-person view model (for checks).</summary>
	public PicassoItemSkinDresser ViewDresser => Hands.View;

	/// <summary>The item shapes still being worked out (for checks).</summary>
	public string ShapesWaiting => Shapes.Describe();

	/// <summary>The weapon effects handed to the effects last (for checks).</summary>
	public List<string> WeaponEffectsShown => EffectsLink.Shown;

	/// <summary>The held skin's script handed to the effects last, "" for none (for checks).</summary>
	public string WeaponScriptShown => EffectsLink.Script;

	void Update()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		Tick();
	}

	/// <summary>
	/// One frame's work (what the listener runs after animation): dress the held weapon and other players', move the
	/// animated surfaces, work shapes and pattern tiles on, save when due. Checks may call it to drive frames by hand.
	/// </summary>
	public void Tick()
	{
		Hands.Find();
		var held = Hands.Held;
		// The held weapon's own code (a try-on's or its skin in use's) runs its script; what shows adds the overlay (what
		// the script changes live), a held try-on's too
		var own = TryOns.Own( held, held, ActiveSource( held ) );
		var source = TryOns.Overlaid( held, held, own );
		var look = LookFor( source );
		Hands.World.Show( Hands.WorldRenderer, look, source, FinishesVersion );
		// A one-piece first-person model takes the world model's part names
		Hands.View.MatchShape = Hands.World.Shape;
		Hands.View.Show( Hands.ViewRenderer, look, source, FinishesVersion );
		EffectsLink.Show( held, own );
		if ( Sharing.Remotes.Show( Skins ) ) Finishes.Bump();
		Surfaces.Tick( RealTime.Now );
		Shapes.Step();
		Canvases.Tick();
		Patterns.Step();
		Store.Tick();
	}

	// ---- Your weapon

	/// <summary>The local player's controller, or null while there is none.</summary>
	public PlayerController LocalPlayer => Hands.LocalPlayer;

	/// <summary>A weapon's display name ("Physgun"), from the game when it has been held, else from its file name.</summary>
	public string WeaponName( string key ) => Hands.WeaponName( key );

	/// <summary>Weapons to skin: the held one first, then the rest of your inventory, then every weapon you have skins for.</summary>
	public List<string> KnownWeapons() => Hands.KnownWeapons();

	// ---- Skins (any item: a weapon's or cosmetic's model path)

	public int SkinCount( string key ) => Skins.Count( key );

	public string SkinName( string key, int index ) => Skins.Name( key, index );

	/// <summary>The index of the skin in use on <paramref name="key"/>, -1 for none (as made).</summary>
	public int ActiveSkin( string key ) => Skins.Active( key );

	/// <summary>Every item with a skin in use (a weapon's model path or a cosmetic's clothing path), in the library's order.</summary>
	public List<string> SkinnedItems()
	{
		var keys = new List<string>();
		foreach ( var set in Store.Library.Items )
			if ( set is not null && (set.Item ?? "") != "" && Skins.Active( set.Item ) >= 0 ) keys.Add( set.Item );
		return keys;
	}

	/// <summary>Uses skin <paramref name="index"/> on <paramref name="key"/>; -1 (or any index it doesn't have) for none.</summary>
	public void UseSkin( string key, int index ) => Skins.Use( key, index );

	/// <summary>
	/// Skin <paramref name="index"/> as JSON <c>{"Name","Weapon","Source","Effects","Designs"}</c> (the effects it
	/// attaches, name and script each, and your own sticker designs its stickers name, name and code each); "" if there
	/// is none or it is longer than <see cref="MaxShareLength"/>.
	/// </summary>
	public string ExportSkin( string key, int index ) => Skins.Export( key, index, MaxShareLength );

	/// <summary>
	/// Adds an exported skin to its item's skins, the effects it carries to your effects library and the sticker designs
	/// it carries to yours (no duplicates; the skin's code names them as they are kept); its index, or the index of the
	/// skin already there with the same code (whatever its name); -1 when the JSON is invalid or too big, or the item
	/// has no room.
	/// </summary>
	public int ImportSkin( string json ) => Skins.Import( json, MaxShareLength );

	/// <summary>A new skin for <paramref name="key"/> (as made); its index, or -1 when the item is full.</summary>
	public int CreateSkin( string key, string name ) => Skins.Create( key, name );

	/// <summary>A copy of skin <paramref name="index"/>, named as a copy; its index or -1.</summary>
	public int DuplicateSkin( string key, int index ) => Skins.Duplicate( key, index );

	public void RenameSkin( string key, int index, string name ) => Skins.Rename( key, index, name );

	public void DeleteSkin( string key, int index ) => Skins.Delete( key, index );

	/// <summary>Puts a deleted skin back where it was, in use again when it was (the page's Undo).</summary>
	public void RestoreSkin( string key, int index, string name, string source, bool wasActive ) => Skins.Restore( key, index, name, source, wasActive );

	/// <summary>Skin <paramref name="index"/>'s code ("" for none).</summary>
	public string SkinSource( string key, int index ) => Skins.Source( key, index );

	/// <summary>Sets skin <paramref name="index"/>'s code (the IDE's edit); it shows at once where it is in use.</summary>
	public void SetSkinSource( string key, int index, string source ) => Skins.SetSource( key, index, source );

	/// <summary>Skin <paramref name="index"/>'s look, read from its code: a copy to edit and hand to <see cref="SetSkinLook"/>.</summary>
	public PicassoItemLook SkinLook( string key, int index ) => Skins.Look( key, index );

	/// <summary>What skin <paramref name="index"/>'s code has that can't be read ("Line 2: …"), empty when it is all fine.</summary>
	public List<string> SkinErrors( string key, int index ) => Skins.Errors( key, index );

	/// <summary>What skin code <paramref name="source"/> has that can't be read ("Line 2: …"), empty when it is all fine (skin code kept outside the library, a scene prop's).</summary>
	public List<string> SkinCodeErrors( string source ) => Skins.ErrorsOf( source );

	/// <summary>
	/// Why skin code <paramref name="source"/> may not show for this connection, as the host checks it: too long, or the
	/// server's rules on skins (and on weapon effects when it has a script); "" when it may.
	/// </summary>
	public string SkinRefusal( string source )
	{
		var text = source ?? "";
		if ( text.Length > PicassoItemCode.MaxSource ) return "The skin code is too long: " + text.Length + " characters, at most " + PicassoItemCode.MaxSource;
		var rules = Scene.GetSystem<PicassoServerRulesSystem>();
		if ( rules is null ) return "";
		var why = rules.WhyHidden( PicassoAdminCapability.WeaponSkins );
		if ( why == "" ) why = rules.WhyHidden( PicassoAdminCapability.Finishes );
		if ( why == "" && LookFor( text ).HasScript ) why = rules.WhyHidden( PicassoAdminCapability.WeaponEffects );
		return why;
	}

	/// <summary>Writes <paramref name="look"/> as skin <paramref name="index"/>'s look (what the page's edits do), its script and comments kept.</summary>
	public void SetSkinLook( string key, int index, PicassoItemLook look ) => Skins.SetLook( key, index, look );

	/// <summary>
	/// The skin in use on <paramref name="key"/> for an edit, making one named <paramref name="name"/> (and using it) when
	/// the original is in use; its index, -1 when the item has no room.
	/// </summary>
	public int SkinForEdit( string key, string name ) => Skins.ForEdit( key, name );

	/// <summary>Copies of skin <paramref name="index"/>'s stickers (Target weapon, Key <paramref name="key"/>); empty for none.</summary>
	public List<PicassoStickerPlacement> SkinStickers( string key, int index ) => Skins.Stickers( key, index );

	/// <summary>
	/// Sets skin <paramref name="index"/>'s stickers (at most <see cref="PicassoItemLook.MaxStickers"/>, held to the
	/// limits), rewriting its code with its script kept, and saves; it shows at once where it is in use.
	/// </summary>
	public void SetSkinStickers( string key, int index, List<PicassoStickerPlacement> stickers ) => Skins.SetStickers( key, index, stickers );

	/// <summary>
	/// The code of the sticker design called <paramref name="name"/> carried with a skin: <paramref name="player"/> null
	/// for your try-on (a workshop or preset share tried on, <see cref="TryOnShare"/>), else the design
	/// <paramref name="player"/>'s payload carries; "" when unknown.
	/// </summary>
	public string StickerDesignCode( GameObject player, string name )
	{
		if ( player is null ) return TryOns.DesignCode( name );
		return player.IsValid() ? Sharing.Remotes.DesignOf( player, name ) : "";
	}

	/// <summary>The code of the skin in use on <paramref name="key"/>, "" for none.</summary>
	public string ActiveSource( string key ) => Skins.ActiveSource( key );

	/// <summary>The look shown on <paramref name="key"/>: a try-on's, else the skin in use's (shared: don't change it), null for none.</summary>
	public PicassoItemLook ActiveLook( string key ) => LookFor( ShownSource( key ) );

	/// <summary>The look <paramref name="source"/> (skin code) reads as, cached by code (shared: don't change it); null for "".</summary>
	public PicassoItemLook LookFor( string source ) => Skins.LookOf( source );

	// ---- Effects attached to skins

	/// <summary>The effects (names in your effects library) skin <paramref name="index"/> carries.</summary>
	public List<string> SkinEffects( string key, int index ) => SkinLook( key, index ).Effects;

	/// <summary>Attaches the library effect <paramref name="effect"/> to skin <paramref name="index"/>; false when it is attached already or the skin carries <see cref="PicassoItemLook.MaxEffects"/> (4).</summary>
	public bool AttachEffect( string key, int index, string effect ) => Skins.Attach( key, index, effect );

	public void DetachEffect( string key, int index, string effect ) => Skins.Detach( key, index, effect );

	/// <summary>The effects to run on <paramref name="key"/> now: the ones the skin shown on it carries.</summary>
	public List<string> ActiveEffects( string key )
	{
		var look = ActiveLook( key );
		return look is null ? new List<string>() : new List<string>( look.Effects );
	}

	/// <summary>Every effect in your effects library, by name (what can be attached).</summary>
	public List<string> LibraryEffects() => Skins.LibraryEffects();

	// ---- Parts

	/// <summary>The names of <paramref name="key"/>'s parts; empty until worked out (see <see cref="PartsReady"/>), or for an item painted whole.</summary>
	public List<string> PartNames( string key )
	{
		var names = new List<string>();
		var shape = Hands.PartShape( key );
		if ( shape is null || !shape.Ready ) return names;
		foreach ( var part in shape.Parts ) names.Add( part.Name );
		return names;
	}

	/// <summary>Whether <paramref name="key"/>'s parts are worked out (asking starts it); true at once for an item painted whole.</summary>
	public bool PartsReady( string key )
	{
		var shape = Hands.PartShape( key );
		return shape is null || shape.Ready || shape.Failed;
	}

	/// <summary>How many parts <paramref name="key"/> has once worked out (0 before, or for an item painted whole).</summary>
	public int PartCount( string key )
	{
		var shape = Hands.PartShape( key );
		return shape is null || !shape.Ready ? 0 : shape.Parts.Count;
	}

	// ---- Picking the held weapon in 3D

	/// <summary>Whether <paramref name="ray"/> (in the world) meets the weapon in your hands: its parts once worked out, else its bounds.</summary>
	public bool HitsHeld( Ray ray ) => Hands.HitsHeld( ray );

	/// <summary>The part of the weapon in your hands that <paramref name="ray"/> meets first, "" when it misses (or parts aren't ready).</summary>
	public string HeldPartAt( Ray ray ) => Hands.HeldPartAt( ray );

	/// <summary>Outlines the held weapon's part called <paramref name="part"/> ("" for none).</summary>
	public void OutlineHeld( string part ) => Hands.OutlineHeld( part );

	// ---- Presets and try-ons

	/// <summary>The shared preset library (finishes and skins, each as code).</summary>
	public PicassoItemPresets Presets { get { Make(); return _presets; } }

	/// <summary>Shows <paramref name="source"/> (skin code) on the weapon in your hands until <see cref="StopTryOn"/>, unsaved: the gallery's try-on.</summary>
	public void TryOnHeld( string source ) => TryOns.TryOnHeld( source );

	/// <summary>Shows <paramref name="source"/> (skin code) on item <paramref name="key"/> until <see cref="StopTryOn"/>, unsaved: the workshop's try-on.</summary>
	public void TryOn( string key, string source ) => TryOns.TryOn( key, source );

	/// <summary>
	/// Tries on a skin share (<see cref="ExportSkin"/>'s JSON) on its item until <see cref="StopTryOn"/>, unsaved: its
	/// look and stickers show, its script runs while the item is the held weapon, and the sticker designs it carries
	/// resolve (<see cref="StickerDesignCode"/> with no player). The item's key, or "" when the JSON is invalid or too big.
	/// </summary>
	public string TryOnShare( string json )
	{
		var share = Skins.ReadShare( json, MaxShareLength );
		if ( share is null || string.IsNullOrEmpty( share.Weapon ) ) return "";
		var source = share.Source ?? "";
		if ( source.Length > PicassoItemCode.MaxSource ) return "";
		if ( share.Designs is not null )
		{
			var count = 0;
			foreach ( var design in share.Designs )
			{
				if ( count >= PicassoItemLook.MaxStickers ) break;
				if ( !PicassoWeaponSkins.DesignFits( design ) ) continue;
				count++;
				TryOns.TryOnDesign( design.Name, design.Code );
			}
		}
		TryOns.TryOn( share.Weapon, source );
		return share.Weapon;
	}

	/// <summary>
	/// Ends every try-on: skins (their scripts stop with them), the sticker designs a tried-on share carried, and the
	/// finishes registered by <see cref="TryOnFinish"/>.
	/// </summary>
	public void StopTryOn()
	{
		TryOns.Stop();
		Finishes.StopTrying();
	}

	/// <summary>Registers an exported finish until <see cref="StopTryOn"/>, unsaved; the name a skin's code gives it, "" when invalid.</summary>
	public string TryOnFinish( string json ) => Finishes.TryOn( json, MaxShareLength );

	/// <summary>The code shown on <paramref name="key"/>: a try-on's, else the skin in use's, with your effects' overlay after it; "" for none.</summary>
	public string ShownSource( string key ) => TryOns.Shown( key, Held, ActiveSource( key ) );

	/// <summary>
	/// Lays skin statements an effect makes over <paramref name="player"/>'s items (null: yours), replacing the earlier
	/// ones ("key\tstatement" each, "@held" for whatever they hold); empty or null takes them off. Call on change only.
	/// </summary>
	public void ShowEffectParts( GameObject player, List<string> lines )
	{
		// No finishes bump: the overlay reaches each dresser through its own source (TryOns.Shown, RemoteSource)
		if ( player is null ) TryOns.Overlay( lines );
		else if ( player.IsValid() ) Sharing.Remotes.Overlay( player, lines );
	}

	/// <summary>The skin code being tried on the held weapon, "" for none.</summary>
	public string TryingOn => TryOns.Held;

	/// <summary>The skin code that shows preset <paramref name="name"/> on an item.</summary>
	public string PresetSkinSource( string name ) => PresetUse.SkinSource( name );

	/// <summary>Uses preset <paramref name="name"/> on <paramref name="key"/>; the skin's index, or -1.</summary>
	public int UsePreset( string key, string name ) => PresetUse.Use( key, name, MaxShareLength );

	/// <summary>Forks preset <paramref name="name"/> into your own (a skin of <paramref name="key"/>, or a finish); its index, or -1.</summary>
	public int ForkPreset( string key, string name ) => PresetUse.Fork( key, name );

	// ---- Finishes

	public int FinishCount => Finishes.Count;

	public string FinishName( int index ) => Finishes.Name( index );

	/// <summary>Your finish <paramref name="index"/> (to read; change it through <see cref="SetFinish"/>), or null.</summary>
	public PicassoItemFinish Finish( int index ) => Finishes.Get( index );

	/// <summary>Every finish a skin can use, by name: the stock ones, the preset ones, then yours.</summary>
	public List<string> FinishNames() => Finishes.Catalog.Names();

	/// <summary>Whether <paramref name="name"/> is a built-in finish (stock or preset), not one of yours.</summary>
	public bool IsStockFinish( string name ) => Finishes.Catalog.BuiltInNames.Contains( name );

	/// <summary>The finish called <paramref name="name"/> (stock or yours), or null.</summary>
	public PicassoItemFinish FindFinish( string name ) => Finishes.Catalog.Find( name );

	/// <summary>Your finish <paramref name="index"/> as JSON <c>{"Name","Source"}</c>; "" if there is none or it is too big.</summary>
	public string ExportFinish( int index ) => Finishes.Export( index, MaxShareLength );

	/// <summary>Adds an exported finish to yours; its index, or the index of yours with the same code; -1 when invalid or full.</summary>
	public int ImportFinish( string json ) => Finishes.Import( json, MaxShareLength );

	/// <summary>A new finish of yours, a shiny orange metal to start from; its index or -1 when you have the most.</summary>
	public int CreateFinish( string name ) => Finishes.Create( name );

	/// <summary>A copy of your finish <paramref name="index"/>; its index or -1.</summary>
	public int DuplicateFinish( int index ) => Finishes.Duplicate( index );

	/// <summary>Sets your finish <paramref name="index"/>'s fields (rewriting its code); every item using it shows the change.</summary>
	public void SetFinish( int index, string basis, string colour, float metalness, float roughness, float glow ) => Finishes.Set( index, basis, colour, metalness, roughness, glow );

	/// <summary>Sets your finish <paramref name="index"/>'s code (the IDE's edit).</summary>
	public void SetFinishSource( int index, string source ) => Finishes.SetSource( index, source );

	/// <summary>Renames your finish <paramref name="index"/> (a name taken gets a number), and every skin using it with it.</summary>
	public void RenameFinish( int index, string name ) => Finishes.Rename( index, name );

	/// <summary>Deletes your finish <paramref name="index"/>; skins naming it show their colour without it.</summary>
	public void DeleteFinish( int index ) => Finishes.Delete( index );

	/// <summary>Puts a deleted finish back at <paramref name="index"/> (the page's Undo).</summary>
	public void RestoreFinish( int index, PicassoItemFinish finish ) => Finishes.Restore( index, finish );

	/// <summary>The patterns a skin can use, by name.</summary>
	public List<string> PatternNames() => Patterns.Names;

	/// <summary>The motions a skin can use, by name (<see cref="PicassoSkinAnimator"/>).</summary>
	public List<string> MotionNames() => Surfaces.Animator.Motions;

	/// <summary>
	/// What a still picture of <paramref name="model"/> wearing skin code <paramref name="source"/> is kept by (see
	/// <c>PicassoStillCache</c>): a fingerprint of the model, the code and the finishes it names as they are now, so an
	/// edited finish makes new stills. Weapons' and the Workshop's cards share it.
	/// </summary>
	public string StillKey( string model, string source )
	{
		var look = LookFor( source );
		var finishes = "";
		if ( look is not null )
		{
			var whole = FindFinish( look.Whole.Finish );
			if ( whole is not null ) finishes += whole.Key();
			foreach ( var part in look.Parts )
			{
				var finish = part.Finish == "" ? null : FindFinish( part.Finish );
				if ( finish is not null ) finishes += "|" + finish.Key();
			}
		}
		return PicassoFingerprint.Of( (model ?? "") + "\n" + (source ?? "") + "\n" + finishes );
	}

	/// <summary>
	/// Dresses a still's stand-in (a <c>PicassoStillCache</c>'s, through its Dress callback) in skin code
	/// <paramref name="source"/> with <paramref name="dresser"/> (one of <see cref="NewDresser"/>, cleared in Undress);
	/// true once its parts are worked out and its patterns drawn. Call every frame while the still waits.
	/// </summary>
	public bool DressStill( PicassoItemSkinDresser dresser, SkinnedModelRenderer stand, string source )
	{
		var look = LookFor( source );
		dresser.Show( stand, look, source, FinishesVersion );
		var shape = dresser.Shape;
		return (shape is null || shape.Ready || shape.Failed) && PatternsReady( look );
	}

	/// <summary>Whether every pattern <paramref name="look"/> names is drawn (patterns are worked out a few rows a frame); true for none.</summary>
	public bool PatternsReady( PicassoItemLook look )
	{
		if ( look is null ) return true;
		if ( look.Whole.Pattern != "" && !Patterns.Ready( look.Whole.Pattern ) ) return false;
		foreach ( var part in look.Parts )
			if ( part.Pattern != "" && !Patterns.Ready( part.Pattern ) ) return false;
		return true;
	}

	// ---- Other players

	/// <summary>What other players need to dress your items, as JSON (<see cref="PicassoItemSkinPayload"/>), the held weapon first.</summary>
	public string ExportAll() => Sharing.ExportAll( Held );

	/// <summary>Dresses <paramref name="player"/>'s held weapon from their <see cref="ExportAll"/> payload (replacing any earlier one).</summary>
	public void ShowOn( GameObject player, string json )
	{
		if ( !player.IsValid() ) return;
		Sharing.ShowOn( player, json );
		// Their finishes changed: dressers of their items show them again
		Finishes.Bump();
	}

	/// <summary>The skin code <paramref name="player"/> has in use on item <paramref name="key"/> as it shows here; "" for none.</summary>
	public string RemoteSource( GameObject player, string key ) => player.IsValid() ? Sharing.Remotes.SourceOf( player, key ) : "";

	/// <summary>The skin code on the weapon <paramref name="player"/> holds now, as it shows here; "" for none.</summary>
	public string RemoteHeldSource( GameObject player ) => player.IsValid() ? Sharing.Remotes.HeldSourceOf( player ) : "";

	/// <summary>The finish called <paramref name="name"/> as <paramref name="player"/>'s items resolve it here (stock, preset, or theirs while finishes show), or null.</summary>
	public PicassoItemFinish RemoteFinish( GameObject player, string name ) => player.IsValid() ? Sharing.Remotes.FinishOf( player, name ) : null;

	/// <summary>A dresser for one of <paramref name="player"/>'s items (their worn cosmetic): their own finishes resolve in it.</summary>
	public PicassoItemSkinDresser NewRemoteDresser( GameObject player ) => Sharing.Remotes.NewDresser( player );

	/// <summary>Why your skins on <paramref name="key"/> don't show to others here, in words ("" when they do).</summary>
	public string Refusal( string key ) => Sharing.Refusal( key );

	/// <summary>Takes <paramref name="player"/>'s skins off their weapon and forgets them (they left, or sent nothing).</summary>
	public void Forget( GameObject player ) => Sharing.Remotes.Forget( player );

	// ---- Saving

	/// <summary>Writes your skins and finishes now.</summary>
	public void Save() => Store.Save();
}
