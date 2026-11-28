/// <summary>
/// Your view model on the menu's studio stage in place of your character (the View model section, a view model
/// try-on). Not a copy: the game's own view model object (its arms and weapon, the weapon's skin, paint and stickers,
/// Picasso's arms look and every view model setting) is moved from the camera to your eyes on the stage each frame
/// (<see cref="PicassoViewModelSystem.Place"/>), lit by the studio. Meanwhile:
/// - your character, everything on it and your effects are hidden from the menu's camera: <see cref="HiddenTag"/> on
///   everything under your player that doesn't hold the view model and on Picasso's effect roots, and the camera
///   leaves the tag out (looked over every half second, and at once when the view model changes);
/// - Sandbox leaves "firstperson" things out of the camera in third person, each frame in the camera stage:
///   <see cref="Draw"/> lets them back in after that, before rendering. The menu camera draws "viewmodel" itself.
/// In first person in the studio (<see cref="LooksThrough"/>) the view model is placed round the camera as in play.
/// <see cref="End"/> takes off every tag it added. Allocation-free a frame.
/// </summary>
public sealed class PicassoViewModelStage
{
	/// <summary>On what the menu's camera doesn't draw while your view model stands in your place.</summary>
	public const string HiddenTag = "picasso-stage-hidden";
	const string FirstPersonTag = "firstperson";
	const string EffectPrefix = "Picasso effect";
	const float ScanSeconds = 0.5f;
	// Frames the view model stands on the stage before its size is measured (its bounds follow a frame late)
	const int SettleFrames = 3;

	PlayerController _player;
	GameObject _view;
	CameraComponent _camera;
	bool _hadExclude;
	List<GameObject> _hidden = new List<GameObject>();
	float _scannedAt = -10f;
	int _frames;

	/// <summary>Whether your view model stands on the stage.</summary>
	public bool IsOn { get; private set; }

	/// <summary>Whether it has stood long enough to be measured (<see cref="Pivot"/>, <see cref="Radius"/>).</summary>
	public bool Ready => IsOn && _frames >= SettleFrames;

	/// <summary>Your eyes on the stage: where they are (fixed while it shows: your character is held still) and where they look.</summary>
	public Vector3 EyeAt { get; private set; }
	public Rotation EyeTurn { get; private set; } = Rotation.Identity;

	/// <summary>The view model's middle on the stage and its radius in inches (the settings' guess until measured).</summary>
	public Vector3 Pivot { get; private set; }
	public float Radius { get; private set; }

	/// <summary>
	/// Puts the view model <paramref name="view"/> of <paramref name="player"/> on the stage for <paramref name="camera"/>,
	/// or keeps it there; <paramref name="weapon"/> and <paramref name="arms"/> (either may be null) are measured. Once a
	/// frame (FinishUpdate) while it shows.
	/// </summary>
	public void Follow( PlayerController player, GameObject view, CameraComponent camera, SkinnedModelRenderer weapon, SkinnedModelRenderer arms, PicassoViewModelStageSettings settings )
	{
		if ( IsOn && (player != _player || camera != _camera) ) End();
		if ( !IsOn ) Begin( player, view, camera );
		if ( view != _view )
		{
			// Another weapon: what was hidden may hold the new view model
			Unhide();
			_view = view;
			_frames = 0;
			_scannedAt = -10f;
		}
		if ( RealTime.Now - _scannedAt >= ScanSeconds ) Scan();
		if ( _frames < SettleFrames ) _frames++;
		Measure( weapon, arms, settings );
	}

	void Begin( PlayerController player, GameObject view, CameraComponent camera )
	{
		_player = player;
		_view = view;
		_camera = camera;
		_frames = 0;
		_scannedAt = -10f;
		var tags = camera.RenderExcludeTags;
		_hadExclude = tags.Has( HiddenTag );
		if ( !_hadExclude ) tags.Add( HiddenTag );
		EyeAt = player.EyePosition;
		EyeTurn = Rotation.FromYaw( player.EyeAngles.yaw );
		IsOn = true;
	}

