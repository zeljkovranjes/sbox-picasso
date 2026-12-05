/// <summary>
/// The weapon in your hands: its world model's renderer and its first-person view model's (looked up only when the
/// weapon's objects change), a dresser on each, its display name, the weapons you carry, and picking its parts in 3D
/// (the world model's, in its own space) with an outline on the part.
/// </summary>
public sealed class PicassoWeaponHands
{
	// How often to look for your player while there is none (seconds), as PicassoCharacterWatch does
	const float FindSeconds = 0.1f;
	// How often to look for the held weapon's renderer while its world model has none with a model yet (seconds)
	const float LoadSeconds = 0.25f;
	// Models kept for keys outside your inventory (the items last asked about)
	const int MostOtherModels = 4;

	Scene _scene;
	PicassoWeaponStore _store;
	PicassoItemShapes _shapes;
	Dictionary<string, string> _names = new Dictionary<string, string>();
	// Each key's model, loaded once (null when it has none): a cosmetic's key is its .clothing path, not a model. Kept
	// for the weapons you carry and the last few other keys asked about (oldest first in _modelOrder)
	Dictionary<string, Model> _models = new Dictionary<string, Model>();
	List<string> _modelOrder = new List<string>();
	float _lookedAt = -1000f;

	PlayerController _player;
	PlayerInventory _inventory;
	GameObject _inventoryOwner;
	GameObject _worldObject;
	ModelRenderer _worldRenderer;
	float _worldLookedAt = -1000f;
	float _viewLookedAt = -1000f;
	GameObject _viewObject;
	SkinnedModelRenderer _viewRenderer;

	public PicassoWeaponHands( Scene scene, PicassoWeaponStore store, PicassoItemShapes shapes, PicassoItemSkinDresser world, PicassoItemSkinDresser view )
	{
		_scene = scene;
		_store = store;
		_shapes = shapes;
		World = world;
		// A world model hangs still on the hand as made: part by part even when it has bones (a mounted game's weapon),
		// as Paint picks and paints it
		World.Rigid = true;
		View = view;
	}

	/// <summary>The dressers on the world model and on the first-person view model.</summary>
	public PicassoItemSkinDresser World { get; private set; }
	public PicassoItemSkinDresser View { get; private set; }

	/// <summary>The held weapon's key (its world model's path), "" when you hold none.</summary>
	public string Held { get; private set; } = "";

	/// <summary>The held weapon's world model object (what the game hangs on your hand), or null.</summary>
	public GameObject WorldObject => _worldObject;

	/// <summary>The held weapon's world model renderer: skinned, or a plain one (the toolgun's), or null.</summary>
	public ModelRenderer WorldRenderer => _worldRenderer;
	public SkinnedModelRenderer ViewRenderer => _viewRenderer;

