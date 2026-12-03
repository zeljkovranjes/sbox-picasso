/// <summary>
/// One full-screen pass of the look (<see cref="PicassoPostFxSystem"/>): a command list on the camera that copies the
/// frame so far as "ColorBuffer" and draws <see cref="ShaderPath"/> over the screen with <see cref="Attributes"/>, as the
/// engine's own post-processing does. The commands are recorded once (<see cref="Show"/>) and replayed every frame by
/// the camera; values change by writing <see cref="Attributes"/>, so a frame costs nothing here. A hidden pass is an
/// empty list.
/// </summary>
public sealed class PicassoPostFxPass
{
	CommandList _commands;
	Material _material;
	CameraComponent _camera;
	bool _shown;
	bool _failed;

	public PicassoPostFxPass( string shader, string name )
	{
		ShaderPath = shader;
		_commands = new CommandList( name );
		Attributes = new RenderAttributes();
	}

	/// <summary>The shader's path ("shaders/postfx/picasso_postfx_grade.shader").</summary>
	public string ShaderPath { get; private set; }

	/// <summary>The shader's values and combos; written by the system when the look changes, read by the GPU each frame.</summary>
	public RenderAttributes Attributes { get; private set; }

	/// <summary>Whether the pass draws.</summary>
	public bool Shown => _shown;

	/// <summary>Puts the pass on <paramref name="camera"/> at <paramref name="order"/> in AfterPostProcess (off any camera it was on).</summary>
	public void Attach( CameraComponent camera, int order )
	{
		Detach();
		if ( camera is null || !camera.IsValid() ) return;
		camera.AddCommandList( _commands, Sandbox.Rendering.Stage.AfterPostProcess, order );
		_camera = camera;
	}

	/// <summary>Takes the pass off its camera.</summary>
	public void Detach()
	{
		if ( _camera is not null && _camera.IsValid() ) _camera.RemoveCommandList( _commands );
		_camera = null;
	}

	/// <summary>
	/// Draws the pass or not: records the copy and the draw, or empties the list. Only a change records. A shader that
	/// fails to load is reported once and never drawn.
	/// </summary>
	public void Show( bool shown )
	{
		if ( shown && !Load() ) shown = false;
		if ( shown == _shown ) return;
		_shown = shown;
		_commands.Reset();
		if ( !shown ) return;
		_commands.Attributes.GrabFrameTexture( "ColorBuffer", false );
		_commands.Blit( _material, Attributes );
	}

	bool Load()
	{
		if ( _failed ) return false;
		if ( _material is not null && _material.IsValid() ) return true;
		_material = Material.FromShader( ShaderPath );
		if ( _material is not null && _material.IsValid() ) return true;
		_failed = true;
		Log.Warning( "Picasso look: couldn't load " + ShaderPath + "; that pass is off." );
		return false;
	}
}
