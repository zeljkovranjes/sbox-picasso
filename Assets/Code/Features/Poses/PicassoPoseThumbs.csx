/// <summary>
/// Small pictures of emotes and poses on your character, made one at a time and kept while the Poses page is open: a
/// stand-in far below the world with its own lights and camera, posed with a <see cref="PicassoPosePlayer"/>, given
/// two frames to settle, then drawn into a 96 by 120 bitmap. The stand-in is the body poses drive (a worn model that
/// rides a hidden citizen is bone-merged onto a stand-in of that citizen, as on your character: the worn model alone
/// can't take the pose). Also the PNG picture a saved or shared pose carries. Your model changing starts over (the old
/// pictures are freed with the page, as its cards may still show them); <see cref="Destroy"/> frees every picture.
/// </summary>
public sealed class PicassoPoseThumbs
{
	public const string Tag = "picasso-thumb";
	const int Width = PicassoPoseLimits.PictureWidth;
	const int Height = PicassoPoseLimits.PictureHeight;
	// Frames a pose gets to settle before it is drawn
	const int SettleFrames = 2;
	// Far below the world, where nothing else stands
	const float Depth = -30000f;

	GameObject _holder;
	SkinnedModelRenderer _stand;
	CameraComponent _camera;
	PicassoPosePlayer _player = new PicassoPosePlayer();
	PicassoPoseProps _props = new PicassoPoseProps();
	string _model = "";
	Dictionary<string, Texture> _done = new Dictionary<string, Texture>();
	// Pictures of a model you had before: the page's cards may still show them, so they are freed with the page
	List<Texture> _retired = new List<Texture>();
	List<string> _queue = new List<string>();
	List<PicassoEmote> _emotes = new List<PicassoEmote>();
	List<PicassoPoseFile> _poses = new List<PicassoPoseFile>();
	string _drawing = "";
	int _waited;
	Bitmap _bitmap;

	/// <summary>The PNG of the last pose drawn with <see cref="Picture"/>, or null.</summary>
	public byte[] LastPicture { get; private set; }

	/// <summary>The picture for <paramref name="key"/>, or null while it isn't made yet (it is queued: an emote or a pose).</summary>
	public Texture Get( string key, PicassoEmote emote, PicassoPoseFile pose )
	{
		if ( _done.ContainsKey( key ) ) return _done[key];
		if ( !_queue.Contains( key ) )
		{
			_queue.Add( key );
			_emotes.Add( emote );
			_poses.Add( pose );
		}
		return null;
	}

	/// <summary>Drops the queue (a page closed or turned): only what is still wanted is asked again.</summary>
	public void Forget()
	{
		_queue.Clear();
		_emotes.Clear();
		_poses.Clear();
	}

	/// <summary>Draws one queued picture at most. Call every frame while pictures are wanted, with your body.</summary>
	public void Step( PicassoPoseSystem poses, SkinnedModelRenderer body )
	{
		if ( !Ready( body ) ) return;

		if ( _drawing == "" )
		{
			if ( _queue.Count == 0 ) return;
			_drawing = _queue[0];
			var emote = _emotes[0];
			var pose = _poses[0];
			_queue.RemoveAt( 0 );
			_emotes.RemoveAt( 0 );
			_poses.RemoveAt( 0 );
			Pose( poses, emote, pose );
			_waited = 0;
			return;
		}
		if ( ++_waited < SettleFrames ) return;

		if ( Render() ) _done[_drawing] = _bitmap.ToTexture( false );
		_drawing = "";
	}

	/// <summary>
	/// The PNG picture of <paramref name="pose"/> on <paramref name="body"/>, drawn now (the pose is applied, then the
	/// caller waits <see cref="SettleFrames"/> frames: call <see cref="PictureReady"/> each frame until it returns true).
	/// False (and no picture) without a body to draw it on.
	/// </summary>
	public bool Picture( PicassoPoseSystem poses, SkinnedModelRenderer body, PicassoPoseFile pose )
	{
		LastPicture = null;
		if ( !Ready( body ) ) return false;
		_drawing = "!picture";
		Pose( poses, null, pose );
		_waited = 0;
		return true;
	}

	/// <summary>True once the picture asked for with <see cref="Picture"/> is in <see cref="LastPicture"/>.</summary>
	public bool PictureReady()
	{
		if ( _drawing != "!picture" ) return LastPicture is not null;
		if ( ++_waited < SettleFrames + 1 ) return false;
		Render();
		var png = _bitmap.ToPng();
		// Kept small enough to share
		LastPicture = png.Length <= PicassoPoseLimits.MostPicture ? png : null;
		_drawing = "";
		return true;
	}

