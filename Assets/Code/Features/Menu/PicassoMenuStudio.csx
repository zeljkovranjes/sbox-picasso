/// <summary>
/// The editing studio while the menu is open: your character alone on an atmospheric stage, sized to your character
/// and lit and coloured by the picked section's mood (<see cref="PicassoMoodSystem"/>). Its parts:
/// - <see cref="PicassoMenuStage"/>: the floor (grid fading out from you, a pool of light at your feet, a faint
///   reflection, haze into the backdrop) and the backdrop shell (a soft glow behind you, a faint horizon);
/// - <see cref="PicassoMenuLights"/>: warm key, cool rim, soft fill from below, placed round the camera's view, breathing;
/// - <see cref="PicassoMenuGrade"/>: cool shadows, warm highlights, light grain, gentle vignette, fixed exposure;
/// - <see cref="PicassoMenuMotes"/>: a few slow dust motes catching the key's beam.
/// The world is hidden from the menu camera only: it renders just the "picasso-studio" tag, given to the studio, your
/// character (its children inherit it) and your effects' roots ("Picasso effect: …", found every half second).
/// Everything here is local (NetworkMode.Never, not saved); <see cref="Remove"/> puts the camera's tags and colours
/// and your character's tags back exactly, and takes the grade off the camera.
/// In the light theme the camera's own tonemapping (its auto exposure turns a white stage grey) and vignette are off,
/// so the stage is true white; the dark theme and <see cref="Remove"/> turn back on exactly those it turned off.
/// </summary>
public sealed class PicassoMenuStudio
{
	const string StudioTag = "picasso-studio";
	const string EffectPrefix = "Picasso effect";
	const float ScanSeconds = 0.5f;
	// A character this tall (inches) is scale 1; the studio's lengths are for it
	const float StandardHeight = 72f;
	GameObject _root;
	GameObject _player;
	SkinnedModelRenderer _body;
	CameraComponent _camera;
	bool _hadPlayerTag;
	bool _hadCameraTag;
	Color _hadBackground;

	PicassoMenuStage _stage = new PicassoMenuStage();
	PicassoMenuLights _lights = new PicassoMenuLights();
	PicassoMenuGrade _grade = new PicassoMenuGrade();
	PicassoMenuMotes _motes = new PicassoMenuMotes();
	List<Component> _flattened = new List<Component>();
	Vector3 _centre;
	float _scale = 1f;
	int _themeShown = -1;
	float _scannedAt = -10f;
	List<GameObject> _taggedEffects = new List<GameObject>();

	public bool IsOn => _root.IsValid();

	/// <summary>Your character's height over a 72" one's: the studio's lengths scale by it.</summary>
	public float Scale => _scale;

	/// <summary>Builds the studio round <paramref name="player"/> and hides the world from <paramref name="camera"/>.</summary>
	public void Create( Scene scene, CameraComponent camera, PlayerController player, PicassoMenuAtmosphereSettings atmosphere )
	{
		if ( IsOn || !camera.IsValid() || !player.IsValid() ) return;

		_camera = camera;
		_player = player.GameObject;
		_body = player.Renderer;
		_root = scene.CreateObject( true );
		_root.Name = "Picasso Studio";
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		_root.Tags.Add( StudioTag );
		_centre = _player.WorldPosition;
		_root.WorldPosition = _centre;
		Measure();

		_stage.Create( _root );
		_lights.Create( _root );
		_motes.Create( _root, atmosphere.Motes );
		_grade.Create( camera );

		// Only the studio and you, for this camera
		_hadPlayerTag = _player.Tags.Has( StudioTag );
		_player.Tags.Add( StudioTag );
		_hadCameraTag = camera.RenderTags.Has( StudioTag );
		camera.RenderTags.Add( StudioTag );
		_hadBackground = camera.BackgroundColor;
		_themeShown = -1;
	}