	/// <summary>
	/// The renderer that draws a weapon's world model <paramref name="world"/>: the first renderer of it, skinned or not
	/// (the Sandbox toolgun's is a plain <c>ModelRenderer</c>, mounted games' weapons may be either), never one of
	/// Picasso's own (its skin parts, paint, props and outlines hang under the item, named "Picasso …"); null for none.
	/// </summary>
	public static ModelRenderer RendererOf( GameObject world )
	{
		if ( world is null || !world.IsValid() ) return null;
		foreach ( var renderer in world.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ) )
			if ( renderer.IsValid() && renderer.Model is not null && !Picasso( renderer.GameObject, world ) ) return renderer;
		return null;
	}

	// Whether an object (or one above it, up to the world model) is one of Picasso's
	static bool Picasso( GameObject at, GameObject world )
	{
		for ( var o = at; o is not null && o.IsValid() && o != world; o = o.Parent )
			if ( o.Name.StartsWith( "Picasso" ) ) return true;
		return false;
	}

	public PlayerController LocalPlayer
	{
		get
		{
			if ( _player.IsValid() ) return _player;
			var now = RealTime.Now;
			if ( now - _lookedAt < FindSeconds && now >= _lookedAt ) return null;
			_lookedAt = now;
			_player = null;
			foreach ( var controller in _scene.GetAllComponents<PlayerController>() )
			{
				if ( controller.IsProxy ) continue;
				_player = controller;
				break;
			}
			return _player.IsValid() ? _player : null;
		}
	}

	/// <summary>Looks the held weapon's renderers up again when its objects changed.</summary>
	public void Find()
	{
		var player = LocalPlayer;
		if ( player is null )
		{
			_worldObject = null;
			_worldRenderer = null;
			_viewObject = null;
			_viewRenderer = null;
			Held = "";
			return;
		}

		if ( _inventoryOwner != player.GameObject || !_inventory.IsValid() )
		{
			_inventoryOwner = player.GameObject;
			_inventory = player.GameObject.Components.Get<PlayerInventory>( FindMode.EverythingInSelfAndDescendants );
		}

		var weapon = _inventory.IsValid() ? _inventory.ActiveWeapon : null;
		var world = weapon.IsValid() ? weapon.WorldModel : null;
		// A mounted game's weapon gets its model a moment after its world model is made: looked for again a few times a
		// second until a renderer has one
		var now = RealTime.Now;
		var waiting = _worldRenderer is null && world.IsValid() && (now - _worldLookedAt >= LoadSeconds || now < _worldLookedAt);
		if ( world != _worldObject || (_worldRenderer is not null && !_worldRenderer.IsValid()) || waiting )
		{
			_worldObject = world;
			_worldLookedAt = now;
			_worldRenderer = RendererOf( world );
		}

		var view = weapon.IsValid() ? weapon.ViewModel : null;
		var viewWaiting = _viewRenderer is null && view.IsValid() && (now - _viewLookedAt >= LoadSeconds || now < _viewLookedAt);
		if ( view != _viewObject || (_viewRenderer is not null && !_viewRenderer.IsValid()) || viewWaiting )
		{
			_viewObject = view;
			_viewLookedAt = now;
			// The game's ViewModel's renderer, or a mounted game's view model's weapon renderer
			_viewRenderer = PicassoCharacterWatch.ViewWeaponIn( view );
		}

		var held = _worldRenderer is not null && _worldRenderer.IsValid() && _worldRenderer.Model is not null ? _worldRenderer.Model.ResourcePath ?? "" : "";
		if ( held != Held && held != "" ) Learn( held, weapon.DisplayName );
		Held = held;
	}

	// The held weapon's name, kept for its key; its skins' set takes it too (that is how a weapon outside weapons/, a
	// mounted game's, is known as one when it isn't in your hands)
	void Learn( string key, string token )
	{
		var name = Readable( token );
		if ( name == "" ) name = FileName( key );
		if ( key == "" || name == "" ) return;
		_names[key] = name;
		var set = _store.Library.Find( key );
		if ( set is not null && set.Name != name )
		{
			set.Name = name;
			_store.SaveSoon();
		}
	}

	// A display name as people read it: the game's names are localisation tokens ("#weapon.name.physgun",
	// "#asset.toolgun.title") that scripts can't look up, so a token gives its last word ("Physgun"), or the one before
	// a closing "title" or "name" ("Toolgun")
	static string Readable( string name )
	{
		var text = (name ?? "").Trim();
		if ( !text.StartsWith( "#" ) && !text.Contains( ".name." ) ) return text;
		var words = text.TrimStart( '#' ).Split( '.' );
		var at = words.Length - 1;
		if ( at > 0 && (words[at] == "title" || words[at] == "name") ) at--;
		var word = words[at].Replace( '_', ' ' );
		return word == "" ? "" : char.ToUpperInvariant( word[0] ) + word.Substring( 1 );
	}

	public string WeaponName( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return "";
		if ( _names.ContainsKey( key ) ) return _names[key];
		var set = _store.Library.Find( key );
		if ( set is not null && set.Name != "" ) return set.Name;
		var file = FileName( key );
		return file == "" ? key : file;
	}

	// A model path's file name as people read it ("weapons/m4a1/w_m4a1.vmdl" gives "M4a1"), "" for none
	static string FileName( string key )
	{
		var file = key ?? "";
		var slash = file.LastIndexOf( '/' );
		if ( slash >= 0 ) file = file.Substring( slash + 1 );
		var dot = file.LastIndexOf( '.' );
		if ( dot > 0 ) file = file.Substring( 0, dot );
		if ( file.StartsWith( "w_" ) || file.StartsWith( "v_" ) ) file = file.Substring( 2 );
		file = file.Replace( '_', ' ' );
		return file == "" ? "" : char.ToUpperInvariant( file[0] ) + file.Substring( 1 );
	}

	public List<string> KnownWeapons()
	{
		var keys = new List<string>();
		if ( Held != "" ) keys.Add( Held );
		if ( _inventory.IsValid() )
		{
			foreach ( var weapon in _inventory.Weapons )
			{
				var key = KeyOf( weapon );
				if ( key != "" && !keys.Contains( key ) ) keys.Add( key );
			}
		}
		foreach ( var set in _store.Library.Items )
		{
			// A set made after its weapon was last picked up takes the weapon's name now
			if ( set.Name == "" && _names.ContainsKey( set.Item ) )
			{
				set.Name = _names[set.Item];
				_store.SaveSoon();
			}
			if ( set.Skins.Count > 0 && !keys.Contains( set.Item ) && IsWeapon( set ) ) keys.Add( set.Item );
		}
		return keys;
	}

	// Whether a library item is a weapon's: the game's own (under weapons/) or one held before, mounted games' too
	// (a held weapon's set is named after it; a cosmetic's key is its .clothing path and its set has no name)
	static bool IsWeapon( PicassoItemSkinSet set )
	{
		var key = set.Item ?? "";
		return key.StartsWith( "weapons/" ) || (set.Name != "" && !key.EndsWith( ".clothing" ));
	}

	// A weapon's key: its world model's path (from the prefab when it isn't in your hands)
	string KeyOf( BaseCombatWeapon weapon )
	{
		if ( !weapon.IsValid() ) return "";
		var world = weapon.WorldModel.IsValid() ? weapon.WorldModel : weapon.WorldModelPrefab;
		var renderer = RendererOf( world );
		var key = renderer is not null ? renderer.Model.ResourcePath ?? "" : "";
		if ( key != "" && !_names.ContainsKey( key ) && Readable( weapon.DisplayName ) != "" ) _names[key] = Readable( weapon.DisplayName );
		return key;
	}

	// ---- Parts

	/// <summary>The held weapon's shape when it is the one asked for; another item's when its model has no bones (rigid).</summary>
	public PicassoItemShape PartShape( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return null;
		if ( key == Held ) return World.Parted ? _shapes.Of( _worldRenderer.Model ) : null;
		var model = ModelOf( key );
		if ( model is null || model.BoneCount > 0 ) return null;
		return _shapes.Of( model );
	}

	// The model a key names: a model path as it is, a .clothing path through its clothing's model
	Model ModelOf( string key )
	{
		if ( _models.ContainsKey( key ) )
		{
			_modelOrder.Remove( key );
			_modelOrder.Add( key );
			return _models[key];
		}
		var path = key;
		if ( key.EndsWith( ".clothing" ) )
		{
			var clothing = GameResource.Load<Clothing>( key );
			path = clothing is null ? "" : clothing.Model ?? "";
		}
		Model model = null;
		if ( path != "" )
		{
			var loaded = Model.Load( path );
			if ( loaded is not null && !loaded.IsError ) model = loaded;
		}
		_models[key] = model;
		_modelOrder.Add( key );
		TrimModels();
		return model;
	}

	// Lets the models of keys you don't carry go, past the last few asked about
	void TrimModels()
	{
		var carried = new List<string>();
		if ( _inventory.IsValid() )
		{
			foreach ( var weapon in _inventory.Weapons )
			{
				var key = KeyOf( weapon );
				if ( key != "" ) carried.Add( key );
			}
		}
		var others = 0;
		for ( int i = _modelOrder.Count - 1; i >= 0; i-- )
		{
			var kept = _modelOrder[i];
			if ( carried.Contains( kept ) ) continue;
			others++;
			if ( others <= MostOtherModels ) continue;
			_models.Remove( kept );
			_modelOrder.RemoveAt( i );
		}
	}

	public bool HitsHeld( Ray ray )
	{
		var renderer = World.Drawn;
		if ( renderer is null || !renderer.Enabled ) return false;
		var bounds = renderer.Bounds;
		if ( PicassoItemShape.Enters( ray.Position, ray.Forward, bounds.Mins, bounds.Maxs ) < 0f ) return false;
		var shape = World.Shape;
		if ( shape is null || !shape.Ready ) return true;
		return HeldPartIndex( ray ) >= 0;
	}

	public string HeldPartAt( Ray ray )
	{
		var index = HeldPartIndex( ray );
		return index < 0 ? "" : World.Shape.Parts[index].Name;
	}

	int HeldPartIndex( Ray ray )
	{
		var renderer = World.Drawn;
		var shape = World.Shape;
		if ( renderer is null || shape is null || !shape.Ready ) return -1;
		var at = renderer.WorldTransform;
		var from = at.PointToLocal( ray.Position );
		var along = at.Rotation.Inverse * ray.Forward;
		return shape.PartAt( from, along, renderer.BodyGroups );
	}

	public void OutlineHeld( string part )
	{
		var shape = World.Shape;
		World.Outline( shape is null || string.IsNullOrEmpty( part ) ? -1 : shape.IndexOf( part ) );
	}
}
