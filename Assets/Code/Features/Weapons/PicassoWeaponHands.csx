/// <summary>
/// The weapon in your hands: its world model's renderer and its first-person view model's (looked up only when the
/// weapon's objects change), a dresser on each, its display name, the weapons you carry, and picking its parts in 3D
/// (the world model's, in its own space) with an outline on the part.
/// </summary>
public sealed class PicassoWeaponHands
{
	// How often to look for your player while there is none (seconds), as PicassoCharacterWatch does
	const float FindSeconds = 0.1f;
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
	SkinnedModelRenderer _worldRenderer;
	GameObject _viewObject;
	SkinnedModelRenderer _viewRenderer;

	public PicassoWeaponHands( Scene scene, PicassoWeaponStore store, PicassoItemShapes shapes, PicassoItemSkinDresser world, PicassoItemSkinDresser view )
	{
		_scene = scene;
		_store = store;
		_shapes = shapes;
		World = world;
		View = view;
	}

	/// <summary>The dressers on the world model and on the first-person view model.</summary>
	public PicassoItemSkinDresser World { get; private set; }
	public PicassoItemSkinDresser View { get; private set; }

	/// <summary>The held weapon's key (its world model's path), "" when you hold none.</summary>
	public string Held { get; private set; } = "";

	public SkinnedModelRenderer WorldRenderer => _worldRenderer;
	public SkinnedModelRenderer ViewRenderer => _viewRenderer;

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
		if ( world != _worldObject || (_worldRenderer is not null && !_worldRenderer.IsValid()) )
		{
			_worldObject = world;
			_worldRenderer = world.IsValid() ? world.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants ) : null;
			if ( _worldRenderer is not null && _worldRenderer.Model is not null ) Learn( _worldRenderer.Model.ResourcePath ?? "", weapon.DisplayName );
		}

		var view = weapon.IsValid() ? weapon.ViewModel : null;
		if ( view != _viewObject || (_viewRenderer is not null && !_viewRenderer.IsValid()) )
		{
			_viewObject = view;
			var model = view.IsValid() ? view.Components.Get<ViewModel>( FindMode.EverythingInSelfAndDescendants ) : null;
			_viewRenderer = model is not null ? model.Renderer : null;
		}

		Held = _worldRenderer is not null && _worldRenderer.IsValid() && _worldRenderer.Model is not null ? _worldRenderer.Model.ResourcePath ?? "" : "";
	}

	void Learn( string key, string token )
	{
		var name = Readable( token );
		if ( key == "" || name == "" ) return;
		_names[key] = name;
		var set = _store.Library.Find( key );
		if ( set is not null && set.Name != name )
		{
			set.Name = name;
			_store.SaveSoon();
		}
	}

	// A display name as people read it: the game's names are localisation tokens ("#weapon.name.physgun") that scripts
	// can't look up, so a token gives its last word ("Physgun")
	static string Readable( string name )
	{
		var text = (name ?? "").Trim();
		if ( !text.StartsWith( "#" ) && !text.Contains( ".name." ) ) return text;
		var dot = text.LastIndexOf( '.' );
		var word = (dot >= 0 ? text.Substring( dot + 1 ) : text.TrimStart( '#' )).Replace( '_', ' ' );
		return word == "" ? "" : char.ToUpperInvariant( word[0] ) + word.Substring( 1 );
	}

	public string WeaponName( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return "";
		if ( _names.ContainsKey( key ) ) return _names[key];
		var set = _store.Library.Find( key );
		if ( set is not null && set.Name != "" ) return set.Name;

		var file = key;
		var slash = file.LastIndexOf( '/' );
		if ( slash >= 0 ) file = file.Substring( slash + 1 );
		var dot = file.LastIndexOf( '.' );
		if ( dot > 0 ) file = file.Substring( 0, dot );
		if ( file.StartsWith( "w_" ) || file.StartsWith( "v_" ) ) file = file.Substring( 2 );
		file = file.Replace( '_', ' ' );
		return file == "" ? key : char.ToUpperInvariant( file[0] ) + file.Substring( 1 );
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
			if ( set.Skins.Count > 0 && !keys.Contains( set.Item ) && set.Item.StartsWith( "weapons/" ) ) keys.Add( set.Item );
		return keys;
	}

	// A weapon's key: its world model's path (from the prefab when it isn't in your hands)
	string KeyOf( BaseCombatWeapon weapon )
	{
		if ( !weapon.IsValid() ) return "";
		var world = weapon.WorldModel.IsValid() ? weapon.WorldModel : weapon.WorldModelPrefab;
		if ( world is null ) return "";
		var renderer = world.Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		var key = renderer is not null && renderer.Model is not null ? renderer.Model.ResourcePath ?? "" : "";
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
		var renderer = World.Renderer;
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
		var renderer = World.Renderer;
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