	// The stand-in for `body` made (again when your model changed); false without a body
	bool Ready( SkinnedModelRenderer body )
	{
		if ( body is null || !body.IsValid() || body.Model is null ) return false;
		var driven = PicassoPoseSystem.Driven( body );
		if ( driven is null || !driven.IsValid() || driven.Model is null ) return false;
		var worn = driven == body ? null : body.Model;
		var key = (driven.Model.ResourcePath ?? "") + "|" + (worn is null ? "" : worn.ResourcePath ?? "");
		if ( key != _model )
		{
			_model = key;
			Retire();
			_drawing = "";
			Make( driven.Model, worn );
		}
		else if ( !_holder.IsValid() ) Make( driven.Model, worn );
		return true;
	}

	void Pose( PicassoPoseSystem poses, PicassoEmote emote, PicassoPoseFile pose )
	{
		_player.Release();
		var rig = poses.RigOf( _stand.Model );
		if ( pose is not null )
		{
			_player.HoldPose( _stand, rig, pose );
			_props.Show( _stand, rig, pose.Props, Json.Serialize( pose.Props ) );
		}
		else if ( emote is not null )
		{
			_props.Show( null, null, null, "" );
			// A pose at its frame; an emote a little in, where its gesture shows
			_player.PlayEmote( _stand, rig, emote, poses.TrackOf( emote.Track ), emote.IsPose ? emote.Frame : 0.45f );
		}
	}

	// Draws the stand-in into the bitmap; false when there is no camera
	bool Render()
	{
		if ( !_camera.IsValid() ) return false;
		_props.Update();
		if ( _bitmap is null ) _bitmap = new Bitmap( Width, Height );
		_camera.RenderToBitmap( _bitmap, false );
		return true;
	}

	void Retire()
	{
		foreach ( var texture in _done.Values )
			if ( texture is not null ) _retired.Add( texture );
		_done.Clear();
	}

	// The stand-in (the posed body, and the worn model riding it), its lights and camera, framed on the shown height
	void Make( Model model, Model worn )
	{
		if ( _holder.IsValid() ) _holder.Destroy();
		_player.Release();
		_holder = new GameObject( true, "Picasso pose pictures" );
		_holder.Flags = _holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_holder.NetworkMode = NetworkMode.Never;
		_holder.WorldPosition = new Vector3( 0f, 0f, Depth );

		var stand = new GameObject( _holder, true, "Stand-in" );
		stand.Tags.Add( Tag );
		_stand = stand.AddComponent<SkinnedModelRenderer>();
		_stand.Model = model;
		_stand.UseAnimGraph = false;
		var shown = model;
		if ( worn is not null )
		{
			// The posed body stays unseen; the worn model follows its bones
			_stand.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
			var wear = new GameObject( stand, true, "Worn" );
			wear.Tags.Add( Tag );
			var merged = wear.AddComponent<SkinnedModelRenderer>();
			merged.Model = worn;
			merged.BoneMergeTarget = _stand;
			shown = worn;
		}

		var height = shown.Bounds.Size.z > 1f ? shown.Bounds.Size.z : 72f;
		// Key, fill and rim, each carrying the tag the camera draws (a light without it is left out, and the stand-in
		// came out black); far below the world there is no sky or reflection to light it otherwise
		Lamp( new Vector3( height * 1.2f, height * 0.6f, height * 1.1f ), height, new Color( 3.2f, 3.1f, 3f ) );
		Lamp( new Vector3( height * 1.1f, -height * 0.9f, height * 0.5f ), height, new Color( 1.3f, 1.35f, 1.45f ) );
		Lamp( new Vector3( -height * 0.9f, 0f, height * 1.2f ), height, new Color( 2f, 2f, 2.1f ) );

		var eye = new GameObject( _holder, true, "Camera" );
		var distance = height * 0.5f / MathF.Tan( 15f * MathF.PI / 180f ) * 1.12f;
		eye.LocalPosition = new Vector3( distance, 0f, height * 0.52f );
		eye.LocalRotation = Rotation.FromYaw( 180f );
		_camera = eye.AddComponent<CameraComponent>();
		_camera.FieldOfView = 30f;
		_camera.FovAxis = CameraComponent.Axis.Vertical;
		_camera.BackgroundColor = new Color( 0.043f, 0.039f, 0.047f );
		_camera.RenderTags.Add( Tag );
		_camera.Priority = -100;
		_camera.IsMainCamera = false;
		_camera.Enabled = false;
	}

	// A point light round the stand-in, at `at` from its feet
	void Lamp( Vector3 at, float height, Color colour )
	{
		var lamp = new GameObject( _holder, true, "Light" );
		lamp.Tags.Add( Tag );
		lamp.LocalPosition = at;
		var point = lamp.AddComponent<PointLight>();
		point.Radius = height * 6f;
		point.LightColor = colour;
		point.Shadows = false;
	}

	/// <summary>Takes the stand-in away and frees every picture (the page closed: nothing shows them any more).</summary>
	public void Destroy()
	{
		_player.Release();
		_props.Clear();
		if ( _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_model = "";
		_drawing = "";
		Retire();
		foreach ( var texture in _retired ) texture.Dispose();
		_retired.Clear();
		if ( _bitmap is not null ) _bitmap.Dispose();
		_bitmap = null;
	}
}
