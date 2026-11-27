/// <summary>
/// The editing studio while the menu is open: your character alone on a seamless stage (near-black in the dark theme,
/// warm paper in the light), standing on a floor with a fine grid that fades with distance, lit by studio lights good
/// for judging colour: a warm key 45° front-left and high, a cool fill low front-right, a rim from behind, each placed
/// round the camera's view so the light stays the same as you orbit.
/// - The world is hidden from the menu camera only: it renders just the "picasso-studio" tag, given to the studio, your
///   character (its children inherit it) and your effects' roots ("Picasso effect: …", found every half second).
/// - Everything here is local (NetworkMode.Never, not saved); <see cref="Remove"/> puts the camera's tags and colours
///   and your character's tags back exactly.
/// Cheap: about 50 static grid lines, a floor and three lights, built once per open.
/// </summary>
public sealed class PicassoMenuStudio
{
	const string StudioTag = "picasso-studio";
	const string EffectPrefix = "Picasso effect";
	const float GridStep = 8f;
	const int GridHalf = 12;
	const int MajorEvery = 8;
	const float EffectScanSeconds = 0.5f;

	GameObject _root;
	GameObject _player;
	CameraComponent _camera;
	bool _hadPlayerTag;
	bool _hadCameraTag;
	Color _hadBackground;

	GameObject _key;
	GameObject _fill;
	GameObject _rim;
	GameObject _grid;
	PointLight _keyLight;
	PointLight _fillLight;
	PointLight _rimLight;
	List<LineRenderer> _lines = new List<LineRenderer>();
	List<float> _lineAlphas = new List<float>();
	Vector3 _centre;
	int _themeShown = -1;
	float _scannedAt = -10f;
	List<GameObject> _taggedEffects = new List<GameObject>();

	public bool IsOn => _root.IsValid();

	/// <summary>Builds the studio round <paramref name="player"/> and hides the world from <paramref name="camera"/>.</summary>
	public void Create( Scene scene, CameraComponent camera, GameObject player )
	{
		if ( IsOn || !camera.IsValid() || !player.IsValid() ) return;

		_camera = camera;
		_player = player;
		_root = scene.CreateObject( true );
		_root.Name = "Picasso Studio";
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		_root.Tags.Add( StudioTag );
		_centre = player.WorldPosition;
		_root.WorldPosition = _centre;

		// The grid: lines both ways, the outer ones fainter and every line fading at its ends
		var grid = new GameObject( _root, true, "Picasso Studio Grid" );
		_grid = grid;
		grid.LocalPosition = new Vector3( 0f, 0f, 0.05f );
		var reach = GridHalf * GridStep;
		for ( int axis = 0; axis < 2; axis++ )
		{
			for ( int i = -GridHalf; i <= GridHalf; i++ )
			{
				var line = grid.Components.Create<LineRenderer>();
				line.UseVectorPoints = true;
				var offset = i * GridStep;
				var points = new List<Vector3>();
				for ( int s = -4; s <= 4; s++ )
				{
					var along = s * reach / 4f;
					points.Add( axis == 0 ? new Vector3( offset, along, 0f ) : new Vector3( along, offset, 0f ) );
				}
				line.VectorPoints = points;
				var major = i % MajorEvery == 0;
				line.Width = major ? 0.16f : 0.09f;
				line.Lighting = false;
				line.Opaque = false;
				line.CastShadows = false;
				var nearness = 1f - MathF.Abs( i ) / (GridHalf + 1f);
				_lines.Add( line );
				_lineAlphas.Add( (major ? 0.32f : 0.12f) * nearness * nearness );
			}
		}

		_key = Light( "Picasso Studio Key" );
		_keyLight = _key.Components.Create<PointLight>();
		_fill = Light( "Picasso Studio Fill" );
		_fillLight = _fill.Components.Create<PointLight>();
		_rim = Light( "Picasso Studio Rim" );
		_rimLight = _rim.Components.Create<PointLight>();

		// Only the studio and you, for this camera
		_hadPlayerTag = player.Tags.Has( StudioTag );
		player.Tags.Add( StudioTag );
		_hadCameraTag = camera.RenderTags.Has( StudioTag );
		camera.RenderTags.Add( StudioTag );
		_hadBackground = camera.BackgroundColor;
		_themeShown = -1;
	}

