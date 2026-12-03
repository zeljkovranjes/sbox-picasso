/// <summary>
/// Each loadout card's picture: the loadout itself worn, rendered from its own code (never from what you wear now) by a
/// <see cref="PicassoStillCache"/> (tag "picasso-loadout-still", spot 0, 8000, -30000; PNGs in
/// <c>picasso/loadout-stills</c>, kept per machine), drawn the way other players would see the loadout worn. The
/// stand-in is a citizen standing idle (its anim graph on), or the character the loadout was made on; a picked player
/// model goes on the citizen through Models' remote path (fetched, merged or retargeted, the citizen hidden), and the
/// look, cosmetics, paint and worn effects go on the body shown the way another player's do
/// (<see cref="PicassoAppearanceSystem.StandIn"/>, the sections turned into what the network sends). It holds a weapon
/// as Sandbox does (its world model on the hold_r bone object, the body in its hold type): the first weapon the loadout
/// gives a skin, dressed with Weapons' skin dresser, else the physgun. A picture is keyed by the loadout's code (its
/// MD5), so an edited loadout is drawn again and an imported one gets its own. While one waits the card shows the
/// picture taken when it was saved, if any.
/// </summary>
public sealed class PicassoLoadoutStills
{
	const string Tag = "picasso-loadout-still";
	const string Folder = "picasso/loadout-stills";
	const string StandInId = "picasso-loadout-still";
	// The picked model's id with the models feature (a remote of its own, apart from the appearance stand-in's)
	const string ModelId = "picasso-loadout-still-model";
	const string Physgun = "weapons/physgun/w_physgun.vmdl";
	// Frames a body is given to make its bone objects before it is drawn holding nothing
	const int HandFrames = 10;
	const int Size = 256;
	// Seconds the sections, once all on, are given to settle (paint pictures, the idle pose), and the most a picture waits
	const float SettleSeconds = 0.6f;
	// With effects: their particles and trails are given this long to show after every run is built
	const float EffectSettleSeconds = 1.5f;
	const float MostWait = 24f;

	Scene _scene;
	PicassoLoadoutSystem _system;
	PicassoStillCache _cache;
	// The loadout's code fingerprint, per id and its last change
	Dictionary<string, string> _keys = new Dictionary<string, string>();
	Dictionary<string, long> _keysAt = new Dictionary<string, long>();
	// The stand-in being dressed: its loadout, the appearance peer, when every section was on
	string _dressing = "";
	PicassoAppearancePeer _peer;
	float _onSince = -1f;
	// The weapon in the stand-in's hand: its model, the skin's code and look, its object, renderer and dresser; how
	// many frames it waited for the hand's bone object
	string _weaponPath = "";
	string _weaponSource = "";
	PicassoItemLook _weaponLook;
	GameObject _held;
	SkinnedModelRenderer _heldRenderer;
	PicassoItemSkinDresser _heldDresser;
	int _handWaits;
	// How many effects the loadout being drawn wears (its picture waits for them)
	int _effects;
	// The loadout being drawn, and its body as players see it (idle citizen, a picked model put on it)
	PicassoLoadout _loadout;
	PicassoModelsStillBody _body;

	public PicassoLoadoutStills( Scene scene, PicassoLoadoutSystem system )
	{
		_scene = scene;
		_system = system;
		_body = new PicassoModelsStillBody( scene, ModelId );
		_cache = new PicassoStillCache( Tag, Folder, Size );
		_cache.Spot = new Vector3( 0f, 8000f, -30000f );
		_cache.View = new Angles( 6f, 200f, 0f );
		_cache.WaitSeconds = MostWait;
		// Glowing (additive) effect layers keep their colour but no alpha over the clear background: counted as drawn
		_cache.KeepsGlow = true;
		System.Func<SkinnedModelRenderer, bool> dress = Dress;
		_cache.Dress = dress;
		System.Action<SkinnedModelRenderer> undress = Undress;
		_cache.Undress = undress;
	}