	/// <summary>
	/// Whether <paramref name="camera"/> looks through your eyes (<paramref name="looking"/>, and within
	/// <paramref name="reach"/> inches of them); while it does, your eyes on the stage look where it looks.
	/// </summary>
	public bool LooksThrough( CameraComponent camera, bool looking, float reach )
	{
		if ( !IsOn || !looking || (camera.WorldPosition - EyeAt).Length > reach ) return false;
		EyeTurn = camera.WorldRotation;
		return true;
	}

	/// <summary>Lets the camera draw first-person things this frame (after the camera stage, before rendering).</summary>
	public void Draw( CameraComponent camera )
	{
		if ( !IsOn ) return;
		var tags = camera.RenderExcludeTags;
		if ( tags.Has( FirstPersonTag ) ) tags.Remove( FirstPersonTag );
		if ( !tags.Has( HiddenTag ) ) tags.Add( HiddenTag );
	}

	/// <summary>Your character back on the stage: every tag added comes off.</summary>
	public void End()
	{
		if ( !IsOn ) return;
		IsOn = false;
		Unhide();
		if ( _camera.IsValid() && !_hadExclude ) _camera.RenderExcludeTags.Remove( HiddenTag );
		_player = null;
		_view = null;
		_camera = null;
		_frames = 0;
	}

	// Everything under your player but the way down to the view model, and your effects
	void Scan()
	{
		_scannedAt = RealTime.Now;
		if ( _player.IsValid() ) Hide( _player.GameObject );
		var scene = _player.IsValid() ? _player.Scene : null;
		if ( scene is null ) return;
		foreach ( var child in scene.Children )
			if ( child.Name.StartsWith( EffectPrefix ) ) HideOne( child );
	}

	void Hide( GameObject node )
	{
		if ( node is null || !node.IsValid() || node == _view ) return;
		if ( _view is not null && _view.IsValid() && _view.IsAncestor( node ) )
		{
			foreach ( var child in node.Children ) Hide( child );
			return;
		}
		HideOne( node );
	}

	void HideOne( GameObject node )
	{
		if ( node.Tags.Has( HiddenTag, false ) ) return;
		node.Tags.Add( HiddenTag );
		_hidden.Add( node );
	}

	void Unhide()
	{
		foreach ( var node in _hidden ) if ( node.IsValid() ) node.Tags.Remove( HiddenTag );
		_hidden.Clear();
	}

	// The middle and size of the weapon and arms together, once they have stood on the stage
	void Measure( SkinnedModelRenderer weapon, SkinnedModelRenderer arms, PicassoViewModelStageSettings settings )
	{
		var guess = EyeAt + EyeTurn * new Vector3( settings.PivotForward, settings.PivotLeft, settings.PivotUp );
		var has = false;
		var bounds = new BBox( guess, guess );
		if ( Ready && weapon is not null && weapon.IsValid() && weapon.Model is not null )
		{
			bounds = weapon.Bounds;
			has = true;
		}
		if ( Ready && arms is not null && arms.IsValid() && arms.Model is not null )
		{
			var more = arms.Bounds;
			if ( has )
			{
				var mins = new Vector3( MathF.Min( bounds.Mins.x, more.Mins.x ), MathF.Min( bounds.Mins.y, more.Mins.y ), MathF.Min( bounds.Mins.z, more.Mins.z ) );
				var maxs = new Vector3( MathF.Max( bounds.Maxs.x, more.Maxs.x ), MathF.Max( bounds.Maxs.y, more.Maxs.y ), MathF.Max( bounds.Maxs.z, more.Maxs.z ) );
				more = new BBox( mins, maxs );
			}
			bounds = more;
			has = true;
		}
		var radius = has ? bounds.Size.Length * 0.5f : 0f;
		var believed = has && radius >= settings.LeastRadius && radius <= settings.MostRadius && (bounds.Center - EyeAt).Length <= settings.MostRadius * 2f;
		Pivot = believed ? bounds.Center : guess;
		Radius = believed ? radius : settings.Radius;
	}
}
