/// <summary>
/// The level of detail every Picasso shader draws at: their D_PICASSO_LOD dynamic combo (0 full, 1 reduced, 2 lowest),
/// as in s&amp;box's "Writing shaders that respond to Quality Settings". Scripts can't read the video quality settings
/// (ConsoleSystem.GetValue is closed to them), so the level follows how the game actually runs: the frame time,
/// smoothed (<see cref="PicassoShaderLodMeter"/>), and, per thing drawn, its distance from the camera
/// (<see cref="LevelFor"/>). Thresholds and bands are in <see cref="Settings"/>. Whatever draws a Picasso material
/// keeps the combo on its renderer through <see cref="Keep"/> each frame (it writes only when the level changes), or
/// sets <see cref="LevelFor"/> on the attributes it already sets. A frame costs a few sums, no allocation.
/// </summary>
public sealed class PicassoShaderLodSystem : GameObjectSystem
{
	/// <summary>The combo every Picasso shader declares: <c>DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );</c></summary>
	public const string Combo = "D_PICASSO_LOD";

	PicassoShaderLodMeter _meter = new PicassoShaderLodMeter();
	Vector3 _camera;
	bool _hasCamera;

	public PicassoShaderLodSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Step, "PicassoShaderLod" );
	}

	/// <summary>The thresholds and distance bands; read live.</summary>
	public PicassoShaderLodSettings Settings { get; private set; } = new PicassoShaderLodSettings();

	/// <summary>The level from the frame time alone (or <see cref="PicassoShaderLodSettings.ForcedLevel"/>): 0 full, 1 reduced, 2 lowest.</summary>
	public int Level => Settings.ForcedLevel >= 0 ? Math.Min( Settings.ForcedLevel, 2 ) : _meter.Level;

	/// <summary>The smoothed frame time, in milliseconds.</summary>
	public float FrameMs => _meter.FrameMs;

	/// <summary>The level for something at <paramref name="position"/>: <see cref="Level"/>, or less detail when it is far from the camera.</summary>
	public int LevelFor( Vector3 position )
	{
		if ( Settings.ForcedLevel >= 0 || !_hasCamera ) return Level;
		var near = PicassoShaderLodMeter.DistanceLevel( position.Distance( _camera ), Settings.ReducedBeyond, Settings.LowestBeyond );
		return Math.Max( _meter.Level, near );
	}

	/// <summary>
	/// Keeps the combo on <paramref name="renderer"/> for where it is now: writes it only when the level differs from
	/// <paramref name="shown"/> (what the caller last kept; -1 for a new renderer). Returns the level now on it, for
	/// the caller to keep. Call each frame it draws a Picasso material.
	/// </summary>
	public int Keep( ModelRenderer renderer, int shown )
	{
		if ( renderer is null || !renderer.IsValid() ) return shown;
		var level = LevelFor( renderer.WorldPosition );
		if ( level != shown ) renderer.Attributes.SetCombo( Combo, level );
		return level;
	}

	void Step()
	{
		var s = Settings;
		_meter.SmoothingSeconds = s.SmoothingSeconds;
		_meter.ReducedAboveMs = s.ReducedAboveMs;
		_meter.FullBelowMs = s.FullBelowMs;
		_meter.LowestAboveMs = s.LowestAboveMs;
		_meter.ReducedBelowMs = s.ReducedBelowMs;
		_meter.Step( Time.Delta );

		var camera = Scene.Camera;
		_hasCamera = camera is not null && camera.IsValid();
		if ( _hasCamera ) _camera = camera.WorldPosition;
	}
}
