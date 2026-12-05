/// <summary>
/// Keeps the Dresser's cosmetics on your character: wears those in <see cref="Cosmetics"/> every frame (see
/// <see cref="PicassoCosmeticRack"/>), so they follow your character everywhere and survive respawns, and while the
/// Dresser is open holds the picked pose with the weapon put away (see <see cref="PicassoPoser"/>). Saves to your local
/// data, per character (player model): switching character switches what you wear (see
/// <see cref="PicassoCharacterFiles"/>). Other players' cosmetics, heard over the network (see
/// <see cref="PicassoAppearanceSystem"/>), are worn on their bodies by racks of their own (<see cref="ShowRemote"/>);
/// fitting stays one heavy job a frame across every rack. Your s&box avatar's own clothing, which the game dresses you
/// in, is adopted into what you wear (see <see cref="PicassoAvatarClothes"/>, <see cref="PicassoAvatarWardrobe"/>):
/// edited like any cosmetic, and kept off once taken off (<see cref="AvatarRemoved"/>), also on other players' screens.
/// </summary>
public sealed class PicassoDresserSystem : GameObjectSystem
{
	const string FileName = "dresser.json";

	// Shared by every rack: bodies and their skins, and what is read from item models
	PicassoBodyShape _shape;
	PicassoCosmeticShapes _shapes = new PicassoCosmeticShapes();
	PicassoCosmeticRack _rack;
	// Cosmetics on things that aren't bodies (Scenes' props)
	PicassoCosmeticProps _props;
	// The Workshop's pictures of shared outfits (registered once the Workshop system is there)
	PicassoOutfitStill _still;
	PicassoPoser _poser = new PicassoPoser();
	List<PicassoCosmeticsRemote> _remotes = new List<PicassoCosmeticsRemote>();
	// Your mouth held still under a balaclava or mask (each other player's has its own)
	PicassoDresserMouth _mouth = new PicassoDresserMouth();
	// Which other player's rack fits first this frame: turns round, so one player's fitting can't hold up the rest
	int _firstRemote;
	// The character whose cosmetics are loaded (its model's path); null until a body is first seen
	string _character = null;
	// What you wear as last read or written for the character (JSON): a save of the same isn't written again
	string _written;
	// Cosmetics worn instead of yours, unsaved (previews, the code editor's live preview); null when none
	List<PicassoCosmetic> _tryOn;
	string _tryOnJson = "";
	// Your avatar's clothing as the game put it on your body; the Changes count adoption was last checked at; the game's
	// Dresser on your body (found once per body) and whether it was dressing last frame
	PicassoAvatarWardrobe _wardrobe;
	int _adoptedAt = -1;
	SkinnedModelRenderer _dresserOf;
	Dresser _gameDresser;
	bool _wasDressing;

	/// <summary>What you wear. Change it through <see cref="Wear"/> and <see cref="TakeOff"/>, or edit a cosmetic and <see cref="Save"/>.</summary>
	public PicassoCosmetics Cosmetics { get; private set; } = new PicassoCosmetics();

	public PicassoCosmeticRules Rules { get; private set; } = new PicassoCosmeticRules();
	public PicassoCosmeticCatalog Catalog { get; private set; }
	public PicassoPoses Poses { get; private set; } = new PicassoPoses();

	/// <summary>The pose held while <see cref="Posing"/> (at first the one you picked last); the Dresser sets both while it is open.</summary>
	public PicassoPose Pose
	{
		get
		{
			if ( _pose is null ) _pose = KeptPose();
			return _pose;
		}
		set { _pose = value; }
	}
	PicassoPose _pose;
	public bool Posing { get; set; }

