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

	PicassoItemPresets _presets = new PicassoItemPresets();
	PicassoItemPatterns _patterns = new PicassoItemPatterns();
	PicassoItemSurfaces _surfaces = new PicassoItemSurfaces();
	PicassoItemShapes _shapes = new PicassoItemShapes();
	PicassoItemCanvases _canvases = new PicassoItemCanvases();
	PicassoWeaponStore _store;
	PicassoWeaponSkins _skins;
	PicassoWeaponFinishes _finishes;
	PicassoWeaponHands _hands;
	PicassoWeaponTryOns _tryOns = new PicassoWeaponTryOns();
	PicassoWeaponPresetUse _presetUse;
	PicassoWeaponSharing _sharing;
	PicassoWeaponEffectsLink _effectsLink;

	public PicassoWeaponSystem( Scene scene ) : base( scene )
	{
		_store = new PicassoWeaponStore();
		_skins = new PicassoWeaponSkins( scene, _store );
		_finishes = new PicassoWeaponFinishes( _store, _presets );
		_hands = new PicassoWeaponHands( scene, _store, _shapes, NewDresser(), NewDresser() );
		_presetUse = new PicassoWeaponPresetUse( _presets, _skins, _finishes );
		_sharing = new PicassoWeaponSharing( scene, _store, _skins, new PicassoWeaponRemotes( scene, _shapes, _patterns, _surfaces, _presets, _canvases ) );
		_effectsLink = new PicassoWeaponEffectsLink( scene, _skins );
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		// After animation, so a weapon spawned this frame is dressed before it draws
		Listen( GameObjectSystem.Stage.FinishUpdate, 3, Update, "PicassoWeapons" );
	}

	/// <summary>Your skins and finishes. Change them through this system's methods, which save.</summary>
	public PicassoItemSkinLibrary Library => _store.Library;

	/// <summary>Goes up on every change (for pages to refresh).</summary>
	public int Changes => _store.Changes;

	/// <summary>Goes up when any finish (yours, another player's, an effect's overlay) changes what shows.</summary>
	public int FinishesVersion => _finishes.Version;

	/// <summary>The held weapon's key (its world model's path), "" when you hold none.</summary>
	public string Held => _hands.Held;

	/// <summary>A dresser for any item of yours (a worn cosmetic): show it each frame with <see cref="ActiveLook"/>.</summary>
	public PicassoItemSkinDresser NewDresser()
	{
		var dresser = new PicassoItemSkinDresser( _shapes, _finishes.Catalog, _patterns, _surfaces, _canvases );
		dresser.Mine = true;
		return dresser;
	}

	/// <summary>
	/// An overlay showing brush strokes on an item of yours (<paramref name="mine"/>) or another player's: what a worn
	/// cosmetic's own paint is shown with.
	/// </summary>
	public PicassoItemPaintOverlay NewPaintOverlay( bool mine )
	{
		var overlay = new PicassoItemPaintOverlay( _shapes, _canvases );
		overlay.Mine = mine;
		return overlay;
	}

	/// <summary>Every item shape worked out (shared: the Paint section picks parts on them).</summary>
	public PicassoItemShapes Shapes => _shapes;

	/// <summary>Every item paint canvas in use (shared: the Paint section paints on them).</summary>
	public PicassoItemCanvases Canvases => _canvases;

	/// <summary>The renderer of the weapon in your hands' world model, or null.</summary>
	public SkinnedModelRenderer HeldRenderer => _hands.WorldRenderer is not null && _hands.WorldRenderer.IsValid() ? _hands.WorldRenderer : null;

	/// <summary>The shared surfaces (for checks: how many are in use and animated).</summary>
	public PicassoItemSurfaces Surfaces => _surfaces;

	/// <summary>The parts of the weapon in your hands (being worked out, or ready), or null: for checks.</summary>
	public PicassoItemShape HeldShape => _hands.World.Shape;

	/// <summary>The dresser on your weapon's first-person view model (for checks).</summary>
	public PicassoItemSkinDresser ViewDresser => _hands.View;

	/// <summary>The item shapes still being worked out (for checks).</summary>
	public string ShapesWaiting => _shapes.Describe();

	/// <summary>The weapon effects handed to the effects last (for checks).</summary>
	public List<string> WeaponEffectsShown => _effectsLink.Shown;

	/// <summary>The held skin's script handed to the effects last, "" for none (for checks).</summary>
	public string WeaponScriptShown => _effectsLink.Script;

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		Tick();
	}

	/// <summary>
	/// One frame's work (what the listener runs after animation): dress the held weapon and other players', move the
	/// animated surfaces, work shapes and pattern tiles on, save when due. Checks may call it to drive frames by hand.
	/// </summary>
	public void Tick()
	{
		_hands.Find();
		var held = _hands.Held;
		// The held weapon's own code (a try-on's or its skin in use's) runs its script; what shows adds the overlay
		var own = _tryOns.Held != "" ? _tryOns.Held : _tryOns.Own( held, ActiveSource( held ) );
		var source = _tryOns.Held != "" ? own : _tryOns.Shown( held, held, own );
		var look = LookFor( source );
		_hands.World.Show( _hands.WorldRenderer, look, source, FinishesVersion );
		// A one-piece first-person model takes the world model's part names
		_hands.View.MatchShape = _hands.World.Shape;
		_hands.View.Show( _hands.ViewRenderer, look, source, FinishesVersion );
		_effectsLink.Show( held, own );
		if ( _sharing.Remotes.Show( _skins ) ) _finishes.Bump();
		_surfaces.Tick( RealTime.Now );
		_shapes.Step();
		_canvases.Tick();
		_patterns.Step();
		_store.Tick();
	}

	// ---- Your weapon

	/// <summary>The local player's controller, or null while there is none.</summary>
	public PlayerController LocalPlayer => _hands.LocalPlayer;

	/// <summary>A weapon's display name ("Physgun"), from the game when it has been held, else from its file name.</summary>
	public string WeaponName( string key ) => _hands.WeaponName( key );

	/// <summary>Weapons to skin: the held one first, then the rest of your inventory, then every weapon you have skins for.</summary>
	public List<string> KnownWeapons() => _hands.KnownWeapons();

	// ---- Skins (any item: a weapon's or cosmetic's model path)

	public int SkinCount( string key ) => _skins.Count( key );

	public string SkinName( string key, int index ) => _skins.Name( key, index );

	/// <summary>The index of the skin in use on <paramref name="key"/>, -1 for none (as made).</summary>
	public int ActiveSkin( string key ) => _skins.Active( key );

	/// <summary>Uses skin <paramref name="index"/> on <paramref name="key"/>; -1 (or any index it doesn't have) for none.</summary>
	public void UseSkin( string key, int index ) => _skins.Use( key, index );

	/// <summary>
	/// Skin <paramref name="index"/> as JSON <c>{"Name","Weapon","Source","Effects","Designs"}</c> (the effects it
	/// attaches, name and script each, and your own sticker designs its stickers name, name and code each); "" if there
	/// is none or it is longer than <see cref="MaxShareLength"/>.
	/// </summary>
	public string ExportSkin( string key, int index ) => _skins.Export( key, index, MaxShareLength );

	/// <summary>
	/// Adds an exported skin to its item's skins, the effects it carries to your effects library and the sticker designs
	/// it carries to yours (no duplicates; the skin's code names them as they are kept); its index, or the index of the
	/// skin already there with the same code (whatever its name); -1 when the JSON is invalid or too big, or the item
	/// has no room.
	/// </summary>
	public int ImportSkin( string json ) => _skins.Import( json, MaxShareLength );

	/// <summary>A new skin for <paramref name="key"/> (as made); its index, or -1 when the item is full.</summary>
	public int CreateSkin( string key, string name ) => _skins.Create( key, name );

	/// <summary>A copy of skin <paramref name="index"/>, named as a copy; its index or -1.</summary>
	public int DuplicateSkin( string key, int index ) => _skins.Duplicate( key, index );

	public void RenameSkin( string key, int index, string name ) => _skins.Rename( key, index, name );

	public void DeleteSkin( string key, int index ) => _skins.Delete( key, index );

	/// <summary>Puts a deleted skin back where it was, in use again when it was (the page's Undo).</summary>
	public void RestoreSkin( string key, int index, string name, string source, bool wasActive ) => _skins.Restore( key, index, name, source, wasActive );

	/// <summary>Skin <paramref name="index"/>'s code ("" for none).</summary>
	public string SkinSource( string key, int index ) => _skins.Source( key, index );

	/// <summary>Sets skin <paramref name="index"/>'s code (the IDE's edit); it shows at once where it is in use.</summary>
	public void SetSkinSource( string key, int index, string source ) => _skins.SetSource( key, index, source );

	/// <summary>Skin <paramref name="index"/>'s look, read from its code: a copy to edit and hand to <see cref="SetSkinLook"/>.</summary>
	public PicassoItemLook SkinLook( string key, int index ) => _skins.Look( key, index );

	/// <summary>What skin <paramref name="index"/>'s code has that can't be read ("Line 2: …"), empty when it is all fine.</summary>
	public List<string> SkinErrors( string key, int index ) => _skins.Errors( key, index );

	/// <summary>Writes <paramref name="look"/> as skin <paramref name="index"/>'s look (what the page's edits do), its script and comments kept.</summary>
	public void SetSkinLook( string key, int index, PicassoItemLook look ) => _skins.SetLook( key, index, look );

	/// <summary>
	/// The skin in use on <paramref name="key"/> for an edit, making one named <paramref name="name"/> (and using it) when
	/// the original is in use; its index, -1 when the item has no room.
	/// </summary>
	public int SkinForEdit( string key, string name ) => _skins.ForEdit( key, name );

	/// <summary>Copies of skin <paramref name="index"/>'s stickers (Target weapon, Key <paramref name="key"/>); empty for none.</summary>
	public List<PicassoStickerPlacement> SkinStickers( string key, int index ) => _skins.Stickers( key, index );

	/// <summary>
	/// Sets skin <paramref name="index"/>'s stickers (at most <see cref="PicassoItemLook.MaxStickers"/>, held to the
	/// limits), rewriting its code with its script kept, and saves; it shows at once where it is in use.
	/// </summary>
	public void SetSkinStickers( string key, int index, List<PicassoStickerPlacement> stickers ) => _skins.SetStickers( key, index, stickers );

	/// <summary>
	/// The code of the sticker design called <paramref name="name"/> carried with a skin: <paramref name="player"/> null
	/// for your try-on (a workshop or preset share tried on, <see cref="TryOnShare"/>), else the design
	/// <paramref name="player"/>'s payload carries; "" when unknown.
	/// </summary>
	public string StickerDesignCode( GameObject player, string name )
	{
		if ( player is null ) return _tryOns.DesignCode( name );
		return player.IsValid() ? _sharing.Remotes.DesignOf( player, name ) : "";
	}

	/// <summary>The code of the skin in use on <paramref name="key"/>, "" for none.</summary>
	public string ActiveSource( string key ) => _skins.ActiveSource( key );

	/// <summary>The look shown on <paramref name="key"/>: a try-on's, else the skin in use's (shared: don't change it), null for none.</summary>
	public PicassoItemLook ActiveLook( string key ) => LookFor( ShownSource( key ) );

	/// <summary>The look <paramref name="source"/> (skin code) reads as, cached by code (shared: don't change it); null for "".</summary>
	public PicassoItemLook LookFor( string source ) => _skins.LookOf( source );

	// ---- Effects attached to skins

	/// <summary>The effects (names in your effects library) skin <paramref name="index"/> carries.</summary>
	public List<string> SkinEffects( string key, int index ) => SkinLook( key, index ).Effects;

	/// <summary>Attaches the library effect <paramref name="effect"/> to skin <paramref name="index"/>; false when it is attached already or the skin carries <see cref="PicassoItemLook.MaxEffects"/> (4).</summary>
	public bool AttachEffect( string key, int index, string effect ) => _skins.Attach( key, index, effect );

	public void DetachEffect( string key, int index, string effect ) => _skins.Detach( key, index, effect );

	/// <summary>The effects to run on <paramref name="key"/> now: the ones the skin shown on it carries.</summary>
	public List<string> ActiveEffects( string key )
	{
		var look = ActiveLook( key );
		return look is null ? new List<string>() : new List<string>( look.Effects );
	}

	/// <summary>Every effect in your effects library, by name (what can be attached).</summary>
	public List<string> LibraryEffects() => _skins.LibraryEffects();

	// ---- Parts

	/// <summary>The names of <paramref name="key"/>'s parts; empty until worked out (see <see cref="PartsReady"/>), or for an item painted whole.</summary>
	public List<string> PartNames( string key )
	{
		var names = new List<string>();
		var shape = _hands.PartShape( key );
		if ( shape is null || !shape.Ready ) return names;
		foreach ( var part in shape.Parts ) names.Add( part.Name );
		return names;
	}

	/// <summary>Whether <paramref name="key"/>'s parts are worked out (asking starts it); true at once for an item painted whole.</summary>
	public bool PartsReady( string key )
	{
		var shape = _hands.PartShape( key );
		return shape is null || shape.Ready || shape.Failed;
	}

	/// <summary>How many parts <paramref name="key"/> has once worked out (0 before, or for an item painted whole).</summary>
	public int PartCount( string key )
	{
		var shape = _hands.PartShape( key );
		return shape is null || !shape.Ready ? 0 : shape.Parts.Count;
	}

	// ---- Picking the held weapon in 3D

	/// <summary>Whether <paramref name="ray"/> (in the world) meets the weapon in your hands: its parts once worked out, else its bounds.</summary>
	public bool HitsHeld( Ray ray ) => _hands.HitsHeld( ray );

	/// <summary>The part of the weapon in your hands that <paramref name="ray"/> meets first, "" when it misses (or parts aren't ready).</summary>
	public string HeldPartAt( Ray ray ) => _hands.HeldPartAt( ray );

	/// <summary>Outlines the held weapon's part called <paramref name="part"/> ("" for none).</summary>
	public void OutlineHeld( string part ) => _hands.OutlineHeld( part );

	// ---- Presets and try-ons

	/// <summary>The shared preset library (finishes and skins, each as code).</summary>
	public PicassoItemPresets Presets => _presets;

	/// <summary>Shows <paramref name="source"/> (skin code) on the weapon in your hands until <see cref="StopTryOn"/>, unsaved: the gallery's try-on.</summary>
	public void TryOnHeld( string source ) => _tryOns.TryOnHeld( source );

	/// <summary>Shows <paramref name="source"/> (skin code) on item <paramref name="key"/> until <see cref="StopTryOn"/>, unsaved: the workshop's try-on.</summary>
	public void TryOn( string key, string source ) => _tryOns.TryOn( key, source );

	/// <summary>
	/// Tries on a skin share (<see cref="ExportSkin"/>'s JSON) on its item until <see cref="StopTryOn"/>, unsaved: its
	/// look and stickers show, its script runs while the item is the held weapon, and the sticker designs it carries
	/// resolve (<see cref="StickerDesignCode"/> with no player). The item's key, or "" when the JSON is invalid or too big.
	/// </summary>
	public string TryOnShare( string json )
	{
		var share = _skins.ReadShare( json, MaxShareLength );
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
				_tryOns.TryOnDesign( design.Name, design.Code );
			}
		}
		_tryOns.TryOn( share.Weapon, source );
		return share.Weapon;
	}

	/// <summary>
	/// Ends every try-on: skins (their scripts stop with them), the sticker designs a tried-on share carried, and the
	/// finishes registered by <see cref="TryOnFinish"/>.
	/// </summary>
	public void StopTryOn()
	{
		_tryOns.Stop();
		_finishes.StopTrying();
	}

	/// <summary>Registers an exported finish until <see cref="StopTryOn"/>, unsaved; the name a skin's code gives it, "" when invalid.</summary>
	public string TryOnFinish( string json ) => _finishes.TryOn( json, MaxShareLength );

	/// <summary>The code shown on <paramref name="key"/>: a try-on's, else the skin in use's, with your effects' overlay after it; "" for none.</summary>
	public string ShownSource( string key ) => _tryOns.Shown( key, Held, ActiveSource( key ) );

	/// <summary>
	/// Lays skin statements an effect makes over <paramref name="player"/>'s items (null: yours), replacing the earlier
	/// ones ("key\tstatement" each, "@held" for whatever they hold); empty or null takes them off. Call on change only.
	/// </summary>
	public void ShowEffectParts( GameObject player, List<string> lines )
	{
		var changed = player is null ? _tryOns.Overlay( lines ) : player.IsValid() && _sharing.Remotes.Overlay( player, lines );
		if ( changed ) _finishes.Bump();
	}

	/// <summary>The skin code being tried on the held weapon, "" for none.</summary>
	public string TryingOn => _tryOns.Held;

	/// <summary>The skin code that shows preset <paramref name="name"/> on an item.</summary>
	public string PresetSkinSource( string name ) => _presetUse.SkinSource( name );

	/// <summary>Uses preset <paramref name="name"/> on <paramref name="key"/>; the skin's index, or -1.</summary>
	public int UsePreset( string key, string name ) => _presetUse.Use( key, name, MaxShareLength );

	/// <summary>Forks preset <paramref name="name"/> into your own (a skin of <paramref name="key"/>, or a finish); its index, or -1.</summary>
	public int ForkPreset( string key, string name ) => _presetUse.Fork( key, name );

	// ---- Finishes

	public int FinishCount => _finishes.Count;

	public string FinishName( int index ) => _finishes.Name( index );

	/// <summary>Your finish <paramref name="index"/> (to read; change it through <see cref="SetFinish"/>), or null.</summary>
	public PicassoItemFinish Finish( int index ) => _finishes.Get( index );

	/// <summary>Every finish a skin can use, by name: the stock ones, the preset ones, then yours.</summary>
	public List<string> FinishNames() => _finishes.Catalog.Names();

	/// <summary>Whether <paramref name="name"/> is a built-in finish (stock or preset), not one of yours.</summary>
	public bool IsStockFinish( string name ) => _finishes.Catalog.BuiltInNames.Contains( name );

	/// <summary>The finish called <paramref name="name"/> (stock or yours), or null.</summary>
	public PicassoItemFinish FindFinish( string name ) => _finishes.Catalog.Find( name );

	/// <summary>Your finish <paramref name="index"/> as JSON <c>{"Name","Source"}</c>; "" if there is none or it is too big.</summary>
	public string ExportFinish( int index ) => _finishes.Export( index, MaxShareLength );

	/// <summary>Adds an exported finish to yours; its index, or the index of yours with the same code; -1 when invalid or full.</summary>
	public int ImportFinish( string json ) => _finishes.Import( json, MaxShareLength );

	/// <summary>A new finish of yours, a shiny orange metal to start from; its index or -1 when you have the most.</summary>
	public int CreateFinish( string name ) => _finishes.Create( name );

	/// <summary>A copy of your finish <paramref name="index"/>; its index or -1.</summary>
	public int DuplicateFinish( int index ) => _finishes.Duplicate( index );

	/// <summary>Sets your finish <paramref name="index"/>'s fields (rewriting its code); every item using it shows the change.</summary>
	public void SetFinish( int index, string basis, string colour, float metalness, float roughness, float glow ) => _finishes.Set( index, basis, colour, metalness, roughness, glow );

	/// <summary>Sets your finish <paramref name="index"/>'s code (the IDE's edit).</summary>
	public void SetFinishSource( int index, string source ) => _finishes.SetSource( index, source );

	/// <summary>Renames your finish <paramref name="index"/> (a name taken gets a number), and every skin using it with it.</summary>
	public void RenameFinish( int index, string name ) => _finishes.Rename( index, name );

	/// <summary>Deletes your finish <paramref name="index"/>; skins naming it show their colour without it.</summary>
	public void DeleteFinish( int index ) => _finishes.Delete( index );

	/// <summary>Puts a deleted finish back at <paramref name="index"/> (the page's Undo).</summary>
	public void RestoreFinish( int index, PicassoItemFinish finish ) => _finishes.Restore( index, finish );

	/// <summary>The patterns a skin can use, by name.</summary>
	public List<string> PatternNames() => _patterns.Names;

	/// <summary>The motions a skin can use, by name (<see cref="PicassoSkinAnimator"/>).</summary>
	public List<string> MotionNames() => _surfaces.Animator.Motions;

	// ---- Other players

	/// <summary>What other players need to dress your items, as JSON (<see cref="PicassoItemSkinPayload"/>), the held weapon first.</summary>
	public string ExportAll() => _sharing.ExportAll( Held );

	/// <summary>Dresses <paramref name="player"/>'s held weapon from their <see cref="ExportAll"/> payload (replacing any earlier one).</summary>
	public void ShowOn( GameObject player, string json )
	{
		if ( !player.IsValid() ) return;
		_sharing.ShowOn( player, json );
		// Their finishes changed: dressers of their items show them again
		_finishes.Bump();
	}

	/// <summary>The skin code <paramref name="player"/> has in use on item <paramref name="key"/> as it shows here; "" for none.</summary>
	public string RemoteSource( GameObject player, string key ) => player.IsValid() ? _sharing.Remotes.SourceOf( player, key ) : "";

	/// <summary>The skin code on the weapon <paramref name="player"/> holds now, as it shows here; "" for none.</summary>
	public string RemoteHeldSource( GameObject player ) => player.IsValid() ? _sharing.Remotes.HeldSourceOf( player ) : "";

	/// <summary>The finish called <paramref name="name"/> as <paramref name="player"/>'s items resolve it here (stock, preset, or theirs while finishes show), or null.</summary>
	public PicassoItemFinish RemoteFinish( GameObject player, string name ) => player.IsValid() ? _sharing.Remotes.FinishOf( player, name ) : null;

	/// <summary>A dresser for one of <paramref name="player"/>'s items (their worn cosmetic): their own finishes resolve in it.</summary>
	public PicassoItemSkinDresser NewRemoteDresser( GameObject player ) => _sharing.Remotes.NewDresser( player );

	/// <summary>Why your skins on <paramref name="key"/> don't show to others here, in words ("" when they do).</summary>
	public string Refusal( string key ) => _sharing.Refusal( key );

	/// <summary>Takes <paramref name="player"/>'s skins off their weapon and forgets them (they left, or sent nothing).</summary>
	public void Forget( GameObject player ) => _sharing.Remotes.Forget( player );

	// ---- Saving

	/// <summary>Writes your skins and finishes now.</summary>
	public void Save() => _store.Save();
}
