/// <summary>
/// The studio's stage (<see cref="PicassoMenuStageSettings"/>): a wide floor under your character and a large shell
/// round it, drawn by Picasso's studio shaders (Assets/shaders/picasso). The floor is lit (your shadow, the key's pool,
/// a faint reflection near you) with a fine grid fading out from you and a soft glow at your feet; haze thickens with
/// distance until it is the backdrop behind it, so the floor has no edge. The shell is that backdrop: a soft radial
/// glow behind you, dark at the edges, with a faint horizon. Both are tinted by the mood's light. Per frame it only
/// sets shader values; nothing is allocated.
/// </summary>
public sealed class PicassoMenuStage
{
	const string FloorShader = "shaders/picasso/picasso_studio_floor.shader";
	const string ShellShader = "shaders/picasso/picasso_studio_backdrop.shader";
	// The dev box is 50 units a side, the dev sphere 64 across
	const float BoxSize = 50f;
	const float SphereRadius = 32f;

	ModelRenderer _floor;
	ModelRenderer _shell;

	/// <summary>
	/// Makes the floor and the shell under <paramref name="root"/> (at your feet). Without their shaders here (a game
	/// lacking the addon's files) there is no stage: the scene shows behind the character instead of the error material.
	/// </summary>
	public void Create( GameObject root )
	{
		if ( !PicassoShipped.Has( FloorShader ) || !PicassoShipped.Has( ShellShader ) ) return;
		_floor = new GameObject( root, true, "Picasso Studio Floor" ).Components.Create<ModelRenderer>();
		_floor.Model = Model.Load( "models/dev/box.vmdl" );
		_floor.MaterialOverride = Material.Create( "picasso_studio_floor", FloorShader );
		_floor.RenderType = ModelRenderer.ShadowRenderType.Off;

		_shell = new GameObject( root, true, "Picasso Studio Backdrop" ).Components.Create<ModelRenderer>();
		_shell.Model = Model.Load( "models/dev/sphere.vmdl" );
		_shell.MaterialOverride = Material.Create( "picasso_studio_backdrop", ShellShader );
		_shell.RenderType = ModelRenderer.ShadowRenderType.Off;
	}

	/// <summary>
	/// Sizes the stage for a character <paramref name="scale"/> times 72" tall standing at <paramref name="feet"/>, and
	/// gives the shaders this frame's values: <paramref name="focus"/> is where the backdrop's glow centres (the lights'
	/// aim), <paramref name="grid"/> whether the grid shows, <paramref name="level"/> the shaders' level of detail
	/// (<see cref="PicassoShaderLodSystem"/>; one for both, so the floor's haze still meets the backdrop).
	/// </summary>
	public void Follow( Vector3 feet, Vector3 focus, float scale, PicassoMenuStageSettings settings, PicassoMoodSystem mood, bool dark, bool grid, int level )
	{
		if ( _floor is null || _shell is null || !_floor.IsValid() || !_shell.IsValid() ) return;

		var size = settings.FloorSize * scale;
		// The box's top face at your feet
		_floor.GameObject.WorldPosition = feet - Vector3.Up * (BoxSize * 0.01f);
		_floor.GameObject.WorldScale = new Vector3( size / BoxSize, size / BoxSize, 0.02f );
		_shell.GameObject.WorldPosition = feet;
		var shell = settings.ShellRadius * scale / SphereRadius;
		_shell.GameObject.WorldScale = new Vector3( shell, shell, shell );

		var key = mood.Light;
		var rim = mood.Rim;
		Color centre;
		Color edge;
		Color horizon;
		Color pool;
		if ( dark )
		{
			centre = key * settings.BackdropDark;
			edge = settings.BackdropEdgeDark;
			horizon = rim * settings.HorizonDark;
			pool = key * settings.PoolDark;
		}
		else
		{
			var tint = Color.Lerp( new Color( 1f, 1f, 1f ), key, settings.LightTint );
			centre = settings.BackdropLight * tint;
			edge = settings.BackdropEdgeLight;
			horizon = Color.Lerp( new Color( 1f, 1f, 1f ), rim, settings.LightTint ) * settings.HorizonLight;
			pool = tint * settings.PoolLight;
		}

		Backdrop( _shell.SceneObject, focus, centre, edge, horizon, settings, level );
		var floor = _floor.SceneObject;
		Backdrop( floor, focus, centre, edge, horizon, settings, level );
		if ( floor is null ) return;

		var a = floor.Attributes;
		a.Set( "StudioCentre", feet );
		a.Set( "FloorColour", Vector( dark ? settings.FloorDark : settings.FloorLight ) );
		a.Set( "FloorRoughness", settings.FloorRoughness );
		a.Set( "FloorReflectReach", settings.ReflectReach * scale );
		var glow = grid && dark ? settings.GridGlowDark : 0f;
		a.Set( "GridColour", new Vector3( glow, glow, glow ) );
		a.Set( "GridInk", grid && !dark ? settings.GridInkLight : 0f );
		a.Set( "GridStep", settings.GridStep );
		a.Set( "GridMajorEvery", settings.GridMajorEvery );
		a.Set( "GridReach", settings.GridReach * scale );
		a.Set( "PoolColour", Vector( pool ) );
		a.Set( "PoolRadius", settings.PoolRadius * scale );
		a.Set( "HazeStart", settings.HazeStart * scale );
		a.Set( "HazeDistance", settings.HazeDistance * scale );
	}

	// The backdrop's values, shared by the shell and the floor (the floor's haze fades into exactly the shell's colour)
	static void Backdrop( SceneObject target, Vector3 focus, Color centre, Color edge, Color horizon, PicassoMenuStageSettings settings, int level )
	{
		if ( target is null ) return;
		var a = target.Attributes;
		a.SetCombo( PicassoShaderLodSystem.Combo, level );
		a.Set( "StudioFocus", focus );
		a.Set( "StudioBackdropCentre", Vector( centre ) );
		a.Set( "StudioBackdropEdge", Vector( edge ) );
		a.Set( "StudioBackdropRadius", settings.BackdropRadius );
		a.Set( "StudioHorizonColour", Vector( horizon ) );
		a.Set( "StudioHorizonHeight", settings.HorizonHeight );
		a.Set( "StudioHorizonSharpness", settings.HorizonSharpness );
		a.Set( "StudioHorizonFocus", settings.HorizonFocus );
	}

	static Vector3 Vector( Color colour ) => new Vector3( colour.r, colour.g, colour.b );
}
