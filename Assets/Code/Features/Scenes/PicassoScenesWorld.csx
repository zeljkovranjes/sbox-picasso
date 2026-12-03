/// <summary>
/// The World on every machine: the map's own objects (what a map places as objects: props, entity models, lights;
/// never its static brushes) found once by name and place (<see cref="PicassoSceneMapEdit.KeyOf"/>), and the World's
/// edits applied to them locally from the host's synced text: hidden, moved, tinted, another material, a light off or
/// recoloured. An edit taken away puts the object back exactly as the map had it. Applied only on the map the World
/// was made on; objects a map loads later are found on the next look (every 2 s).
/// </summary>
public sealed class PicassoScenesWorld
{
	const float LookSeconds = 2f;

	PicassoScenesSystem _system;
	string _shown = "";
	float _lookedAt = -10f;
	int _indexed = -1;
	Dictionary<string, GameObject> _byKey = new Dictionary<string, GameObject>();
	Dictionary<string, string> _keyOf = new Dictionary<string, string>();
	Dictionary<string, Transform> _original = new Dictionary<string, Transform>();
	Dictionary<string, Color> _tints = new Dictionary<string, Color>();
	Dictionary<string, Material> _materials = new Dictionary<string, Material>();
	Dictionary<string, Color> _lights = new Dictionary<string, Color>();
	List<string> _edited = new List<string>();

	public PicassoScenesWorld( PicassoScenesSystem system )
	{
		_system = system;
	}

	/// <summary>The map's name ("" in a scene without a map).</summary>
	public static string MapName( Scene scene )
	{
		var map = scene.GetAllComponents<MapInstance>().FirstOrDefault();
		return map is not null ? map.MapName ?? "" : scene.Name ?? "";
	}

	/// <summary>The World's edits as shown here.</summary>
	public PicassoSceneMapEdits Edits { get; private set; } = new PicassoSceneMapEdits();

	public void Tick()
	{
		var net = _system.Net;
		if ( net is null ) return;
		var now = RealTime.Now;
		var text = (net.WorldMap ?? "") == MapName( _system.Scene ) ? net.World ?? "" : "";
		if ( text == _shown && now - _lookedAt < LookSeconds ) return;
		_lookedAt = now;
		if ( text != _shown )
		{
			_shown = text;
			Edits = PicassoSceneMapEdits.Read( text );
		}
		Index();
		Apply();
	}

	// The map's objects, by key, with how the map had them
	void Index()
	{
		var count = 0;
		foreach ( var map in _system.Scene.GetAllComponents<MapInstance>() )
		{
			foreach ( var go in map.GameObject.GetAllObjects( false ) )
			{
				if ( go == map.GameObject || go.Network.Active ) continue;
				if ( go.Components.Get<ModelRenderer>() is null && go.Components.Get<Light>() is null ) continue;
				count++;
				var id = go.Id.ToString();
				if ( _keyOf.ContainsKey( id ) ) continue;
				var key = PicassoSceneMapEdit.KeyOf( go.Name, go.WorldPosition.x, go.WorldPosition.y, go.WorldPosition.z );
				if ( _byKey.ContainsKey( key ) ) continue;
				_keyOf[id] = key;
				_byKey[key] = go;
				_original[key] = go.WorldTransform;
				var r = go.Components.Get<ModelRenderer>();
				if ( r is not null ) _tints[key] = r.Tint;
				if ( r is not null ) _materials[key] = r.MaterialOverride;
				var light = go.Components.Get<Light>();
				if ( light is not null ) _lights[key] = light.LightColor;
			}
		}
		_indexed = count;
	}

	/// <summary>The key of a map object (or one of its parts), "" for anything else.</summary>
	public string KeyOf( GameObject go )
	{
		while ( go is not null && go.IsValid() )
		{
			var id = go.Id.ToString();
			if ( _keyOf.ContainsKey( id ) ) return _keyOf[id];
			go = go.Parent;
		}
		return "";
	}

	/// <summary>The map object of <paramref name="key"/>, or null.</summary>
	public GameObject ObjectOf( string key ) => key is not null && _byKey.ContainsKey( key ) ? _byKey[key] : null;

	/// <summary>The map object <paramref name="ray"/> meets first (by its model's bounds), within <paramref name="reach"/>; "" for none.</summary>
	public string MapObjectAt( Ray ray, float reach )
	{
		var found = "";
		var nearest = reach;
		foreach ( var pair in _byKey )
		{
			var go = pair.Value;
			if ( !go.IsValid() ) continue;
			var r = go.Components.Get<ModelRenderer>();
			if ( r is null ) continue;
			var at = PicassoCosmeticRack.Enters( ray, r.Bounds );
			if ( at < 0f || at >= nearest ) continue;
			nearest = at;
			found = pair.Key;
		}
		return found;
	}

	void Apply()
	{
		// What was edited and isn't any more goes back as the map had it
		for ( int i = _edited.Count - 1; i >= 0; i-- )
		{
			if ( Edits.Find( _edited[i] ) is not null ) continue;
			Restore( _edited[i] );
			_edited.RemoveAt( i );
		}
		for ( int i = 0; i < Edits.All.Count; i++ )
		{
			var edit = Edits.All[i];
			var go = ObjectOf( edit.Key );
			if ( go is null || !go.IsValid() ) continue;
			if ( !_edited.Contains( edit.Key ) ) _edited.Add( edit.Key );
			go.Enabled = !edit.Hidden;
			var original = _original[edit.Key];
			if ( edit.Moved )
			{
				go.WorldPosition = new Vector3( edit.X, edit.Y, edit.Z );
				go.WorldRotation = Rotation.From( edit.Pitch, edit.Yaw, edit.Roll );
				go.WorldScale = edit.Scale;
			}
			else go.WorldTransform = original;
			var r = go.Components.Get<ModelRenderer>();
			if ( r is not null )
			{
				r.Tint = PicassoScenesView.ColourOf( edit.Tint, _tints.ContainsKey( edit.Key ) ? _tints[edit.Key] : Color.White );
				// The map's own override comes back exactly when the edit sets none
				var own = _materials.ContainsKey( edit.Key ) ? _materials[edit.Key] : null;
				var material = edit.Finish != "" ? PicassoFinishMaterials.Get( edit.Finish ) : PicassoScenesView.MaterialOf( edit.Material );
				r.MaterialOverride = material ?? own;
			}
			var light = go.Components.Get<Light>();
			if ( light is not null )
			{
				var colour = PicassoScenesView.ColourOf( edit.LightColour, _lights.ContainsKey( edit.Key ) ? _lights[edit.Key] : Color.White );
				light.Enabled = edit.LightOn;
				light.LightColor = edit.Brightness >= 0f ? new Color( colour.r * edit.Brightness, colour.g * edit.Brightness, colour.b * edit.Brightness, colour.a ) : colour;
			}
		}
	}

	void Restore( string key )
	{
		var go = ObjectOf( key );
		if ( go is null || !go.IsValid() ) return;
		go.Enabled = true;
		go.WorldTransform = _original[key];
		var r = go.Components.Get<ModelRenderer>();
		if ( r is not null )
		{
			if ( _tints.ContainsKey( key ) ) r.Tint = _tints[key];
			r.MaterialOverride = _materials.ContainsKey( key ) ? _materials[key] : null;
		}
		var light = go.Components.Get<Light>();
		if ( light is not null )
		{
			light.Enabled = true;
			if ( _lights.ContainsKey( key ) ) light.LightColor = _lights[key];
		}
	}
}