	public PicassoDresserSystem( Scene scene ) : base( scene )
	{
		Catalog = new PicassoCosmeticCatalog( Rules );
		_shape = new PicassoBodyShape( Rules );
		_rack = new PicassoCosmeticRack( Rules, Catalog, _shape, _shapes );
		_props = new PicassoCosmeticProps( Rules, Catalog );
		_wardrobe = new PicassoAvatarWardrobe( Catalog );
		_rack.Wardrobe = _wardrobe;
		// The pose you picked last is read when first asked (KeptPose), not here: every scene makes this system, each
		// card preview's and engine thumbnail's too, and reading it here read the menu's remembered UI in each
		// After the animation has posed the body, so pinned items ride their bones where they are this frame
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 1, Apply, "PicassoDresser" );
		// After everything that sets faces this frame (Customize, animations, poses, effects)
		Listen( GameObjectSystem.Stage.FinishUpdate, 900, HoldMouths, "PicassoDresserMouth" );
	}

	/// <summary>Whether something you wear covers your mouth now (a balaclava, a gas mask): your mouth is drawn at rest under it.</summary>
	public bool MouthCovered => _rack.MouthCovered;

	// Mouths under a balaclava or mask are drawn at rest (see PicassoDresserMouth): yours, and each other player's
	void HoldMouths()
	{
		var body = Body;
		_mouth.Hold( body, body is not null && _rack.MouthCovered );
		for ( int i = 0; i < _remotes.Count; i++ ) _remotes[i].Mouth.Hold( _remotes[i].Body, _remotes[i].Rack.MouthCovered );
	}

	// The pose you picked last (PicassoUiMemory "dresser/pose"), else the default
	PicassoPose KeptPose()
	{
		var kept = PicassoUiMemory.Get( "dresser/pose", "" );
		foreach ( var pose in Poses.All )
			if ( pose.Name == kept ) return pose;
		return Poses.Default;
	}

	/// <summary>The local player's body as drawn now, or null while there is none (see <see cref="PicassoCharacterWatch"/>).</summary>
	public SkinnedModelRenderer Body => Scene.GetSystem<PicassoCharacterWatch>().Body;

	/// <summary>Whether another cosmetic of yours fits: at most <see cref="PicassoCosmeticRules.Cap"/> (avatar items aside).</summary>
	public bool CanWear => PicassoAvatarClothes.OwnCount( Editing ) < Rules.Cap;

	/// <summary>Whether <paramref name="item"/> can be put on: an avatar item you took off goes back on without counting against the cap.</summary>
	public bool CanPutOn( PicassoCosmeticItem item )
	{
		if ( item is not null && IsAvatarRemoved( item.Path ) ) return PicassoAvatarClothes.AvatarCount( Cosmetics.Worn ) < Rules.AvatarCap;
		return CanWear;
	}

	/// <summary>
	/// Puts on <paramref name="item"/> (two of the same are fine), unless the cap is reached; returns its index or -1. An
	/// avatar item you took off goes back on as your avatar's.
	/// </summary>
	public int Wear( PicassoCosmeticItem item )
	{
		if ( !CanPutOn( item ) ) return -1;

		var cosmetic = new PicassoCosmetic();
		cosmetic.Item = item.Path;
		cosmetic.Package = Catalog.PackageOf( item.Path );
		cosmetic.Avatar = IsAvatarRemoved( item.Path );
		Cosmetics.Worn.Add( cosmetic );
		Save();
		return Cosmetics.Worn.Count - 1;
	}

	/// <summary>
	/// Takes off the cosmetic at <paramref name="index"/>. An avatar item stays off (the game's dressing of it is hidden)
	/// until it is put back; putting the same entry back in the worn list (Undo) and saving brings it back.
	/// </summary>
	public void TakeOff( int index )
	{
		if ( index < 0 || index >= Cosmetics.Worn.Count ) return;

		var cosmetic = Cosmetics.Worn[index];
		if ( cosmetic is not null && cosmetic.Avatar && !IsAvatarRemoved( cosmetic.Item ) ) Cosmetics.Removed.Add( cosmetic.Item ?? "" );
		Cosmetics.Worn.RemoveAt( index );
		Save();
	}

	/// <summary>Your avatar's items taken off (clothing paths, in order): sent to other players with your cosmetics.</summary>
	public List<string> AvatarRemoved => Cosmetics.Removed;

	/// <summary>Whether avatar item <paramref name="path"/> is taken off.</summary>
	public bool IsAvatarRemoved( string path ) => !string.IsNullOrEmpty( path ) && Cosmetics.Removed.Contains( path );

	/// <summary>Puts avatar item <paramref name="path"/> back on, as made, at the end; returns its index or -1.</summary>
	public int PutBack( string path )
	{
		var item = Catalog.Resolve( path );
		if ( item is null || !IsAvatarRemoved( path ) ) return -1;
		return Wear( item );
	}

	/// <summary>Takes off exactly the avatar items in <paramref name="removed"/> (a loadout's, the code's), and saves.</summary>
	public void SetAvatarRemoved( List<string> removed )
	{
		Cosmetics.Removed = removed is null ? new List<string>() : new List<string>( removed );
		for ( int i = Cosmetics.Worn.Count - 1; i >= 0; i-- )
			if ( Cosmetics.Worn[i] is not null && Cosmetics.Worn[i].Avatar && Cosmetics.Removed.Contains( Cosmetics.Worn[i].Item ?? "" ) ) Cosmetics.Worn.RemoveAt( i );
		Save();
	}

	/// <summary>The avatar items the game dressed your body in (clothing paths; "" for one whose clothing wasn't found).</summary>
	public List<string> AvatarOnBody => _wardrobe.Keys;

	/// <summary>Wears <paramref name="cosmetics"/> (an outfit's) in place of what you wear now, and saves it.</summary>
	public void WearAll( List<PicassoCosmetic> cosmetics )
	{
		Cosmetics.Worn.Clear();
		if ( cosmetics is not null ) Cosmetics.Worn.AddRange( cosmetics );
		Trim( Cosmetics );
		Save();
	}

	/// <summary>The cosmetic at <paramref name="index"/> as it is worn now (where it is, its part's size), or null.</summary>
	public PicassoWornCosmetic WornAt( int index ) => _rack.At( index );

	/// <summary>Whether cosmetics are being tried on (<see cref="TryOnAll"/>).</summary>
	public bool IsTryingOn => _tryOn is not null;

	/// <summary>
	/// Wears <paramref name="cosmetics"/> instead of yours, saving nothing; each call replaces the last try-on, and the
	/// same cosmetics again cost nothing (the rack rebuilds only items that changed). Local only.
	/// </summary>
	public void TryOnAll( List<PicassoCosmetic> cosmetics )
	{
		if ( cosmetics is null )
		{
			StopTryOn();
			return;
		}

		var json = Json.Serialize( cosmetics );
		if ( _tryOn is not null && json == _tryOnJson ) return;

		var copy = Json.Deserialize<PicassoCosmetics>( "{\"Worn\":" + json + "}" ) ?? new PicassoCosmetics();
		Trim( copy );
		_tryOn = copy.Worn;
		_tryOnJson = json;
	}

	/// <summary>Your own cosmetics back, as they were.</summary>
	public void StopTryOn()
	{
		_tryOn = null;
		_tryOnJson = "";
	}

	void Apply()
	{
		// Every scene gets this system: only the game's scene has your character
		if ( !PicassoGameScene.Is( Scene ) ) return;
		_shapes.NewFrame();
		// Props' cosmetics ride their props (cheap: no fitting)
		_props.Place();
		// Dressing a character together (Features/CoEdit): your side of guests' edits, registered once; their placement
		// edits are sent on at once and written shortly after the last
		if ( !_coRegistered && CoEdit is PicassoCoEditSystem co )
		{
			System.Action<PicassoCoEditEdit> apply = CoApply;
			co.Register( CoFeature, apply );
			_coRegistered = true;
		}
		if ( _coUnsaved && RealTime.Now - _coChangedAt > CoSaveDelaySeconds )
		{
			_coUnsaved = false;
			Save();
		}
		if ( _still is null && Scene.GetSystem<PicassoWorkshopSystem>() is PicassoWorkshopSystem workshop )
		{
			_still = new PicassoOutfitStill( Scene );
			workshop.RegisterStill( _still.Hooks );
		}
		// The stock catalog first, a share a frame from the start of play: every rack and your avatar's clothing look items
		// up in it (the frame it is done in does nothing more)
		var catalogReady = Catalog.Loaded;
		if ( !catalogReady ) Catalog.LoadStep();

		// Yours first: your fitting comes before anyone else's
		var busy = false;
		var watch = Scene.GetSystem<PicassoCharacterWatch>();
		var body = watch.Body;
		if ( body.IsValid() && body.Model is not null )
		{
			if ( watch.Character != _character ) SwitchTo( watch.Character );

			if ( Posing ) _poser.Hold( body, Pose );
			else _poser.Release();

			// Your avatar's clothing: adopted as it appears (the game dresses you whenever it likes), its taken-off items'
			// body groups shown before the cosmetics refit to them, the game's garments hidden once Picasso's show. Once
			// the catalog is in (the first look adopts what the game dressed you in meanwhile)
			var dressed = DressedNow( body );
			if ( catalogReady )
			{
				if ( _wardrobe.Scan( body ) || dressed || _adoptedAt != Changes ) Reconcile();
				var look = Scene.GetSystem<PicassoLookSystem>().LookOf( "" );
				_wardrobe.Groups( Cosmetics.Removed, look );
				var worn = _tryOn ?? Cosmetics.Worn;
				_rack.Look = look;
				busy = _rack.Apply( body, worn, false );
				_wardrobe.Hide( worn, _rack, Cosmetics.Removed );
			}
		}

		// Other players: placed only on screen and near (see PicassoAppearanceSight), hidden beyond its detail range;
		// their fitting takes the frame's one heavy step for other players, and only when yours left it free
		var count = _remotes.Count;
		if ( count == 0 || !catalogReady ) return;
		var network = Scene.GetSystem<PicassoAppearanceSystem>();
		_firstRemote = (_firstRemote + 1) % count;
		for ( int n = 0; n < count; n++ )
		{
			var remote = _remotes[(_firstRemote + n) % count];
			if ( !remote.Body.IsValid() || remote.Body.Model is null ) continue;

			var kept = remote.Sight.Kept;
			if ( kept != remote.Shown )
			{
				remote.Shown = kept;
				remote.Rack.Show( kept );
				remote.Wardrobe.Hide( remote.Worn, remote.Rack, remote.Removed );
			}
			if ( !remote.Sight.Detailed ) continue;

			remote.Wardrobe.Scan( remote.Body );
			var remoteLook = Scene.GetSystem<PicassoLookSystem>().LookOf( remote.Id );
			remote.Wardrobe.Groups( remote.Removed, remoteLook );
			var free = !busy && network.HeavyFree;
			remote.Rack.Look = remoteLook;
			var heavy = remote.Rack.Apply( remote.Body, remote.Worn, !free );
			remote.Wardrobe.Hide( remote.Worn, remote.Rack, remote.Removed );
			if ( !heavy || !free ) continue;
			network.TakeHeavy();
			busy = true;
		}
	}

	// Whether the game's Dresser on your body just finished dressing it (a download done): the avatar is checked again
	bool DressedNow( SkinnedModelRenderer body )
	{
		if ( body != _dresserOf )
		{
			_dresserOf = body;
			_gameDresser = PicassoCharacterWatch.DresserOf( body );
			_wasDressing = false;
		}
		var dressing = _gameDresser is not null && _gameDresser.IsValid() && _gameDresser.IsDressing;
		var done = _wasDressing && !dressing;
		_wasDressing = dressing;
		return done;
	}

	// The avatar items on your body against what you wear: new ones adopted; when your avatar itself changed (another
	// picked in s&box, seen once the game has finished dressing you), those it no longer has let go unless edited
	void Reconcile()
	{
		var keys = new List<string>();
		foreach ( var key in _wardrobe.Keys )
			if ( key != "" ) keys.Add( key );

		var changed = false;
		var settled = _gameDresser is not null && _gameDresser.IsValid() && !_gameDresser.IsDressing;
		var avatar = AvatarText();
		if ( settled && avatar != "" && avatar != (Cosmetics.AvatarFrom ?? "") )
		{
			if ( (Cosmetics.AvatarFrom ?? "") != "" ) PicassoAvatarClothes.Drop( Cosmetics, keys );
			Cosmetics.AvatarFrom = avatar;
			changed = true;
		}
		if ( PicassoAvatarClothes.Adopt( Cosmetics, keys, Rules.AvatarCap ) ) changed = true;
		if ( changed ) Save();
		_adoptedAt = Changes;
	}

	// Your avatar as the game knows it (an md5 of its text), "" when there is none
	static string AvatarText()
	{
		var connection = Connection.Local;
		var text = connection is null ? "" : connection.GetUserData( "avatar" ) ?? "";
		return text == "" ? "" : text.Md5();
	}

	/// <summary>
	/// Wears another player's cosmetics (<paramref name="worn"/>, at most <see cref="PicassoCosmeticRules.Cap"/> of theirs and <see cref="PicassoCosmeticRules.AvatarCap"/> avatar items) on
	/// their <paramref name="body"/> from now on, in place of the last ones shown for <paramref name="id"/>; null takes
	/// them all off. <paramref name="sight"/> (theirs, kept up by the network) says when to place and show them.
	/// </summary>
	public void ShowRemote( string id, SkinnedModelRenderer body, List<PicassoCosmetic> worn, PicassoAppearanceSight sight )
	{
		var index = RemoteIndex( id );
		if ( index >= 0 && (worn is null || sight is null || !body.IsValid() || _remotes[index].Body != body) )
		{
			_remotes[index].Rack.Clear();
			_remotes[index].Wardrobe.Release();
			_remotes[index].Mouth.Release();
			_remotes.RemoveAt( index );
			index = -1;
		}
		if ( worn is null || sight is null || !body.IsValid() ) return;

		PicassoAvatarClothes.Trim( worn, Rules.Cap, Rules.AvatarCap );
		if ( index >= 0 )
		{
			// The same body: the rack rebuilds only items that changed, and places the rest as they are set now
			_remotes[index].Worn = worn;
			_remotes[index].Version++;
			_remotes[index].Sight = sight;
			return;
		}

		var remote = new PicassoCosmeticsRemote();
		remote.Id = id;
		remote.Body = body;
		remote.Worn = worn;
		remote.Sight = sight;
		remote.Rack = new PicassoCosmeticRack( Rules, Catalog, _shape, _shapes );
		remote.Wardrobe = new PicassoAvatarWardrobe( Catalog );
		remote.Rack.Wardrobe = remote.Wardrobe;
		// Their skins are kept by their player object (a stand-in's is its body's), as the network hands them on
		var player = body.GameObject.Components.GetInAncestorsOrSelf<PlayerController>();
		remote.Rack.Player = player is not null ? player.GameObject : body.GameObject;
		_remotes.Add( remote );
	}

	/// <summary>
	/// Hides <paramref name="id"/>'s avatar items they took off (clothing paths; null or empty for none) on their body,
	/// which the game here dresses from their avatar. Call right after <see cref="ShowRemote"/> for the same section.
	/// </summary>
	public void ShowRemoteRemoved( string id, List<string> removed )
	{
		var index = RemoteIndex( id );
		if ( index < 0 ) return;
		var kept = new List<string>();
		if ( removed is not null )
			foreach ( var key in removed )
				if ( !string.IsNullOrEmpty( key ) && kept.Count < Rules.RemovedCap ) kept.Add( key );
		_remotes[index].Removed = kept;
	}

	/// <summary>Takes <paramref name="id"/>'s cosmetics off their body (they left, or changed character).</summary>
	public void ForgetRemote( string id ) => ShowRemote( id, null, null, null );

	/// <summary>Whether <paramref name="id"/>'s cosmetics are all on (built and placed, or not loadable here); false while none are shown for it.</summary>
	public bool RemoteDressed( string id )
	{
		var at = RemoteIndex( id );
		return at >= 0 && _remotes[at].Rack.Dressed( _remotes[at].Worn );
	}

	/// <summary>
	/// Wears <paramref name="worn"/> on <paramref name="target"/>, a thing that isn't a body (a scene's prop), for
	/// <paramref name="id"/>, in place of what it wore (null or empty: none). Each item is rigid, its middle at the
	/// target's origin moved by its Forward/Left/Up (the target's directions, inches at its size), turned and sized as set
	/// (free placement's limits), placed every frame from these very cosmetics. Local: the caller sends the list to every
	/// machine (see <see cref="PicassoCosmeticProps"/>).
	/// </summary>
	public void ShowOnObject( string id, GameObject target, List<PicassoCosmetic> worn ) => _props.Show( id, target, worn );

	/// <summary>Takes <paramref name="id"/>'s cosmetics off its target.</summary>
	public void ForgetObject( string id ) => _props.Forget( id );

	/// <summary>The cosmetic on <paramref name="id"/>'s target that <paramref name="ray"/> meets (the smallest of several), or -1.</summary>
	public int CosmeticAtObject( string id, Ray ray ) => _props.Hit( id, ray );

	/// <summary>The cosmetic at <paramref name="index"/> on <paramref name="id"/>'s target as placed now (Pivot, Heading for the gizmo), or null.</summary>
	public PicassoWornCosmetic ObjectWornAt( string id, int index ) => _props.At( id, index );

	/// <summary>How many other players' racks there are, and the worn item of one, for checks.</summary>
	public int RemoteCount => _remotes.Count;
	public PicassoWornCosmetic RemoteWornAt( string id, int index )
	{
		var at = RemoteIndex( id );
		return at >= 0 ? _remotes[at].Rack.At( index ) : null;
	}

	/// <summary>The cosmetics worn on <paramref name="id"/>'s body ("" yours: a try-on while one shows), null when none are known (effects read their colours).</summary>
	public List<PicassoCosmetic> WornOf( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return _tryOn ?? Cosmetics.Worn;
		var index = RemoteIndex( id );
		return index >= 0 ? _remotes[index].Worn : null;
	}

	int RemoteIndex( string id )
	{
		for ( int i = 0; i < _remotes.Count; i++ )
			if ( _remotes[i].Id == id ) return i;
		return -1;
	}

	/// <summary>The character whose cosmetics these are (its model's path); "" before a body is seen.</summary>
	public string Character => _character ?? "";

	/// <summary>Bumped by every save and every set of cosmetics loaded, so the network knows to send them again.</summary>
	public int Changes { get; private set; }

	/// <summary>The part of the worn cosmetic at <paramref name="index"/> that <paramref name="ray"/> meets, or "".</summary>
	public string PartAt( int index, Ray ray ) => _rack.PartAt( index, ray );

	/// <summary>The worn cosmetic <paramref name="ray"/> meets first, or -1: what a click on your character picks.</summary>
	public int CosmeticAt( Ray ray ) => _rack.Hit( ray );

	/// <summary>Outlines the worn cosmetic at <paramref name="index"/> (-1 for none).</summary>
	public void Outline( int index ) => _rack.Outline( index );

	/// <summary>
	/// Sets the brush strokes on the cosmetic at <paramref name="index"/> (item code, see
	/// <see cref="PicassoCosmetic.PaintCode"/>) and saves; false when there is no such cosmetic or the code is longer
	/// than <see cref="PicassoCosmetic.MostPaint"/>.
	/// </summary>
	public bool SetPaint( int index, string code )
	{
		if ( index < 0 || index >= Cosmetics.Worn.Count ) return false;
		code = code ?? "";
		if ( code.Length > PicassoCosmetic.MostPaint ) return false;
		if ( (Cosmetics.Worn[index].PaintCode ?? "") == code ) return true;
		Cosmetics.Worn[index].PaintCode = code;
		Save();
		return true;
	}

	/// <summary>
	/// Whether the edited cosmetic at <paramref name="index"/> (see <see cref="Editing"/>) can be placed freely: any whose
	/// item is known here. A pinned one (hats, glasses, hair, necklaces, wristwear …) stops auto-fitting; clothes that
	/// follow the whole body then ride the bone nearest their middle, at the shape they were made, and stop bending.
	/// </summary>
	public bool CanPlaceFreely( int index )
	{
		var worn = Editing;
		if ( index < 0 || index >= worn.Count ) return false;
		var rack = Guest ? EditingRack() : _tryOn is null ? _rack : null;
		var on = rack is null ? null : rack.At( index );
		if ( on is not null && on.Item is not null && on.Built == (worn[index].Item ?? "") ) return true;
		return Catalog.Resolve( worn[index].Item ) is not null;
	}

	// ---------------------------------------------------------------- dressing a character together (Features/CoEdit)

	const string CoFeature = "dresser";
	// Guests' placement edits are written this long after the last; edits closer together than the gap, of the same kind
	// on the same cosmetic, are one undo step
	const float CoSaveDelaySeconds = 0.5f;
	const float CoUndoGapSeconds = 0.6f;
	const int MostPackage = 64;
	PicassoDresserCoEditText _coText = new PicassoDresserCoEditText();
	List<PicassoCosmetic> _noneWorn = new List<PicassoCosmetic>();
	bool _coRegistered;
	bool _coUnsaved;
	float _coChangedAt;
	float _coEditAt;
	string _coEditKey = "";
	// The rack the Dresser's outlines are on (yours, or the owner's while a guest): a switch clears the other's
	PicassoCosmeticRack _outlinedRack;

	/// <summary>Told before a guest's edit lands in your worn list (the open Dresser's undo notes it: one step a burst); null while it is closed.</summary>
	public System.Action BeforeGuestEdit { get; set; }

	PicassoCoEditSystem CoEdit => Scene.GetSystem<PicassoCoEditSystem>();

	/// <summary>Whether you are a guest in someone's Dresser: the Dresser edits their worn list and sends your edits to them.</summary>
	public bool Guest
	{
		get
		{
			var co = CoEdit;
			return co is not null && co.IsGuest && co.Joined.Feature == CoFeature;
		}
	}

	/// <summary>Whether the Dresser is shared now (yours with guests, or someone's you are in): an edited cosmetic is locked.</summary>
	public bool Together
	{
		get
		{
			var co = CoEdit;
			return co is not null && co.Session is not null && co.Session.Feature == CoFeature;
		}
	}

	/// <summary>Whose cosmetics the Dresser edits: the owner's name while you are their guest, "" for yours.</summary>
	public string EditingName
	{
		get
		{
			if ( !Guest ) return "";
			var s = CoEdit.Joined;
			var name = s.NameOf( s.Owner );
			return name == "" ? "Someone" : name;
		}
	}

	// The owner's cosmetics as heard here while you are their guest (the rack on the body CoEdit names), else null
	PicassoCosmeticsRemote GuestRemote()
	{
		if ( !Guest ) return null;
		var body = CoEdit.TargetBody();
		if ( body is null || !body.IsValid() ) return null;
		foreach ( var remote in _remotes )
			if ( remote.Body == body ) return remote;
		return null;
	}

	PicassoCosmeticRack EditingRack()
	{
		if ( !Guest ) return _rack;
		var remote = GuestRemote();
		return remote is null ? null : remote.Rack;
	}

	/// <summary>
	/// The worn list the Dresser edits: yours, or, while you are a guest, the owner's as heard here (empty until it is).
	/// A guest's change to it shows here at once and is sent to the owner, whose sync brings it back.
	/// </summary>
	public List<PicassoCosmetic> Editing
	{
		get
		{
			if ( !Guest ) return Cosmetics.Worn;
			var remote = GuestRemote();
			return remote is null ? _noneWorn : remote.Worn;
		}
	}

	/// <summary>Goes up whenever <see cref="Editing"/> changes (saved, or heard from the owner).</summary>
	public int EditingVersion
	{
		get
		{
			if ( !Guest ) return Changes;
			var remote = GuestRemote();
			return remote is null ? -1 : remote.Version;
		}
	}

	/// <summary>The body the Dresser edits (yours, or the owner's while a guest), or null.</summary>
	public SkinnedModelRenderer EditingBody => Guest ? CoEdit.TargetBody() : Body;

	/// <summary>The edited cosmetic at <paramref name="index"/> as it is worn now, or null.</summary>
	public PicassoWornCosmetic EditingAt( int index )
	{
		var rack = EditingRack();
		return rack is null ? null : rack.At( index );
	}

	/// <summary>The edited cosmetic <paramref name="ray"/> meets (the smallest of several), or -1.</summary>
	public int EditingCosmeticAt( Ray ray )
	{
		var rack = EditingRack();
		return rack is null ? -1 : rack.Hit( ray );
	}

	/// <summary>The part of the edited cosmetic at <paramref name="index"/> that <paramref name="ray"/> meets, or "".</summary>
	public string EditingPartAt( int index, Ray ray )
	{
		var rack = EditingRack();
		return rack is null ? "" : rack.PartAt( index, ray );
	}

	/// <summary>Outlines the picked and the hovered edited cosmetic (-1 for none) on the body edited now.</summary>
	public void EditingOutline( int picked, int hovered )
	{
		var rack = EditingRack();
		if ( rack != _outlinedRack && _outlinedRack is not null )
		{
			_outlinedRack.Outline( -1 );
			_outlinedRack.Hover( -1 );
		}
		_outlinedRack = rack;
		if ( rack is null ) return;
		rack.Outline( picked );
		rack.Hover( hovered );
	}

	/// <summary>The edited cosmetic's part as co-editing locks name it, its title in plain words ("army helmet"); "" for none.</summary>
	public string PartOf( int index )
	{
		var worn = Editing;
		if ( index < 0 || index >= worn.Count || worn[index] is null ) return "";
		// Found, never loaded by its path: a name only
		var item = Catalog.Find( worn[index].Item );
		return _coText.Part( item is not null ? item.Title : "" );
	}

	/// <summary>What to say when someone else is editing the cosmetic at <paramref name="index"/> ("" when you may).</summary>
	public string HeldWords( int index )
	{
		if ( !Together ) return "";
		var part = PartOf( index );
		return part == "" ? "" : CoEdit.LockWords( part );
	}

	/// <summary>Takes (or keeps) the lock on the edited cosmetic's part while shared; <paramref name="answered"/> gets "" or who holds it.</summary>
	public void Lock( int index, System.Action<string> answered )
	{
		var part = PartOf( index );
		if ( Together && part != "" ) CoEdit.Lock( part, answered );
	}

	/// <summary>Lets the lock on <paramref name="part"/> go.</summary>
	public void Unlock( string part )
	{
		if ( Together && !string.IsNullOrEmpty( part ) ) CoEdit.Unlock( part );
	}

	/// <summary>Your cursor on the edited body while shared (the others see it), over the cosmetic at <paramref name="index"/> (-1 none).</summary>
	public void Cursor( Vector3 at, int index )
	{
		if ( Together ) CoEdit.Cursor( at, index >= 0 ? PartOf( index ) : "" );
	}

	/// <summary>A guest puts <paramref name="item"/> on the owner (sent; it shows once their sync comes back).</summary>
	public bool SendWear( PicassoCosmeticItem item )
	{
		if ( !Guest || item is null ) return false;
		var c = new PicassoCosmetic();
		c.Item = item.Path;
		c.Package = Catalog.PackageOf( item.Path );
		return CoEdit.Send( "dresser.wear", _coText.Part( item.Title ), _coText.Pack( 0, item.Path, Json.Serialize( c ) ) );
	}

	/// <summary>A guest takes the owner's cosmetic at <paramref name="index"/> off.</summary>
	public bool SendTakeOff( int index ) => SendAt( "dresser.off", index, "" );

	/// <summary>A guest places the owner's cosmetic at <paramref name="index"/> freely or by auto-fit (the owner's rack converts it).</summary>
	public bool SendFree( int index, bool free ) => SendAt( "dresser.free", index, free ? "1" : "0" );

	/// <summary>A guest's placement and colours of the owner's cosmetic at <paramref name="index"/>, as they are in <see cref="Editing"/> now.</summary>
	public bool SendPlacement( int index )
	{
		var worn = Editing;
		if ( index < 0 || index >= worn.Count || worn[index] is null ) return false;
		return SendAt( "dresser.set", index, Json.Serialize( _coText.Placement( worn[index] ) ) );
	}

	bool SendAt( string kind, int index, string body )
	{
		var worn = Editing;
		if ( !Guest || index < 0 || index >= worn.Count || worn[index] is null ) return false;
		return CoEdit.Send( kind, PartOf( index ), _coText.Pack( index, worn[index].Item ?? "", body ) );
	}

	// A guest's edit, on your machine: applied as your own (your caps, your undo, saved), only to the item it names
	void CoApply( PicassoCoEditEdit edit )
	{
		if ( edit is null || Guest || !Together ) return;
		var kind = edit.Kind ?? "";
		var path = _coText.Item( edit.Payload );
		if ( path == "" ) return;
		if ( kind == "dresser.wear" )
		{
			var item = Catalog.Resolve( path );
			if ( item is not null )
			{
				if ( !CanPutOn( item ) ) return;
				GuestEdit( kind, -1 );
				Wear( item );
				return;
			}
			// A Workshop item not mounted here yet: worn by its package, mounted as anyone's are
			var asked = ReadCosmetic( _coText.Body( edit.Payload ) );
			var package = asked is null ? "" : asked.Package ?? "";
			if ( !PackageName( package ) || !CanWear ) return;
			GuestEdit( kind, -1 );
			var c = new PicassoCosmetic();
			c.Item = path;
			c.Package = package;
			Cosmetics.Worn.Add( c );
			Save();
			return;
		}

		var index = _coText.Index( edit.Payload );
		if ( index < 0 || index >= Cosmetics.Worn.Count || Cosmetics.Worn[index] is null || (Cosmetics.Worn[index].Item ?? "") != path ) return;
		if ( kind == "dresser.off" )
		{
			GuestEdit( kind, index );
			TakeOff( index );
		}
		else if ( kind == "dresser.free" )
		{
			GuestEdit( kind, index );
			SetFree( index, _coText.Body( edit.Payload ) == "1" );
		}
		else if ( kind == "dresser.set" )
		{
			var from = ReadCosmetic( _coText.Body( edit.Payload ) );
			if ( from is null ) return;
			GuestEdit( kind, index );
			if ( !_coText.Copy( from, Cosmetics.Worn[index] ) ) return;
			// Sent on at once (the network follows Changes); written to disk shortly after the last
			Changes++;
			_coUnsaved = true;
			_coChangedAt = RealTime.Now;
		}
	}

	// The open Dresser's undo notes your outfit before a guest's edit: once a burst of the same kind on one cosmetic
	void GuestEdit( string kind, int index )
	{
		var key = kind + "/" + index;
		var before = BeforeGuestEdit;
		if ( before is not null && (key != _coEditKey || RealTime.Now - _coEditAt > CoUndoGapSeconds) ) before();
		_coEditKey = key;
		_coEditAt = RealTime.Now;
	}

	static PicassoCosmetic ReadCosmetic( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return null;
		try
		{
			return Json.Deserialize<PicassoCosmetic>( json );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	// A Workshop package's name as sbox.game writes them ("org.name"): lower-case letters, digits, '-' and '_', one dot
	static bool PackageName( string ident )
	{
		if ( string.IsNullOrEmpty( ident ) || ident.Length > MostPackage ) return false;
		var dots = 0;
		foreach ( var c in ident )
		{
			if ( c == '.' ) dots++;
			else if ( !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_') ) return false;
		}
		return dots == 1 && !ident.StartsWith( "." ) && !ident.EndsWith( "." );
	}

	/// <summary>
	/// Places the cosmetic at <paramref name="index"/> freely (<paramref name="free"/>) or by auto-fit again, keeping
	/// it where it shows (see <see cref="PicassoWornCosmetic.SetFree"/>), and saves; false when there is no such
	/// cosmetic or it can't be placed freely.
	/// </summary>
	public bool SetFree( int index, bool free )
	{
		if ( !CanPlaceFreely( index ) ) return false;
		var cosmetic = Cosmetics.Worn[index];
		if ( cosmetic.Free == free ) return true;
		// Converted by the rack's item only when it was built for this cosmetic (else the flag alone changes)
		var on = _tryOn is null ? _rack.At( index ) : null;
		if ( on is not null && on.Built == (cosmetic.Item ?? "") ) on.SetFree( cosmetic, free );
		else cosmetic.Free = free;
		Save();
		return true;
	}

	/// <summary>
	/// Writes what you wear to your local data, for the character it is on; the same as last read or written isn't
	/// written again (switching away from a character you didn't change leaves its file as it was).
	/// </summary>
	public void Save()
	{
		Changes++;
		PicassoAvatarClothes.Normalize( Cosmetics, Rules.RemovedCap );
		if ( _character is null ) return;
		var json = Json.Serialize( Cosmetics );
		if ( json == _written ) return;
		_written = json;
		PicassoCharacterFiles.Write( _character, FileName, json );
	}

	// Another character: the last one's cosmetics are kept, this one's are loaded (or it starts with none: nothing
	// carries over; the rack builds and fits them afresh on the new model)
	void SwitchTo( string character )
	{
		Save();
		_character = character;
		Cosmetics = ReadCosmetics( character );
		_written = Json.Serialize( Cosmetics );
	}

	PicassoCosmetics ReadCosmetics( string character )
	{
		var text = PicassoCharacterFiles.Read( character, FileName );
		if ( text is null ) return new PicassoCosmetics();

		try
		{
			var saved = Json.Deserialize<PicassoCosmetics>( text );
			if ( saved is not null )
			{
				Trim( saved );
				return saved;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read this character's saved cosmetics, starting with none: {e.Message}" );
		}
		return new PicassoCosmetics();
	}

	// Never more than the caps, whatever a file or an outfit says; paint longer than a cosmetic carries is dropped
	void Trim( PicassoCosmetics cosmetics )
	{
		PicassoAvatarClothes.Trim( cosmetics.Worn, Rules.Cap, Rules.AvatarCap );
		PicassoAvatarClothes.Normalize( cosmetics, Rules.RemovedCap );
		foreach ( var cosmetic in cosmetics.Worn )
			if ( cosmetic is not null && (cosmetic.PaintCode ?? "").Length > PicassoCosmetic.MostPaint ) cosmetic.PaintCode = "";
	}
}
