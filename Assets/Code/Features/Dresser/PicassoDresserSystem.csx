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

	/// <summary>The pose held while <see cref="Posing"/>; the Dresser sets both while it is open.</summary>
	public PicassoPose Pose { get; set; }
	public bool Posing { get; set; }

	public PicassoDresserSystem( Scene scene ) : base( scene )
	{
		Catalog = new PicassoCosmeticCatalog( Rules );
		_shape = new PicassoBodyShape( Rules );
		_rack = new PicassoCosmeticRack( Rules, Catalog, _shape, _shapes );
		_props = new PicassoCosmeticProps( Rules, Catalog );
		_wardrobe = new PicassoAvatarWardrobe( Catalog );
		_rack.Wardrobe = _wardrobe;
		// The pose you picked last (PicassoUiMemory "dresser/pose")
		Pose = Poses.Default;
		var keptPose = PicassoUiMemory.Get( "dresser/pose", "" );
		foreach ( var pose in Poses.All )
			if ( pose.Name == keptPose ) Pose = pose;
		// After the animation has posed the body, so pinned items ride their bones where they are this frame
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 1, Apply, "PicassoDresser" );
	}

	/// <summary>The local player's body as drawn now, or null while there is none (see <see cref="PicassoCharacterWatch"/>).</summary>
	public SkinnedModelRenderer Body => Scene.GetSystem<PicassoCharacterWatch>().Body;

	/// <summary>Whether another cosmetic of yours fits: at most <see cref="PicassoCosmeticRules.Cap"/> (avatar items aside).</summary>
	public bool CanWear => PicassoAvatarClothes.OwnCount( Cosmetics.Worn ) < Rules.Cap;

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
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		_shapes.NewFrame();
		// Props' cosmetics ride their props (cheap: no fitting)
		_props.Place();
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
				_wardrobe.Groups( Cosmetics.Removed );
				var worn = _tryOn ?? Cosmetics.Worn;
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
			remote.Wardrobe.Groups( remote.Removed );
			var free = !busy && network.HeavyFree;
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
			_remotes.RemoveAt( index );
			index = -1;
		}
		if ( worn is null || sight is null || !body.IsValid() ) return;

		PicassoAvatarClothes.Trim( worn, Rules.Cap, Rules.AvatarCap );
		if ( index >= 0 )
		{
			// The same body: the rack rebuilds only items that changed, and places the rest as they are set now
			_remotes[index].Worn = worn;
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
	/// Whether the cosmetic at <paramref name="index"/> can be placed freely: any whose item is known here. A pinned one
	/// (hats, glasses, hair, necklaces, wristwear …) stops auto-fitting; clothes that follow the whole body then ride the
	/// bone nearest their middle, at the shape they were made, and stop bending with the body.
	/// </summary>
	public bool CanPlaceFreely( int index )
	{
		if ( index < 0 || index >= Cosmetics.Worn.Count ) return false;
		var on = _tryOn is null ? _rack.At( index ) : null;
		if ( on is not null && on.Item is not null && on.Built == (Cosmetics.Worn[index].Item ?? "") ) return true;
		return Catalog.Resolve( Cosmetics.Worn[index].Item ) is not null;
	}

	/// <summary>Outlines the worn cosmetic under the mouse (-1 for none), fainter than the picked one.</summary>
	public void Hover( int index ) => _rack.Hover( index );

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
