/// <summary>
/// Stickers (GameObjectSystem, FinishUpdate order 5, after the features dress the body and weapons): yours and other
/// players', on the body, cosmetics and weapons, in third and first person, and the stickers the skin on each held
/// weapon carries (<see cref="PicassoStickerWorn"/>: shown after the set, made again only when either changes). Thin
/// glue over its parts: <see cref="PicassoStickerStore"/> (keeping), <see cref="PicassoStickerDesigns"/> (stock, yours,
/// packed), <see cref="PicassoStickerTextures"/> (pictures drawn a share a frame), <see cref="PicassoStickerWearer"/>
/// (overlays on a player's models), <see cref="PicassoStickerHistory"/> (undo), <see cref="PicassoStickerPlacer"/>
/// (where a ray lands, in the model's own space) and <see cref="PicassoStickerReactions"/> (what they do when things
/// happen). Placing on the weapon in your hands writes into the skin in use (<see cref="PicassoWeaponSystem.SkinForEdit"/>,
/// a "Stickers" skin when it wears none); stickers on weapons kept before skins carried them still show and edit.
/// </summary>
public sealed class PicassoStickerSystem : GameObjectSystem
{
	public PicassoStickerStore Store { get; private set; } = new PicassoStickerStore();
	public PicassoStickerDesigns Designs { get; private set; } = new PicassoStickerDesigns();
	public PicassoStickerTextures Textures { get; private set; } = new PicassoStickerTextures();
	public PicassoStickerHistory History { get; private set; } = new PicassoStickerHistory();
	public PicassoStickerPlacer Placer { get; private set; } = new PicassoStickerPlacer();
	public PicassoStickerReactions Reactions { get; private set; } = new PicassoStickerReactions();

	/// <summary>Bumped on every change of yours (placed, edited, imported, loaded for another character).</summary>
	public int Changes { get; private set; }

	/// <summary>A try-on shown instead of yours (nothing kept), or null.</summary>
	public PicassoStickerSet TryingOn { get; private set; }

	PicassoStickerWearer _mine;
	// What you show (your set or a try-on, with the held skin's stickers) and what the tool edits (yours, with the
	// stickers of the skin in use on the held weapon)
	PicassoStickerWorn _shown = new PicassoStickerWorn();
	PicassoStickerWorn _editable = new PicassoStickerWorn();
	Dictionary<string, PicassoStickerRemote> _remotes = new Dictionary<string, PicassoStickerRemote>();
	bool _registered;
	int _wornVersion;
	int _effectsBuilt = -1;
	string _character = "";
	// The keys a–z and 0–9 your stickers' reactions listen to, looked up again when your stickers change
	List<string> _keys = new List<string>();
	int _keysVersion = -1;

	/// <summary>The name of the skin made when you place a sticker on a weapon wearing none (or its original).</summary>
	public const string StickersSkinName = "Stickers";

	public PicassoStickerSystem( Scene scene ) : base( scene )
	{
		_mine = new PicassoStickerWearer( Designs, Textures );
		if ( scene.IsEditor ) return;
		// With the effects (PicassoEffectsSystem): before the engine uploads sprites (FinishUpdate 1), so the effects
		// worn on stickers sit on them in the frame that renders, not a frame behind
		Listen( GameObjectSystem.Stage.FinishUpdate, -1, Tick, "PicassoStickerSystem" );
	}

	/// <summary>Your stickers now (body, cosmetics and weapons, in layer order). Change them only through this system.</summary>
	public PicassoStickerSet Mine => Store.Mine;

	/// <summary>Your wearer (its slots, for picking and checks).</summary>
	public PicassoStickerWearer Wearer => _mine;

	/// <summary>Other players' stickers shown here.</summary>
	public int RemoteCount => _remotes.Count;

	public void Tick()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		if ( !_registered )
		{
			_registered = true;
			var loadouts = Scene.GetSystem<PicassoLoadoutSystem>();
			if ( loadouts is not null ) loadouts.Register( new PicassoStickersLoadoutPart() );
		}

		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var character = watch.Character ?? "";
		if ( character != _character )
		{
			_character = character;
			Store.LoadFor( character );
			History.Clear();
			Bump();
		}

