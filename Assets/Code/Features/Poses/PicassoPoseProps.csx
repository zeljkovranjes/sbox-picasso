/// <summary>
/// The props of one character's pose scene, made on this machine only (never networked, never saved with the map):
/// each loaded through the Sandbox game's own spawners (a stock model, a mounted game's model, an sbox.game package),
/// shown only once it really loaded (never an error model), riding its bone each frame or standing where placed.
/// A prop whose game isn't mounted here, or whose model isn't installed, is left out.
/// </summary>
public sealed class PicassoPoseProps
{
	public const string Tag = "picasso-prop";

	List<PicassoPoseProp> _props = new List<PicassoPoseProp>();
	List<GameObject> _objects = new List<GameObject>();
	List<PropSpawner> _loading = new List<PropSpawner>();
	List<MountSpawner> _mountLoading = new List<MountSpawner>();
	List<int> _bones = new List<int>();
	SkinnedModelRenderer _body;
	PicassoPoseBody _rig;
	string _shown = "";

	/// <summary>How many props stand now (loaded and shown).</summary>
	public int Shown
	{
		get
		{
			var count = 0;
			foreach ( var go in _objects )
				if ( go.IsValid() && go.Enabled ) count++;
			return count;
		}
	}

	/// <summary>The prop objects in order (null while loading or left out), for the editor's picking.</summary>
	public List<GameObject> Objects => _objects;

	/// <summary>
	/// Shows <paramref name="props"/> on <paramref name="body"/> (null or empty takes them all away). <paramref name="key"/>
	/// is what they were made from (JSON): the same key changes nothing; a different one moves the ones of the same
	/// model in place and makes the rest again.
	/// </summary>
	public void Show( SkinnedModelRenderer body, PicassoPoseBody rig, List<PicassoPoseProp> props, string key )
	{
		if ( key == _shown && body == _body ) return;
		_shown = key;
		_body = body;
		_rig = rig;
		var wanted = props ?? new List<PicassoPoseProp>();
		// Same models in the same order keep their objects (a move doesn't reload)
		var same = wanted.Count == _props.Count;
		for ( int i = 0; same && i < wanted.Count; i++ ) same = wanted[i].Model == _props[i].Model;
		if ( !same ) Clear();
		_props = new List<PicassoPoseProp>();
		foreach ( var prop in wanted ) _props.Add( prop );
		if ( same )
		{
			MapBones();
			return;
		}

		foreach ( var prop in _props )
		{
			_objects.Add( null );
			if ( prop.Mount != "" )
			{
				// Only from a game mounted here: the Sandbox game's listing says whether this path is one of its
				_mountLoading.Add( MountedPrefabs.IsListed( prop.Model ) || FileSystem.Mounted.FileExists( prop.Model + "_c" ) ? new MountSpawner( prop.Model, "" ) : null );
				_loading.Add( null );
			}
			else
			{
				var installed = prop.Package != "" || FileSystem.Mounted.FileExists( prop.Model + "_c" );
				_loading.Add( installed ? new PropSpawner( prop.Package != "" ? prop.Package : prop.Model ) : null );
				_mountLoading.Add( null );
			}
		}
		MapBones();
	}

	void MapBones()
	{
		_bones.Clear();
		foreach ( var prop in _props )
		{
			var bone = -1;
			if ( prop.Bone != "" && _rig is not null )
			{
				var name = _rig.BoneForRole.Invoke( prop.Bone );
				bone = name == "" ? -1 : _rig.Skeleton.IndexOf( name );
			}
			_bones.Add( bone );
		}
	}

	/// <summary>Finishes loading and keeps each prop on its bone or place. Call every frame while any are wanted.</summary>
	public void Update()
	{
		if ( _props.Count == 0 ) return;
		if ( !_body.IsValid() )
		{
			Clear();
			return;
		}
		var world = _body.WorldTransform;
		for ( int i = 0; i < _props.Count; i++ )
		{
			if ( _objects[i] is null && !Make( i ) ) continue;
			var go = _objects[i];
			if ( !go.IsValid() ) continue;
			var prop = _props[i];
			var anchor = world;
			var bone = _bones[i];
			if ( bone >= 0 && _body.SceneModel is not null ) anchor = _body.SceneModel.GetBoneWorldTransform( bone );
			var local = new Transform( prop.At(), Rotation.From( prop.Turn() ), prop.Scale );
			go.WorldTransform = anchor.WithScale( world.Scale ).ToWorld( local );
			// A prop with bones holds its animation's frame (changed in the editor without making it again)
			if ( prop.Sequence == "" ) continue;
			var skinned = go.GetComponent<SkinnedModelRenderer>();
			if ( skinned is null ) continue;
			if ( skinned.Sequence.Name != prop.Sequence )
			{
				skinned.UseAnimGraph = false;
				skinned.Sequence.Name = prop.Sequence;
				skinned.Sequence.PlaybackRate = 0f;
			}
			if ( MathF.Abs( skinned.Sequence.TimeNormalized - prop.Frame ) > 0.001f ) skinned.Sequence.TimeNormalized = prop.Frame;
		}
	}

	// Makes prop i's object once its model has loaded; false while it is still loading (or never will)
	bool Make( int i )
	{
		Model model = null;
		var spawner = _loading[i];
		var mount = _mountLoading[i];
		if ( spawner is not null )
		{
			if ( !spawner.Loading.IsCompleted ) return false;
			if ( spawner.IsReady ) model = spawner.Model;
			_loading[i] = null;
		}
		else if ( mount is not null )
		{
			if ( !mount.Loading.IsCompleted ) return false;
			if ( mount.HasModel ) model = mount.Model;
			_mountLoading[i] = null;
		}
		else return false;

		// Never an error model: a prop that didn't load stays out
		if ( model is null || model.IsError ) return false;

		var prop = _props[i];
		var go = new GameObject( true, "Picasso prop " + model.ResourceName );
		go.Flags = go.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		go.NetworkMode = NetworkMode.Never;
		go.Tags.Add( Tag );
		go.Tags.Add( "picasso-studio" );
		go.Tags.Add( PicassoPoseThumbs.Tag );
		if ( model.BoneCount > 1 )
		{
			var skinned = go.AddComponent<SkinnedModelRenderer>();
			skinned.Model = model;
			if ( prop.Sequence != "" )
			{
				skinned.UseAnimGraph = false;
				skinned.Sequence.Name = prop.Sequence;
				skinned.Sequence.PlaybackRate = 0f;
				skinned.Sequence.TimeNormalized = prop.Frame;
			}
		}
		else
		{
			var renderer = go.AddComponent<ModelRenderer>();
			renderer.Model = model;
		}
		_objects[i] = go;
		return true;
	}

	/// <summary>Takes every prop away.</summary>
	public void Clear()
	{
		foreach ( var go in _objects )
			if ( go.IsValid() ) go.Destroy();
		_objects.Clear();
		_loading.Clear();
		_mountLoading.Clear();
		_props.Clear();
		_bones.Clear();
		_shown = "";
	}
}
