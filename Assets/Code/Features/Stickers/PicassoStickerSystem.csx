/// <summary>
/// Stickers (GameObjectSystem, FinishUpdate order 5, after the features dress the body and weapons): yours and other
/// players', on the body, cosmetics and weapons, in third and first person. Thin glue over its parts:
/// <see cref="PicassoStickerStore"/> (keeping), <see cref="PicassoStickerDesigns"/> (stock, yours, packed),
/// <see cref="PicassoStickerTextures"/> (pictures drawn a share a frame), <see cref="PicassoStickerWearer"/> (overlays
/// on a player's models), <see cref="PicassoStickerHistory"/> (undo), <see cref="PicassoStickerPlacer"/> (where a ray
/// lands, in the model's own space) and <see cref="PicassoStickerReactions"/> (what they do when things happen).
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
	Dictionary<string, PicassoStickerRemote> _remotes = new Dictionary<string, PicassoStickerRemote>();
	bool _registered;
	int _wornVersion;
	int _effectsBuilt = -1;
	string _character = "";
	// The keys a–z and 0–9 your stickers' reactions listen to, looked up again when your stickers change
	List<string> _keys = new List<string>();
	int _keysVersion = -1;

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

		// Yours: shown, heard (weapon events through the listener, your keys and clicks, your moves), reacting
		var shown = TryingOn ?? Store.Mine;
		var player = watch.Player;
		if ( player is not null ) ListenTo( "", player.GameObject );
		PollLocal( shown, watch );
		Reactions.Move( "", player, shown, Designs, _mine );
		_mine.Wear( shown, _wornVersion );
		var world = WorldModelOf( watch.Weapon );
		_mine.Tick( watch.Body, world, watch.ViewWeapon, reactions );
		Reactions.HearActor( "", shown, Designs, _mine );
		Reactions.Apply( "", _mine, shown, Designs );
		if ( _effectsBuilt != _mine.Built )
		{
			_effectsBuilt = _mine.Built;
			Reactions.Effects.Wear( "", _mine, shown, Designs );
		}

		foreach ( var remote in _remotes.Values ) remote.Tick( reactions, Reactions, Designs, this );
		var firstPerson = player is not null && player.IsValid() && player.UseCameraControls && !player.ThirdPerson;
		Reactions.Effects.Tick( Scene, dt, firstPerson );
	}

	// Your keys and clicks (no menu open): keys your stickers listen to; a click with a weapon that posts no attacks
	// of its own (physgun, toolgun) counts as a shot
	void PollLocal( PicassoStickerSet shown, PicassoCharacterWatch watch )
	{
		if ( _keysVersion != _wornVersion )
		{
			_keysVersion = _wornVersion;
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
		return name != "" && PicassoStickerReactions.Answers( TryingOn ?? Store.Mine, Designs, name );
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

	/// <summary>Adds a sticker on top; returns its index (-1 when refused: the set is full or it doesn't hold).</summary>
	public int Place( PicassoStickerPlacement placement )
	{
		var clean = placement.Sanitized();
		if ( clean is null || Mine.Placements.Count >= PicassoStickerSet.MostPlacements ) return -1;
		Step();
		Mine.Placements.Add( clean );
		Changed();
		return Mine.Placements.Count - 1;
	}

	/// <summary>
	/// Puts a changed placement at <paramref name="index"/>. <paramref name="newStep"/> false while dragging: the
	/// step taken when the drag began covers it.
	/// </summary>
	public bool Edit( int index, PicassoStickerPlacement placement, bool newStep )
	{
		if ( index < 0 || index >= Mine.Placements.Count ) return false;
		var clean = placement.Sanitized();
		if ( clean is null ) return false;
		if ( newStep ) Step();
		Mine.Placements[index] = clean;
		Changed();
		return true;
	}

	/// <summary>Takes a step to undo to before a run of edits (a drag): call once, then <see cref="Edit"/> with newStep false.</summary>
	public void Step() => History.Keep( Mine );

	public bool Remove( int index )
	{
		if ( index < 0 || index >= Mine.Placements.Count ) return false;
		Step();
		Mine.Placements.RemoveAt( index );
		Changed();
		return true;
	}

	public int Duplicate( int index )
	{
		if ( index < 0 || index >= Mine.Placements.Count || Mine.Placements.Count >= PicassoStickerSet.MostPlacements ) return -1;
		Step();
		var copy = Mine.Placements[index].Copy();
		copy.Seed = copy.Seed + 7919;
		Mine.Placements.Insert( index + 1, copy );
		Changed();
		return index + 1;
	}

	/// <summary>Moves a sticker up (+1, over the next) or down the layers; returns where it is now.</summary>
	public int Reorder( int index, int by )
	{
		var to = Math.Clamp( index + by, 0, Mine.Placements.Count - 1 );
		if ( index < 0 || index >= Mine.Placements.Count || to == index ) return index;
		Step();
		var p = Mine.Placements[index];
		Mine.Placements.RemoveAt( index );
		Mine.Placements.Insert( to, p );
		Changed();
		return to;
	}

	/// <summary>Takes every sticker off one target (a weapon or cosmetic key, or the body with "").</summary>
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
		var set = History.Undo( Mine );
		if ( set is null ) return false;
		Store.Replace( set );
		Changed();
		return true;
	}

	public bool Redo()
	{
		var set = History.Redo( Mine );
		if ( set is null ) return false;
		Store.Replace( set );
		Changed();
		return true;
	}

	void Changed()
	{
		Store.SaveSoon();
		Bump();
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

	/// <summary>A call of an effect script of player <paramref name="id"/>'s on their stickers (<c>Stickers.Flash</c> …).</summary>
	public void ScriptCall( string id, PicassoFxStickerCall call )
	{
		if ( call is null || ( id != "" && !_remotes.ContainsKey( id ) ) ) return;
		var set = id == "" ? TryingOn ?? Store.Mine : _remotes[id].Set;
		var wearer = id == "" ? _mine : _remotes[id].Wearer;
		if ( set is null ) return;
		for ( var i = 0; i < set.Placements.Count; i++ )
		{
			if ( call.Index >= 0 && call.Index != i ) continue;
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

	/// <summary>Shows another player's stickers (<see cref="Export"/>'s JSON, "" for none) on their player object.</summary>
	public void ShowRemote( string id, GameObject player, string json )
	{
		var set = Read( json ) ?? new PicassoStickerSet();
		if ( set.Placements.Count == 0 )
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
