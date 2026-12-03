/// <summary>
/// Each loadout's picture: your character rendered from the front, full height, by a camera of its own for one frame,
/// <see cref="Width"/>×<see cref="Height"/> PNG in <c>picasso/loadouts/&lt;id&gt;.png</c> (a few KB, synced with the
/// loadout). Pictures are loaded once and kept until the loadout changes or goes; a picture dropped then is freed once
/// nothing shows it any more (<see cref="DropRetired"/>, when the lists showing it are built again).
/// </summary>
public sealed class PicassoLoadoutThumbs
{
	public const int Width = 72;
	public const int Height = 96;
	// Field of view (degrees) of the picture's camera, and how much room is left round the character
	const float Fov = 30f;
	const float Margin = 1.02f;
	const string StudioTag = "picasso-studio";

	Dictionary<string, Texture> _loaded = new Dictionary<string, Texture>();
	// The ids whose kept picture was made here from a fresh render (ours to free); the others came from Texture.Load,
	// the engine's copy, which is never disposed
	Dictionary<string, bool> _made = new Dictionary<string, bool>();
	// Pictures dropped (Forget) that a list may still show until it is built again
	List<Texture> _retired = new List<Texture>();

	/// <summary>The picture file of loadout <paramref name="id"/>.</summary>
	public static string PathOf( string id ) => PicassoLoadoutStore.Folder + "/" + id + ".png";

	/// <summary>
	/// Renders <paramref name="body"/> (your character) into loadout <paramref name="id"/>'s picture, with the tags the
	/// scene's camera draws (so the menu's studio shows behind it when it is open); false when it couldn't.
	/// </summary>
	public bool Render( Scene scene, SkinnedModelRenderer body, string id )
	{
		var main = scene.Camera;
		if ( body is null || !body.IsValid() || main is null ) return false;

		var holder = new GameObject( true, "Picasso Loadout Picture" );
		holder.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		try
		{
			var camera = holder.AddComponent<CameraComponent>();
			camera.IsMainCamera = false;
			camera.Enabled = false;
			camera.FieldOfView = Fov;
			camera.BackgroundColor = main.BackgroundColor;
			camera.ZNear = 4f;
			// The menu's studio behind your character while the menu is open, the world otherwise
			if ( main.RenderTags.Has( StudioTag ) ) camera.RenderTags.Add( StudioTag );

			var bounds = body.Bounds;
			var centre = bounds.Center;
			var height = MathF.Max( bounds.Size.z, 8f ) * Margin;
			// Far enough that the whole height fits the vertical field of view
			var distance = height * 0.5f / MathF.Tan( Fov * 0.5f * MathF.PI / 180f );
			var forward = body.WorldRotation.Forward.WithZ( 0f );
			if ( forward.Length < 0.01f ) forward = Vector3.Forward;
			forward = forward.Normal;
			holder.WorldPosition = centre + forward * distance;
			holder.WorldRotation = Rotation.LookAt( -forward, Vector3.Up );

			// In first person the body draws only its shadow: shown for the picture, then as it was
			var hidden = new List<ModelRenderer>();
			foreach ( var renderer in body.GameObject.Root.GetComponentsInChildren<ModelRenderer>( true ) )
			{
				if ( renderer.RenderType != ModelRenderer.ShadowRenderType.ShadowsOnly ) continue;
				renderer.RenderType = ModelRenderer.ShadowRenderType.On;
				hidden.Add( renderer );
			}
			var bitmap = new Bitmap( Width, Height );
			camera.RenderToBitmap( bitmap, false );
			foreach ( var renderer in hidden ) renderer.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
			var png = bitmap.ToPng();
			if ( png is null || png.Length == 0 )
			{
				bitmap.Dispose();
				return false;
			}
			FileSystem.Data.WriteAllBytes( PathOf( id ), png );
			// Kept from the bitmap in hand: the engine's Texture.Load keeps a file's first picture for the session
			Forget( id );
			_loaded[id] = bitmap.ToTexture( true );
			_made[id] = true;
			bitmap.Dispose();
			return true;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't render a picture: {e.Message}" );
			return false;
		}
		finally
		{
			holder.Destroy();
		}
	}

	/// <summary>Loadout <paramref name="id"/>'s picture, or null when it has none.</summary>
	public Texture Of( string id )
	{
		if ( _loaded.ContainsKey( id ) ) return _loaded[id];
		var path = PathOf( id );
		var texture = FileSystem.Data.FileExists( path ) ? Load( path ) : null;
		_loaded[id] = texture;
		return texture;
	}

	// The picture file through the engine (scripts can't read a file's bytes: ReadAllBytes is a Span, "Scoped values
	// require typed execution"); null when it can't be read
	static Texture Load( string path )
	{
		try
		{
			return Texture.Load( FileSystem.Data, path, false );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	/// <summary>Gives loadout <paramref name="to"/> a copy of <paramref name="from"/>'s picture (a duplicate).</summary>
	public void CopyPicture( string from, string to )
	{
		var texture = Of( from );
		if ( texture is null ) return;
		try
		{
			var bitmap = texture.GetBitmap( 0 );
			if ( bitmap is null ) return;
			FileSystem.Data.WriteAllBytes( PathOf( to ), bitmap.ToPng() );
			bitmap.Dispose();
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't copy a picture: {e.Message}" );
		}
	}

	/// <summary>Drops the kept picture (it changed, or the loadout went); it is freed by <see cref="DropRetired"/>.</summary>
	public void Forget( string id )
	{
		if ( !_loaded.ContainsKey( id ) ) return;
		var texture = _loaded[id];
		_loaded.Remove( id );
		var made = _made.ContainsKey( id );
		_made.Remove( id );
		if ( texture is not null && made ) _retired.Add( texture );
	}

	/// <summary>Whether pictures wait to be freed (<see cref="DropRetired"/>).</summary>
	public bool HasRetired => _retired.Count > 0;

	/// <summary>Frees the dropped pictures: call once nothing built before the drop shows them.</summary>
	public void DropRetired()
	{
		foreach ( var texture in _retired ) texture.Dispose();
		_retired.Clear();
	}
}