	/// <summary>How many pictures are kept and how many wait (for checks).</summary>
	public int Count => _cache.Count;
	public int Waiting => _cache.Waiting;

	/// <summary>The picture of <paramref name="loadout"/> worn, or null while it waits (or can't be made: see <see cref="Failed"/>).</summary>
	public Texture Of( PicassoLoadout loadout )
	{
		if ( loadout is null ) return null;
		return _cache.Still( KeyOf( loadout ), ModelOf( loadout ), loadout.Id );
	}

	/// <summary>Whether <paramref name="loadout"/>'s picture couldn't be made here (its model doesn't load).</summary>
	public bool Failed( PicassoLoadout loadout ) => loadout is not null && _cache.Failed( KeyOf( loadout ) );

	/// <summary>Before a list is built (see <see cref="PicassoStillCache.Hold"/>).</summary>
	public void Hold() => _cache.Hold();

	/// <summary>After a list is built: pictures not asked for since <see cref="Hold"/> are freed.</summary>
	public void Sweep() => _cache.Sweep();

	/// <summary>Every frame while the window is open: one step of the picture being made.</summary>
	public void Step() => _cache.Step();

	/// <summary>The window closed: the stand-in goes and every picture made here is freed.</summary>
	public void Destroy() => _cache.Destroy();

	// "loadout-" and the MD5 of its code, worked out again only when the loadout changed
	string KeyOf( PicassoLoadout loadout )
	{
		var id = loadout.Id ?? "";
		if ( _keys.ContainsKey( id ) && _keysAt[id] == loadout.Updated ) return _keys[id];
		// "loadout4": glowing effects drawn with alpha (pictures before that lost them); "loadout3" added effects,
		// "loadout2" put picked models on the animated citizen
		var key = "loadout4-" + _system.ExportCode( id ).Md5();
		_keys[id] = key;
		_keysAt[id] = loadout.Updated;
		return key;
	}

	// The body the picture stands: the citizen when the loadout wears a picked model (it goes on the citizen as it does
	// on a player, see Dress), else the character it was made on, the citizen when it names none
	static string ModelOf( PicassoLoadout loadout )
	{
		if ( ChoiceOf( loadout ) is not null ) return PicassoModelsStillBody.Citizen;
		var character = loadout.Character ?? "";
		return character == "" ? PicassoModelsStillBody.Citizen : character;
	}