		Store.Tick( Designs );
		Designs.Library = Store.Library;
		Textures.Step();
		var dt = Time.Delta;
		var reactions = Reactions.Tick( dt );

		// Yours: shown (with the held weapon skin's stickers), heard (weapon events through the listener, your keys and
		// clicks, your moves), reacting
		var weapons = Weapons;
		var world = WorldModelOf( watch.Weapon );
		var key = KeyOf( world );
		_shown.Update( TryingOn ?? Store.Mine, _wornVersion, weapons, ShownSkin( weapons, key ), key, null, Designs );
		RefreshEditable( weapons, key );
		var shown = _shown.Set;
		var player = watch.Player;
		if ( player is not null ) ListenTo( "", player.GameObject );
		PollLocal( shown, watch );
		Reactions.Move( "", player, shown, Designs, _mine );
		_mine.Wear( shown, _shown.Version );
		_mine.Tick( watch.Body, world, watch.ViewWeapon, reactions );
		Reactions.HearActor( "", shown, Designs, _mine );
		Reactions.Apply( "", _mine, shown, Designs );
		if ( _effectsBuilt != _mine.Built )
		{
			_effectsBuilt = _mine.Built;
			Reactions.Effects.Wear( "", _mine, shown, Designs );
		}

		foreach ( var remote in _remotes.Values ) remote.Tick( reactions, Reactions, Designs, this, weapons );
		var firstPerson = player is not null && player.IsValid() && player.UseCameraControls && !player.ThirdPerson;
		Reactions.Effects.Tick( Scene, dt, firstPerson );
	}

	PicassoWeaponSystem Weapons => Scene.GetSystem<PicassoWeaponSystem>();

	/// <summary>A weapon's key as skins name it: its world model's path ("" for none).</summary>
	public static string KeyOf( ModelRenderer world )
	{
		if ( world is null || !world.IsValid() || world.Model is null ) return "";
		return world.Model.ResourcePath ?? "";
	}

	// The skin code shown on your held weapon: a try-on from the gallery, else what shows on it (try-on, skin in use,
	// your effects' overlay)
	static string ShownSkin( PicassoWeaponSystem weapons, string key )
	{
		if ( weapons is null || key == "" ) return "";
		var trying = weapons.TryingOn;
		return string.IsNullOrEmpty( trying ) ? weapons.ShownSource( key ) : trying;
	}

	// What the tool edits: yours, then the stickers of the skin in use on the held weapon (no try-on: edits go there)
	void RefreshEditable( PicassoWeaponSystem weapons, string key )
	{
		var source = weapons is null || key == "" ? "" : weapons.ActiveSource( key );
		_editable.Update( Store.Mine, _wornVersion, weapons, source, key, null, Designs );
	}

	// Your keys and clicks (no menu open): keys your stickers listen to; a click with a weapon that posts no attacks
	// of its own (physgun, toolgun) counts as a shot
	void PollLocal( PicassoStickerSet shown, PicassoCharacterWatch watch )
	{
		if ( _keysVersion != _shown.Version )
		{
			_keysVersion = _shown.Version;
			_keys.Clear();
			foreach ( var p in shown.Placements )
			{
				var design = Designs.Of( p );
				if ( design is null ) continue;
				foreach ( var r in design.Reactions )
				{
					if ( r.Event == "Key" && r.Key != "" && !_keys.Contains( r.Key ) ) _keys.Add( r.Key );
				}
			}
		}

		if ( Mouse.Visible ) return;
		foreach ( var key in _keys )
		{
			if ( Input.Keyboard.Pressed( key ) ) Reactions.Effects.Hear( "", PicassoFxEvent.Key, key );
		}

		var weapon = watch.Weapon;
		if ( weapon is not null && weapon.IsValid() && !weapon.UsesAmmo && Input.Pressed( "attack1" ) && Time.Now - _attackAt > 0.05f )
			Reactions.Effects.ActorOf( "" ).Shot( weapon.GameObject.Name.ToLowerInvariant(), weapon.GetMuzzleTransform().Position, weapon.AimRay.Position + weapon.AimRay.Forward * 8192f, false, "" );
	}

	float _attackAt = -100f;

	/// <summary>Puts a weapon listener for player <paramref name="id"/> on their object (once).</summary>
	public void ListenTo( string id, GameObject player )
	{
		if ( player is null || !player.IsValid() ) return;
		var listener = player.Components.Get<PicassoStickerListener>();
		if ( listener is not null && listener.IsValid() ) return;
		listener = player.Components.Create<PicassoStickerListener>();
		listener.Flags = listener.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.Hidden;
		listener.Owner = id;
	}

	/// <summary>A weapon event of player <paramref name="id"/>'s (deploy, attack, reload): their stickers hear it.</summary>
	public void WeaponEvent( string id, BaseCombatWeapon weapon, string name )
	{
		if ( id != "" && !_remotes.ContainsKey( id ) ) return;
		if ( name.ToLowerInvariant() == "attack" && id == "" ) _attackAt = Time.Now;
		Reactions.Effects.ActorOf( id ).WeaponEvent( weapon, name );
	}

	/// <summary>A player was hurt (their stickers' Hurt), from the game's own damage events.</summary>
	public void Hurt( string id, Vector3 at, float damage, bool head )
	{
		if ( id != "" && !_remotes.ContainsKey( id ) ) return;
		Reactions.Effects.ActorOf( id ).Hurt( at, Vector3.Zero, damage, head );
	}

	/// <summary>A player killed someone (their stickers' Kill).</summary>
	public void Killed( string id )
	{
		if ( id != "" && !_remotes.ContainsKey( id ) ) return;
		Reactions.Effects.Hear( id, PicassoFxEvent.Kill, "" );
	}

	/// <summary>A key another player pressed, as the host relayed it (their stickers' Key).</summary>
	public void Relayed( string id, int kind, string text )
	{
		if ( id == "" || !_remotes.ContainsKey( id ) || kind != PicassoFxEvent.Key ) return;
		Reactions.Effects.Hear( id, kind, text );
	}

	/// <summary>Whether your stickers answer an effects event kind (so the effects send it to other players).</summary>
	public bool Listens( int kind )
	{
		var name = PicassoStickerReactions.NameOf( kind );
		return name != "" && PicassoStickerReactions.Answers( _shown.Set, Designs, name );
	}

	/// <summary>The world model renderer of a held weapon, or null.</summary>
	public static ModelRenderer WorldModelOf( BaseCombatWeapon weapon )
	{
		if ( weapon is null || !weapon.IsValid() || !weapon.WorldModel.IsValid() ) return null;
		return weapon.WorldModel.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
	}

	void Bump()
	{
		Changes++;
		_wornVersion++;
	}

	// ---- Placing and editing (each a step undo takes back)
	// Indices are into Editable: yours first (the same as Mine's), then the stickers of the skin in use on the weapon
	// in your hands, which are read from and written back to that skin.

	/// <summary>
	/// What the Sticker tool edits: your stickers (as <see cref="Mine"/>), then the stickers of the skin in use on the
	/// weapon in your hands (keyed to it). Shared: change it only through this system.
	/// </summary>
	public PicassoStickerSet Editable => _editable.Set;

	/// <summary>Bumped each time <see cref="Editable"/> is made again (yours or the held skin's stickers changed).</summary>
	public int EditableVersion => _editable.Version;

	/// <summary>The held weapon whose skin's stickers <see cref="Editable"/> ends with ("" for none).</summary>
	public string EditableKey => _editable.Key;

	/// <summary>Where the held skin's stickers start in <see cref="Editable"/>.</summary>
	public int SkinStart => _editable.SkinStart;

	/// <summary>How many of the held skin's stickers <see cref="Editable"/> holds.</summary>
	public int SkinCount => _editable.SkinCount;

	/// <summary>Whether <see cref="Editable"/>'s sticker <paramref name="index"/> is on the held weapon's skin.</summary>
	public bool OnSkin( int index ) => index >= _editable.SkinStart && index < _editable.SkinStart + _editable.SkinCount;

	/// <summary>The first layer sticker <paramref name="index"/> can move down to (yours and a skin's are layered apart).</summary>
	public int LayerFirst( int index ) => OnSkin( index ) ? _editable.SkinStart : 0;

	/// <summary>The last layer sticker <paramref name="index"/> can move up to.</summary>
	public int LayerLast( int index ) => OnSkin( index ) ? _editable.SkinStart + _editable.SkinCount - 1 : Mine.Placements.Count - 1;

	/// <summary>Whether sticker <paramref name="index"/> has room for a copy (in your set, or in its skin).</summary>
	public bool CanDuplicate( int index ) => OnSkin( index ) ? _editable.SkinCount < PicassoItemLook.MaxStickers : Mine.Placements.Count < PicassoStickerSet.MostPlacements;

	/// <summary>The name of the skin in use on the held weapon ("" for none): where its stickers are kept.</summary>
	public string EditedSkinName()
	{
		var weapons = Weapons;
		var key = _editable.Key;
		if ( weapons is null || key == "" ) return "";
		var skin = weapons.ActiveSkin( key );
		return skin < 0 ? "" : weapons.SkinName( key, skin );
	}

	/// <summary>
	/// Adds a sticker on top; returns its index in <see cref="Editable"/> (-1 when refused: full, or it doesn't hold).
	/// One on the weapon in your hands goes into the skin in use (a "Stickers" skin when it wears none).
	/// </summary>
	public int Place( PicassoStickerPlacement placement )
	{
		var clean = placement.Sanitized();
		if ( clean is null ) return -1;
		if ( OnHeldWeapon( clean ) ) return PlaceOnSkin( clean );
		if ( Mine.Placements.Count >= PicassoStickerSet.MostPlacements ) return -1;
		Step();
		Mine.Placements.Add( clean );
		Changed();
		return Mine.Placements.Count - 1;
	}

	/// <summary>Whether <paramref name="placement"/> sits on the weapon in your hands (so it is kept in its skin).</summary>
	public bool OnHeldWeapon( PicassoStickerPlacement placement )
	{
		return placement is not null && placement.Target == PicassoStickerPlacement.TargetWeapon && _editable.Key != ""
			&& PicassoStickerWearer.SamePath( placement.Key, _editable.Key ) && Weapons is not null;
	}

	int PlaceOnSkin( PicassoStickerPlacement clean )
	{
		var weapons = Weapons;
		var key = _editable.Key;
		var skin = weapons.SkinForEdit( key, StickersSkinName );
		if ( skin < 0 ) return -1;
		var list = weapons.SkinStickers( key, skin );
		if ( list.Count >= PicassoItemLook.MaxStickers ) return -1;
		History.KeepSkin( key, skin, list );
		list.Add( ForSkin( clean ) );
		SaveSkin( weapons, key, skin, list );
		return EditableOf( list.Count - 1 );
	}

	/// <summary>
	/// Puts a changed placement at <paramref name="index"/>. <paramref name="newStep"/> false while dragging: the
	/// step taken when the drag began covers it.
	/// </summary>
	public bool Edit( int index, PicassoStickerPlacement placement, bool newStep )
	{
		if ( OnSkin( index ) ) return EditOnSkin( index, placement, newStep );
		if ( index < 0 || index >= Mine.Placements.Count ) return false;
		var clean = placement.Sanitized();
		if ( clean is null ) return false;
		if ( newStep ) Step();
		Mine.Placements[index] = clean;
		Changed();
		return true;
	}

	bool EditOnSkin( int index, PicassoStickerPlacement placement, bool newStep )
	{
		var weapons = Weapons;
		var key = _editable.Key;
		var skin = weapons is null ? -1 : weapons.SkinForEdit( key, StickersSkinName );
		if ( skin < 0 ) return false;
		var list = weapons.SkinStickers( key, skin );
		var at = _editable.SkinIndex( index - _editable.SkinStart );
		if ( at < 0 || at >= list.Count ) return false;
		var clean = placement.Sanitized();
		if ( clean is null ) return false;
		// A design the skin carries shows packed: the skin keeps naming it
		var was = list[at];
		if ( clean.Packed && !was.Packed )
		{
			clean.Sticker = was.Sticker;
			clean.Packed = false;
		}

		if ( newStep ) History.KeepSkin( key, skin, list );
		list[at] = ForSkin( clean );
		SaveSkin( weapons, key, skin, list );
		return true;
	}

	/// <summary>Takes a step to undo to before a run of edits (a drag) of your set: call once, then <see cref="Edit"/> with newStep false.</summary>
	public void Step() => History.Keep( Mine );

	/// <summary>Takes a step to undo to before a run of edits of sticker <paramref name="index"/> (in your set or its skin).</summary>
	public void StepFor( int index )
	{
		if ( !OnSkin( index ) )
		{
			Step();
			return;
		}

		var weapons = Weapons;
		var key = _editable.Key;
		var skin = weapons is null ? -1 : weapons.SkinForEdit( key, StickersSkinName );
		if ( skin >= 0 ) History.KeepSkin( key, skin, weapons.SkinStickers( key, skin ) );
	}

	public bool Remove( int index )
	{
		if ( OnSkin( index ) )
		{
			var weapons = Weapons;
			var key = _editable.Key;
			var skin = weapons is null ? -1 : weapons.SkinForEdit( key, StickersSkinName );
			if ( skin < 0 ) return false;
			var list = weapons.SkinStickers( key, skin );
			var at = _editable.SkinIndex( index - _editable.SkinStart );
			if ( at < 0 || at >= list.Count ) return false;
			History.KeepSkin( key, skin, list );
			list.RemoveAt( at );
			SaveSkin( weapons, key, skin, list );
			return true;
		}

		if ( index < 0 || index >= Mine.Placements.Count ) return false;
		Step();
		Mine.Placements.RemoveAt( index );
		Changed();
		return true;
	}

	public int Duplicate( int index )
	{
		if ( OnSkin( index ) )
		{
			var weapons = Weapons;
			var key = _editable.Key;
			var skin = weapons is null ? -1 : weapons.SkinForEdit( key, StickersSkinName );
			if ( skin < 0 ) return -1;
			var list = weapons.SkinStickers( key, skin );
			var at = _editable.SkinIndex( index - _editable.SkinStart );
			if ( at < 0 || at >= list.Count || list.Count >= PicassoItemLook.MaxStickers ) return -1;
			History.KeepSkin( key, skin, list );
			var made = list[at].Copy();
			made.Seed = made.Seed + 7919;
			list.Insert( at + 1, made );
			SaveSkin( weapons, key, skin, list );
			return EditableOf( at + 1 );
		}

		if ( index < 0 || index >= Mine.Placements.Count || Mine.Placements.Count >= PicassoStickerSet.MostPlacements ) return -1;
		Step();
		var copy = Mine.Placements[index].Copy();
		copy.Seed = copy.Seed + 7919;
		Mine.Placements.Insert( index + 1, copy );
		Changed();
		return index + 1;
	}

	/// <summary>Moves a sticker up (+1, over the next) or down the layers (among yours, or its skin's); returns where it is now.</summary>
	public int Reorder( int index, int by )
	{
		if ( OnSkin( index ) )
		{
			var weapons = Weapons;
			var key = _editable.Key;
			var skin = weapons is null ? -1 : weapons.SkinForEdit( key, StickersSkinName );
			if ( skin < 0 ) return index;
			var list = weapons.SkinStickers( key, skin );
			var at = _editable.SkinIndex( index - _editable.SkinStart );
			if ( at < 0 || at >= list.Count ) return index;
			var goes = Math.Clamp( at + by, 0, list.Count - 1 );
			if ( goes == at ) return index;
			History.KeepSkin( key, skin, list );
			var moved = list[at];
			list.RemoveAt( at );
			list.Insert( goes, moved );
			SaveSkin( weapons, key, skin, list );
			return EditableOf( goes );
		}

		var to = Math.Clamp( index + by, 0, Mine.Placements.Count - 1 );
		if ( index < 0 || index >= Mine.Placements.Count || to == index ) return index;
		Step();
		var p = Mine.Placements[index];
		Mine.Placements.RemoveAt( index );
		Mine.Placements.Insert( to, p );
		Changed();
		return to;
	}

	/// <summary>Takes every sticker off one target of your set (a weapon or cosmetic key, or the body with "").</summary>
	public int ClearTarget( int target, string key )
	{
		var count = 0;
		for ( var i = Mine.Placements.Count - 1; i >= 0; i-- )
		{
			var p = Mine.Placements[i];
			if ( p.Target != target || ( target != PicassoStickerPlacement.TargetBody && !PicassoStickerWearer.SamePath( p.Key, key ) && p.Key != key ) ) continue;
			if ( count == 0 ) Step();
			Mine.Placements.RemoveAt( i );
			count++;
		}

		if ( count > 0 ) Changed();
		return count;
	}

	public bool CanUndo => History.CanUndo;
	public bool CanRedo => History.CanRedo;

	public bool Undo()
	{
		var next = History.NextUndo;
		if ( next is null ) return false;
		Restore( History.Undo( StepNow( next ) ) );
		return true;
	}

	public bool Redo()
	{
		var next = History.NextRedo;
		if ( next is null ) return false;
		Restore( History.Redo( StepNow( next ) ) );
		return true;
	}

	// What step like's target (your set, or that skin's stickers) is now
	PicassoStickerStep StepNow( PicassoStickerStep like )
	{
		if ( !like.OnSkin ) return PicassoStickerStep.OfSet( Mine );
		var weapons = Weapons;
		var held = weapons is not null && like.Skin >= 0 && like.Skin < weapons.SkinCount( like.Key );
		return PicassoStickerStep.OfSkin( like.Key, like.Skin, held ? weapons.SkinStickers( like.Key, like.Skin ) : null );
	}

	void Restore( PicassoStickerStep step )
	{
		if ( step is null ) return;
		if ( !step.OnSkin )
		{
			Store.Replace( step.Set );
			Changed();
			return;
		}

		var weapons = Weapons;
		if ( weapons is null || step.Skin < 0 || step.Skin >= weapons.SkinCount( step.Key ) ) return;
		var list = new List<PicassoStickerPlacement>();
		foreach ( var p in step.Stickers ) list.Add( p.Copy() );
		SaveSkin( weapons, step.Key, step.Skin, list );
	}

	// A placement as a skin keeps it: on the weapon wearing the skin (no key of its own)
	static PicassoStickerPlacement ForSkin( PicassoStickerPlacement p )
	{
		var kept = p.Copy();
		kept.Target = PicassoStickerPlacement.TargetWeapon;
		kept.Key = "";
		return kept;
	}

	// Writes a skin's stickers (its code rewritten and saved; it shows at once) and makes Editable again
	void SaveSkin( PicassoWeaponSystem weapons, string key, int skin, List<PicassoStickerPlacement> list )
	{
		weapons.SetSkinStickers( key, skin, list );
		RefreshEditable( weapons, _editable.Key );
	}

	// Editable's index of the held skin's sticker at (its index in the skin), -1 when it doesn't show
	int EditableOf( int at )
	{
		for ( var i = 0; i < _editable.SkinCount; i++ )
		{
			if ( _editable.SkinIndex( i ) == at ) return _editable.SkinStart + i;
		}

		return -1;
	}

	void Changed()
	{
		Store.SaveSoon();
		Bump();
		RefreshEditable( Weapons, _editable.Key );
	}

	// ---- Your designs

	/// <summary>Keeps a design of yours (a new one, or replacing <paramref name="replacing"/> by name); returns its name.</summary>
	public string SaveDesign( PicassoStickerDesign design, string replacing )
	{
		var name = Store.SaveDesign( design, replacing, Designs.Stock );
		Bump();
		Changes++;
		return name;
	}

	public bool DeleteDesign( string name )
	{
		if ( !Store.DeleteDesign( name ) ) return false;
		Bump();
		return true;
	}

	/// <summary>Every design name you can place: yours first, then stock.</summary>
	public List<string> DesignNames()
	{
		var names = new List<string>();
		foreach ( var d in Store.Library.Designs ) names.Add( d.Name );
		foreach ( var n in Designs.Stock.Names() ) names.Add( n );
		return names;
	}

	/// <summary>The code of your design called <paramref name="name"/> (what a skin naming it carries when shared); "" for a stock or unknown name.</summary>
	public string OwnDesignCode( string name )
	{
		var at = Store.Library.IndexOf( name ?? "" );
		return at < 0 ? "" : Store.Library.Designs[at].Code ?? "";
	}

	/// <summary>
	/// Keeps a design another skin carried (its <paramref name="name"/> and sticker <paramref name="code"/>) among
	/// yours; returns the name it is kept under (another when yours or a stock one has it). The same design as one of
	/// yours (whatever its name) is that one, kept once. "" when refused: the code doesn't read or draws nothing.
	/// </summary>
	public string ImportDesign( string name, string code )
	{
		if ( string.IsNullOrWhiteSpace( code ) || code.Length > PicassoStickerCode.MostLength ) return "";
		var library = Store.Library;
		foreach ( var saved in library.Designs )
		{
			if ( saved.Code == code ) return saved.Name;
		}

		var reader = new PicassoStickerCode();
		var design = reader.Read( code );
		if ( design is null || reader.Errors.Count > 0 || design.Layers.Count == 0 ) return "";
		var clean = design.Sanitized();
		var wanted = ( name ?? "" ).Trim();
		if ( wanted != "" ) clean.Name = wanted;
		clean = clean.Sanitized();

		// Kept as it would be written: the same design under another name is already yours
		var body = WithoutName( reader.Write( clean, "Sticker" ) );
		foreach ( var saved in library.Designs )
		{
			if ( WithoutName( saved.Code ?? "" ) == body ) return saved.Name;
		}

		return SaveDesign( clean, "" );
	}

	// A design's code without its first line (Sticker.Name( … ), as PicassoStickerCode.Write puts it first)
	static string WithoutName( string code )
	{
		var end = code.IndexOf( '\n' );
		return end < 0 ? "" : code.Substring( end + 1 );
	}

	// ---- Sharing, outfits and other players

	/// <summary>What you wear as one set others can show (your designs packed in): JSON, "" for none.</summary>
	public string Export()
	{
		var shown = TryingOn ?? Mine;
		if ( shown.Placements.Count == 0 ) return "";
		var sent = Designs.ForSending( shown );
		sent.Character = _character;
		AddScripts( sent );
		return Json.Serialize( sent );
	}

	// The scripts of the effects your stickers wear or play (others don't have your library), as many as fit
	void AddScripts( PicassoStickerSet sent )
	{
		var effects = Scene.GetSystem<PicassoEffectsSystem>();
		if ( effects is null ) return;
		var names = effects.EffectNames();
		foreach ( var p in sent.Placements )
		{
			var design = Designs.Of( p );
			if ( design is null ) continue;
			var wanted = new List<string>();
			foreach ( var a in design.Effects ) wanted.Add( a.Effect );
			foreach ( var r in design.Reactions )
			{
				if ( r.Action == "Effect" ) wanted.Add( r.Value );
			}

			foreach ( var name in wanted )
			{
				if ( sent.Scripts.Count >= PicassoStickerSet.MostScripts || sent.ScriptOf( name ) != "" ) continue;
				var at = names.IndexOf( name );
				if ( at < 0 ) continue;
				var source = effects.EffectSource( at );
				if ( source.Length > PicassoStickerSet.MostScriptLength ) continue;
				var share = new PicassoEffectShare();
				share.Name = name;
				share.Source = source;
				sent.Scripts.Add( share );
			}
		}
	}

	/// <summary>The most characters your stickers may take in the network's cosmetics section.</summary>
	public const int NetCap = 16000;

	/// <summary><see cref="Export"/> for other players: "" when it is over <see cref="NetCap"/> (warned once).</summary>
	public string ExportForNet()
	{
		var json = Export();
		if ( json.Length <= NetCap ) return json;
		if ( !_netWarned ) Log.Warning( $"Picasso: your stickers ({json.Length} characters) are over the {NetCap} other players can get; fewer or simpler stickers fit" );
		_netWarned = true;
		return "";
	}

	bool _netWarned;

	/// <summary>Whether another player's sticker text may be shown: within the cap, no links, and it reads.</summary>
	public static bool NetFits( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return true;
		if ( json.Length > NetCap ) return false;
		var lower = json.ToLowerInvariant();
		if ( lower.Contains( "://" ) || lower.Contains( "http" ) || lower.Contains( "www." ) ) return false;
		return Read( json ) is not null;
	}

	/// <summary>
	/// A call of an effect script of player <paramref name="id"/>'s on their stickers (<c>Stickers.Flash</c> …): every
	/// sticker they show (their set, then the held skin's), or, from a weapon effect (the held skin's script among them),
	/// the held skin's stickers when it has any, numbered from its first.
	/// </summary>
	public void ScriptCall( string id, PicassoFxStickerCall call )
	{
		if ( call is null || ( id != "" && !_remotes.ContainsKey( id ) ) ) return;
		var worn = id == "" ? _shown : _remotes[id].Worn;
		var wearer = id == "" ? _mine : _remotes[id].Wearer;
		var set = worn.Set;
		if ( set is null ) return;
		var from = 0;
		var to = set.Placements.Count;
		if ( call.Weapon && worn.SkinCount > 0 )
		{
			from = worn.SkinStart;
			to = Math.Min( to, from + worn.SkinCount );
		}

		for ( var i = from; i < to; i++ )
		{
			if ( call.Index >= 0 && call.Index != i - from ) continue;
			if ( call.Action == "Effect" )
			{
				var slot = wearer is not null && i < wearer.Slots.Count ? wearer.Slots[i] : null;
				Reactions.Effects.Play( id, i, call.Value, call.Border, call.Seconds, slot );
			}
			else Reactions.Start( id, i, call.Action, call.Value, call.Seconds );
		}
	}

	/// <summary>Replaces your stickers with an exported set (a loadout, appearance code); "" takes them all off. Returns what was skipped.</summary>
	public string Import( string json )
	{
		var set = Read( json );
		if ( set is null ) return "Those stickers didn't read.";
		var skipped = 0;
		var kept = new PicassoStickerSet();
		foreach ( var p in set.Placements )
		{
			// Body and cosmetic stickers were placed on one character; on another they would land anywhere
			if ( p.Target != PicassoStickerPlacement.TargetWeapon && set.Character != "" && !PicassoStickerWearer.SamePath( set.Character, _character ) )
			{
				skipped++;
				continue;
			}

			kept.Placements.Add( p );
		}

		Step();
		Store.Replace( kept );
		Changed();
		return skipped == 0 ? "" : $"Skipped {skipped} sticker{( skipped == 1 ? "" : "s" )} placed on another character.";
	}

	/// <summary>Shows a set without keeping it (null stops).</summary>
	public void TryOn( string json )
	{
		TryingOn = json is null ? null : Read( json );
		Bump();
	}

	/// <summary>A set from JSON, held to its limits; empty for "", null when it doesn't read.</summary>
	public static PicassoStickerSet Read( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return new PicassoStickerSet();
		if ( json.Length > PicassoStickerStore.MostJson ) return null;
		try
		{
			var set = Json.Deserialize<PicassoStickerSet>( json );
			return set is null ? null : set.Sanitized();
		}
		catch ( Exception )
		{
			return null;
		}
	}

	/// <summary>
	/// Shows another player's stickers (<see cref="Export"/>'s JSON, "" for none) on their player object. Kept with none
	/// of their own too while their player is here: the skin on the weapon in their hands may carry some.
	/// </summary>
	public void ShowRemote( string id, GameObject player, string json )
	{
		var set = Read( json ) ?? new PicassoStickerSet();
		if ( set.Placements.Count == 0 && ( player is null || !player.IsValid() ) )
		{
			ForgetRemote( id );
			return;
		}

		if ( !_remotes.ContainsKey( id ) ) _remotes[id] = new PicassoStickerRemote( id, new PicassoStickerWearer( Designs, Textures ) );
		_remotes[id].Show( player, set );
	}

	public void ForgetRemote( string id )
	{
		if ( !_remotes.ContainsKey( id ) ) return;
		_remotes[id].Clear();
		_remotes.Remove( id );
		Reactions.Forget( id );
	}

	/// <summary>Another player's wearer (checks), or null.</summary>
	public PicassoStickerRemote RemoteOf( string id ) => _remotes.ContainsKey( id ) ? _remotes[id] : null;
}