	/// <summary>Keeps the studio round you, lit from the camera's view, in the theme's and the mood's colours. Call every frame.</summary>
	public void Follow( CameraComponent camera, PicassoMenuLightSettings lights, PicassoMenuAtmosphereSettings atmosphere, PicassoMoodSystem mood, bool dark, bool grid )
	{
		if ( !IsOn || !camera.IsValid() || mood is null ) return;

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
			// Under the backdrop shell, seen only at its seams: the stage's own edge colour
			camera.BackgroundColor = dark ? atmosphere.Stage.BackdropEdgeDark : atmosphere.Stage.BackdropEdgeLight;
			if ( dark ) Unflatten();
			else Flatten( camera );
		}

		if ( RealTime.Now - _scannedAt > ScanSeconds )
		{
			_scannedAt = RealTime.Now;
			TagEffects( camera.Scene );
			Measure();
		}

		// The stage's level of detail: the shared one for Picasso's shaders, at your feet
		var lod = camera.Scene.GetSystem<PicassoShaderLodSystem>();
		var level = lod is null ? 0 : lod.LevelFor( _centre );
		// The lowest level draws no grid at all: while you want the grid, the stage stays at most at the reduced level
		// (its major lines; a few instructions a pixel), so the Floor grid switch always shows
		if ( grid && level > 1 ) level = 1;

		_lights.Follow( camera, _centre, _scale, lights, mood );
		_stage.Follow( _centre, _lights.Aim, _scale, atmosphere.Stage, mood, dark, grid, level );
		_motes.Follow( _centre, _scale, _lights.KeyPosition, _lights.Aim, atmosphere.Motes, mood, dark );
		_grade.Follow( atmosphere.Grade, dark );
	}

	// Your character's height (a switch to another model changes it): its model's height at its scale
	void Measure()
	{
		if ( !_body.IsValid() || _body.Model is null ) return;
		var height = _body.Model.Bounds.Size.z * _body.WorldScale.z;
		if ( height > 1f ) _scale = Math.Clamp( height / StandardHeight, 0.25f, 4f );
	}

	// Your effects live at the scene's top level: each gets the tag while the studio is up. A trail already drawing
	// keeps the tags its scene object was made with, so each is switched off and on to take the new one
	void TagEffects( Scene scene )
	{
		foreach ( var child in scene.Children )
		{
			if ( !child.Name.StartsWith( EffectPrefix ) || child.Tags.Has( StudioTag ) ) continue;
			child.Tags.Add( StudioTag );
			_taggedEffects.Add( child );
			foreach ( var trail in child.GetComponentsInChildren<TrailRenderer>( false, true ) )
			{
				trail.Enabled = false;
				trail.Enabled = true;
			}
		}
	}

	// The light theme's stage without the tonemapping and vignette that grey it (the camera's own, not the grade's)
	void Flatten( CameraComponent camera )
	{
		foreach ( var component in camera.GameObject.Components.GetAll() )
		{
			if ( !component.Enabled ) continue;
			var name = component.ToString();
			if ( !(component is Tonemapping) && !(component is Vignette) && !name.EndsWith( "Tonemapping" ) ) continue;
			component.Enabled = false;
			_flattened.Add( component );
		}
	}

	void Unflatten()
	{
		foreach ( var component in _flattened ) if ( component.IsValid() ) component.Enabled = true;
		_flattened.Clear();
	}

	/// <summary>Takes the studio down and gives the camera and your character back their tags and colours.</summary>
	public void Remove()
	{
		_grade.Remove();
		if ( _camera.IsValid() )
		{
			if ( !_hadCameraTag ) _camera.RenderTags.Remove( StudioTag );
			Unflatten();
			_camera.BackgroundColor = _hadBackground;
		}
		if ( _player.IsValid() && !_hadPlayerTag ) _player.Tags.Remove( StudioTag );
		foreach ( var effect in _taggedEffects ) if ( effect.IsValid() ) effect.Tags.Remove( StudioTag );
		_taggedEffects.Clear();

		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_camera = null;
		_player = null;
		_body = null;
		_stage = new PicassoMenuStage();
		_lights = new PicassoMenuLights();
		_motes = new PicassoMenuMotes();
	}
}