	// The picked player model the loadout wears, or null for the original
	static PicassoModelChoice ChoiceOf( PicassoLoadout loadout )
	{
		var text = loadout.Section( "model" );
		if ( text == "" ) return null;
		try
		{
			var choice = Json.Deserialize<PicassoModelChoice>( text );
			return PicassoModelsStillBody.Picked( choice );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	// Every frame while its picture waits. Once: the citizen stands idle (anim graph on) with its bone objects, the
	// weapon picked, and a picked model put on it the way another player's is (Models' remote path: fetched, read,
	// merged or retargeted onto the citizen). When the model is on (or can't show: the citizen stands in, as other players
	// would see), the look, cosmetics, paint and effects go on the body shown, through the appearance stand-in. Then it
	// waits until every section is on, the weapon is dressed and the pose has settled
	bool Dress( SkinnedModelRenderer stand )
	{
		var appearance = _scene.GetSystem<PicassoAppearanceSystem>();
		if ( appearance is null || stand is null || !stand.IsValid() ) return true;
		var id = _cache.DressData;
		if ( id != _dressing )
		{
			var loadout = _system.Find( id );
			if ( loadout is null ) return true;
			_dressing = id;
			_loadout = loadout;
			_onSince = -1f;
			_peer = null;
			_handWaits = 0;
			PickWeapon( loadout );
			_body.Start( stand, ChoiceOf( loadout ) );
			return false;
		}

		var weaponOn = Hold( stand );
		if ( _peer is null )
		{
			if ( !_body.On( stand ) ) return false;
			var body = PicassoModelsStillBody.Shown( stand );
			_peer = appearance.StandIn( StandInId, body, null );
			_peer.AlwaysSeen = true;
			var character = body.Model is null ? ModelOf( _loadout ) : body.Model.ResourcePath ?? "";
			for ( int s = 0; s < PicassoAppearanceSystem.Sections; s++ ) _peer.Incoming[s] = SectionOf( _loadout, s, character );
			// Never handed: the model is Models' own here (ModelId), and the held weapon is dressed by Hold
			_peer.Shown[PicassoAppearanceSystem.BodySection] = _peer.Incoming[PicassoAppearanceSystem.BodySection];
			_peer.Shown[PicassoAppearanceSystem.WeaponsSection] = _peer.Incoming[PicassoAppearanceSystem.WeaponsSection];
			_effects = EffectCount( _loadout );
			return false;
		}

		// Its effects carry the still's tag (the still camera draws only that), those built later too
		var fx = _scene.GetSystem<PicassoEffectsSystem>();
		if ( _effects > 0 && fx is not null ) fx.TagRemote( StandInId, Tag );
		for ( int s = 0; s < PicassoAppearanceSystem.Sections; s++ )
		{
			if ( _peer.Incoming[s] == _peer.Shown[s] ) continue;
			_onSince = -1f;
			return false;
		}
		if ( !weaponOn )
		{
			_onSince = -1f;
			return false;
		}
		// Every worn effect built (each is built on a frame of its own), then a little longer for its particles to show
		if ( _effects > 0 && fx is not null && fx.RemoteBuilt( StandInId ) < Math.Min( _effects, PicassoEffectsNetLimits.MostWorn ) )
		{
			_onSince = -1f;
			return false;
		}
		if ( _onSince < 0f ) _onSince = RealTime.Now;
		return RealTime.Now - _onSince >= (_effects > 0 ? EffectSettleSeconds : SettleSeconds);
	}

	// How many effects the loadout wears
	static int EffectCount( PicassoLoadout loadout )
	{
		var text = loadout.Section( "effects" );
		if ( text == "" ) return 0;
		try
		{
			var outfit = Json.Deserialize<PicassoEffectsOutfit>( text );
			return outfit is null || outfit.Effects is null ? 0 : outfit.Effects.Count;
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	// The weapon the picture holds: the first one the loadout gives a skin (a weapon the game has), else the physgun
	void PickWeapon( PicassoLoadout loadout )
	{
		_weaponPath = Physgun;
		_weaponSource = "";
		_weaponLook = null;
		var text = loadout.Section( "weapons" );
		if ( text == "" ) return;
		try
		{
			var list = Json.Deserialize<List<PicassoLoadoutWeapon>>( text );
			if ( list is null ) return;
			foreach ( var weapon in list )
			{
				if ( weapon is null || weapon.Original || (weapon.Skin ?? "") == "" || !PicassoSceneCatalog.IsWeapon( weapon.Weapon ?? "" ) ) continue;
				var share = Json.Deserialize<PicassoItemSkinShare>( weapon.Skin );
				if ( share is null || (share.Source ?? "") == "" ) continue;
				_weaponPath = weapon.Weapon;
				_weaponSource = share.Source;
				var weapons = _scene.GetSystem<PicassoWeaponSystem>();
				_weaponLook = weapons is null ? null : weapons.LookFor( _weaponSource );
				return;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't read {loadout.Name}'s weapons for its picture: {e.Message}" );
		}
	}

	// The weapon in the hand as Sandbox holds one (its world model on the hold bone, the body in its hold type), its skin
	// on; true once it is on, or when this body has no hand to hold it
	bool Hold( SkinnedModelRenderer stand )
	{
		if ( _held is null || !_held.IsValid() )
		{
			var hand = stand.GetBoneObject( "hold_r" );
			if ( hand is null ) hand = stand.GetBoneObject( "hold_R" );
			if ( hand is null )
			{
				// Bone objects come a frame after they are asked for; a body without a hold bone holds nothing
				_handWaits++;
				return _handWaits > HandFrames;
			}
			var model = Model.Load( _weaponPath );
			if ( model is null || model.IsError ) return true;
			_held = new GameObject( hand, true, "Picasso loadout weapon" );
			_held.NetworkMode = NetworkMode.Never;
			_held.Flags = _held.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_held.LocalPosition = Vector3.Zero;
			_held.LocalRotation = Rotation.Identity;
			_heldRenderer = _held.Components.Create<SkinnedModelRenderer>();
			_heldRenderer.Model = model;
			stand.Set( "holdtype", PicassoSceneCatalog.HoldTypeOf( _weaponPath ) );
		}
		if ( _weaponLook is null ) return true;
		var weapons = _scene.GetSystem<PicassoWeaponSystem>();
		if ( weapons is null ) return true;
		if ( _heldDresser is null )
		{
			_heldDresser = weapons.NewDresser();
			_heldDresser.Rigid = true;
		}
		_heldDresser.Show( _heldRenderer, _weaponLook, _weaponSource, weapons.FinishesVersion );
		var shape = _heldDresser.Shape;
		return (shape is null || shape.Ready || shape.Failed) && weapons.PatternsReady( _weaponLook );
	}

	void Undress( SkinnedModelRenderer stand )
	{
		var appearance = _scene.GetSystem<PicassoAppearanceSystem>();
		if ( appearance is not null ) appearance.DropStandIn( StandInId );
		// The picked model off the citizen (Models takes it off and lets it go), the graph and bone objects off
		_body.Stop( stand );
		_loadout = null;
		if ( _heldDresser is not null ) _heldDresser.Clear();
		if ( _held is not null && _held.IsValid() ) _held.Destroy();
		_held = null;
		_heldRenderer = null;
		_weaponLook = null;
		_dressing = "";
		_peer = null;
		_onSince = -1f;
		_effects = 0;
	}

	// One appearance section as the network sends it, made from the loadout's own section ("" for none). The model
	// section stays empty (Dress puts the picked model on through Models itself), and so do weapon skins (Hold dresses
	// the held weapon itself: the network's weapons section dresses weapons a player carries)
	string SectionOf( PicassoLoadout loadout, int section, string character )
	{
		try
		{
			switch ( section )
			{
				case PicassoAppearanceSystem.LookSection:
					var lookText = loadout.Section( "look" );
					if ( lookText == "" ) return "";
					var look = new PicassoAppearanceLook();
					look.Character = character;
					look.Look = Json.Deserialize<PicassoLook>( lookText ) ?? new PicassoLook();
					return Json.Serialize( look );
				case PicassoAppearanceSystem.CosmeticsSection:
					var wornText = loadout.Section( "cosmetics" );
					if ( wornText == "" ) return "";
					var saved = Json.Deserialize<PicassoCosmetics>( wornText );
					if ( saved is null ) return "";
					var cosmetics = new PicassoAppearanceCosmetics();
					cosmetics.Character = character;
					if ( saved.Worn is not null ) cosmetics.Worn = saved.Worn;
					if ( saved.Removed is not null ) cosmetics.Removed = saved.Removed;
					return Json.Serialize( cosmetics );
				case PicassoAppearanceSystem.PaintSection:
					return loadout.Section( "paint" );
				case PicassoAppearanceSystem.EffectsSection:
					var effectsText = loadout.Section( "effects" );
					if ( effectsText == "" ) return "";
					var outfit = Json.Deserialize<PicassoEffectsOutfit>( effectsText );
					if ( outfit is null || outfit.Effects is null ) return "";
					var effects = new PicassoAppearanceEffects();
					effects.Effects = outfit.Effects;
					return Json.Serialize( effects );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't read a section for {loadout.Name}'s picture: {e.Message}" );
		}
		return "";
	}
}
