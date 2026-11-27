/// <summary>
/// Keeps the Dresser's cosmetics on your character: wears those in <see cref="Cosmetics"/> every frame (see
/// <see cref="PicassoCosmeticRack"/>), so they follow your character everywhere and survive respawns, and while the
/// Dresser is open holds the picked pose with the weapon put away (see <see cref="PicassoPoser"/>). Saves to your local
/// data, per character (player model): switching character switches what you wear (see
/// <see cref="PicassoCharacterFiles"/>). Other players' cosmetics, heard over the network (see
/// <see cref="PicassoAppearanceSystem"/>), are worn on their bodies by racks of their own (<see cref="ShowRemote"/>);
/// fitting stays one heavy job a frame across every rack.
/// </summary>
public sealed class PicassoDresserSystem : GameObjectSystem
{
	const string FileName = "dresser.json";

	PlayerController _player;
	PicassoBodyShape _shape;
	PicassoCosmeticRack _rack;
	PicassoPoser _poser = new PicassoPoser();
	List<PicassoCosmeticsRemote> _remotes = new List<PicassoCosmeticsRemote>();
	// Which other player's rack fits first this frame: turns round, so one player's fitting can't hold up the rest
	int _firstRemote;
	// The character whose cosmetics are loaded (its model's path); null until a body is first seen
	string _character = null;
	// Cosmetics worn instead of yours, unsaved (previews, the code editor's live preview); null when none
	List<PicassoCosmetic> _tryOn;
	string _tryOnJson = "";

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
		_rack = new PicassoCosmeticRack( Rules, Catalog, _shape );
		Pose = Poses.Default;
		// After the animation has posed the body, so pinned items ride their bones where they are this frame
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 1, Apply, "PicassoDresser" );
	}

	/// <summary>The local player's body, or null while there is none.</summary>
	public SkinnedModelRenderer Body
	{
		get
		{
			if ( !_player.IsValid() ) _player = Scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );
			return _player.IsValid() ? _player.Renderer : null;
		}
	}

	/// <summary>Whether another cosmetic fits: at most <see cref="PicassoCosmeticRules.Cap"/>.</summary>
	public bool CanWear => Cosmetics.Worn.Count < Rules.Cap;

	/// <summary>Puts on <paramref name="item"/> (two of the same are fine), unless the cap is reached; returns its index or -1.</summary>
	public int Wear( PicassoCosmeticItem item )
	{
		if ( !CanWear ) return -1;

		var cosmetic = new PicassoCosmetic();
		cosmetic.Item = item.Path;
		Cosmetics.Worn.Add( cosmetic );
		Save();
		return Cosmetics.Worn.Count - 1;
	}

	/// <summary>Takes off the cosmetic at <paramref name="index"/>.</summary>
	public void TakeOff( int index )
	{
		if ( index < 0 || index >= Cosmetics.Worn.Count ) return;

		Cosmetics.Worn.RemoveAt( index );
		Save();
	}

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

		// Yours first: your fitting comes before anyone else's
		var busy = false;
		var body = Body;
		if ( body.IsValid() )
		{
			var character = body.Model?.ResourcePath ?? "";
			if ( character != _character ) SwitchTo( character );

			if ( Posing ) _poser.Hold( body, Pose );
			else _poser.Release();

			busy = _rack.Apply( body, _tryOn ?? Cosmetics.Worn, false );
		}

		// Other players: placed only on screen and near (see PicassoAppearanceSight), hidden beyond its detail range;
		// their fitting takes the frame's one heavy step for other players, and only when yours left it free
		var count = _remotes.Count;
		if ( count == 0 ) return;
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
			}
			if ( !remote.Sight.Detailed ) continue;

			var free = !busy && network.HeavyFree;
			if ( !remote.Rack.Apply( remote.Body, remote.Worn, !free ) || !free ) continue;
			network.TakeHeavy();
			busy = true;
		}
	}

	/// <summary>
	/// Wears another player's cosmetics (<paramref name="worn"/>, at most <see cref="PicassoCosmeticRules.Cap"/>) on
	/// their <paramref name="body"/> from now on, in place of the last ones shown for <paramref name="id"/>; null takes
	/// them all off. <paramref name="sight"/> (theirs, kept up by the network) says when to place and show them.
	/// </summary>
	public void ShowRemote( string id, SkinnedModelRenderer body, List<PicassoCosmetic> worn, PicassoAppearanceSight sight )
	{
		var index = RemoteIndex( id );
		if ( index >= 0 && (worn is null || sight is null || !body.IsValid() || _remotes[index].Body != body) )
		{
			_remotes[index].Rack.Clear();
			_remotes.RemoveAt( index );
			index = -1;
		}
		if ( worn is null || sight is null || !body.IsValid() ) return;

		while ( worn.Count > Rules.Cap ) worn.RemoveAt( worn.Count - 1 );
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
		remote.Rack = new PicassoCosmeticRack( Rules, Catalog, _shape );
		// Their skins are kept by their player object (a stand-in's is its body's), as the network hands them on
		var player = body.GameObject.Components.GetInAncestorsOrSelf<PlayerController>();
		remote.Rack.Player = player is not null ? player.GameObject : body.GameObject;
		_remotes.Add( remote );
	}

	/// <summary>Takes <paramref name="id"/>'s cosmetics off their body (they left, or changed character).</summary>
	public void ForgetRemote( string id ) => ShowRemote( id, null, null, null );

	/// <summary>How many other players' racks there are, and the worn item of one, for checks.</summary>
	public int RemoteCount => _remotes.Count;
	public PicassoWornCosmetic RemoteWornAt( string id, int index )
	{
		var at = RemoteIndex( id );
		return at >= 0 ? _remotes[at].Rack.At( index ) : null;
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

	/// <summary>Writes what you wear to your local data, for the character it is on.</summary>
	public void Save()
	{
		Changes++;
		if ( _character is null ) return;
		PicassoCharacterFiles.Write( _character, FileName, Json.Serialize( Cosmetics ) );
	}

	// Another character: the last one's cosmetics are kept, this one's are loaded (or it starts with none)
	void SwitchTo( string character )
	{
		Save();
		_character = character;
		Cosmetics = new PicassoCosmetics();
		var text = PicassoCharacterFiles.Read( character, FileName );
		if ( text is null ) return;

		try
		{
			var saved = Json.Deserialize<PicassoCosmetics>( text );
			if ( saved is null ) return;
			Trim( saved );
			Cosmetics = saved;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read this character's saved cosmetics, starting with none: {e.Message}" );
		}
	}

	// Never more than the cap, whatever a file or an outfit says
	void Trim( PicassoCosmetics cosmetics )
	{
		while ( cosmetics.Worn.Count > Rules.Cap ) cosmetics.Worn.RemoveAt( cosmetics.Worn.Count - 1 );
	}
}