	GameObject Light( string name )
	{
		var light = new GameObject( _root, true, name );
		return light;
	}

	/// <summary>Keeps the studio round you, lit from the camera's view, in the theme's colours. Call every frame.</summary>
	public void Follow( CameraComponent camera, PicassoMenuLightSettings settings, bool dark, bool grid )
	{
		if ( !IsOn || !camera.IsValid() ) return;
		if ( _grid.Enabled != grid ) _grid.Enabled = grid;

		// You may have been moved (a respawn): the studio comes along
		if ( _player.IsValid() && (_player.WorldPosition - _centre).Length > 1f )
		{
			_centre = _player.WorldPosition;
			_root.WorldPosition = _centre;
		}

		var theme = dark ? 1 : 0;
		if ( theme != _themeShown )
		{
			_themeShown = theme;
			var stage = dark ? new Color( 0.027f, 0.024f, 0.024f ) : new Color( 0.933f, 0.855f, 0.714f );
			camera.BackgroundColor = stage;
			var ink = dark ? new Color( 0.973f, 0.922f, 0.831f ) : new Color( 0.04f, 0.027f, 0.024f );
			for ( int i = 0; i < _lines.Count; i++ ) _lines[i].Color = Fade( ink, _lineAlphas[i] * (dark ? 1f : 0.8f) );
		}

		// Round the character, turned with the camera's view
		var flat = Rotation.FromYaw( camera.WorldRotation.Yaw() );
		var middle = _centre + Vector3.Up * settings.Height;
		_key.WorldPosition = middle + flat * new Vector3( settings.Distance * 0.7f, settings.Distance * 0.7f, settings.KeyUp );
		_fill.WorldPosition = middle + flat * new Vector3( settings.Distance * 0.8f, -settings.Distance * 0.6f, -settings.Height * 0.4f );
		_rim.WorldPosition = middle + flat * new Vector3( -settings.Distance, settings.Distance * 0.2f, settings.KeyUp * 1.2f );

		_keyLight.LightColor = settings.KeyColor * settings.KeyBrightness;
		_keyLight.Radius = settings.Radius;
		_keyLight.Shadows = true;
		_fillLight.LightColor = settings.FillColor * settings.FillBrightness;
		_fillLight.Radius = settings.Radius;
		_fillLight.Shadows = false;
		_rimLight.LightColor = settings.RimColor * settings.RimBrightness;
		_rimLight.Radius = settings.Radius;
		_rimLight.Shadows = false;

		if ( RealTime.Now - _scannedAt > EffectScanSeconds ) TagEffects( camera.Scene );
	}

	// Your effects live at the scene's top level: each gets the tag while the studio is up
	void TagEffects( Scene scene )
	{
		_scannedAt = RealTime.Now;
		foreach ( var child in scene.Children )
		{
			if ( !child.Name.StartsWith( EffectPrefix ) || child.Tags.Has( StudioTag ) ) continue;
			child.Tags.Add( StudioTag );
			_taggedEffects.Add( child );
		}
	}

	// A gradient that fades in from each end of a line and is strongest in its middle
	static Gradient Fade( Color colour, float alpha )
	{
		var gradient = new Gradient();
		gradient.AddColor( 0f, colour );
		gradient.AddColor( 1f, colour );
		gradient.AddAlpha( 0f, 0f );
		gradient.AddAlpha( 0.5f, alpha );
		gradient.AddAlpha( 1f, 0f );
		return gradient;
	}

	/// <summary>Takes the studio down and gives the camera and your character back their tags and colours.</summary>
	public void Remove()
	{
		if ( _camera.IsValid() )
		{
			if ( !_hadCameraTag ) _camera.RenderTags.Remove( StudioTag );
			_camera.BackgroundColor = _hadBackground;
		}
		if ( _player.IsValid() && !_hadPlayerTag ) _player.Tags.Remove( StudioTag );
		foreach ( var effect in _taggedEffects ) if ( effect.IsValid() ) effect.Tags.Remove( StudioTag );
		_taggedEffects.Clear();

		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_camera = null;
		_player = null;
		_lines.Clear();
		_lineAlphas.Clear();
		_key = null;
		_fill = null;
		_rim = null;
	}
}
