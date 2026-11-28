/// <summary>
/// The studio's grade and texture (<see cref="PicassoMenuGradeSettings"/>) on the menu camera, only while the stage is
/// shown: post-process components on a child of the camera (they win over the camera's own of the same kind, and go
/// with the child): a fixed exposure (dark theme), a colour-grading curve per channel (cooler shadows, warmer
/// highlights), very light film grain and a gentle vignette. <see cref="Remove"/> takes the child away, leaving the
/// camera as it was. Values are written only when they change.
/// </summary>
public sealed class PicassoMenuGrade
{
	GameObject _root;
	Tonemapping _exposure;
	ColorGrading _grading;
	FilmGrain _grain;
	Vignette _vignette;
	// What the curves were built for, so they're built again only on a change
	float _builtCool = -1f;
	float _builtWarm = -1f;

	public bool IsOn => _root.IsValid();

	/// <summary>Adds the grade to <paramref name="camera"/>.</summary>
	public void Create( CameraComponent camera )
	{
		if ( IsOn || !camera.IsValid() ) return;
		_root = new GameObject( camera.GameObject, true, "Picasso Studio Grade" );
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;

		_exposure = _root.Components.Create<Tonemapping>();
		_exposure.AutoExposureEnabled = true;
		_grading = _root.Components.Create<ColorGrading>();
		_grading.GradingMethod = ColorGrading.GradingType.None;
		_grading.ColorSpace = ColorGrading.ColorSpaceEnum.RGB;
		_grading.BlendFactor = 1f;
		_grain = _root.Components.Create<FilmGrain>();
		_vignette = _root.Components.Create<Vignette>();
		_vignette.Roundness = 1f;
		_vignette.Center = new Vector2( 0.5f, 0.5f );
		_builtCool = -1f;
	}

	/// <summary>Sets the grade for the theme. Call every frame.</summary>
	public void Follow( PicassoMenuGradeSettings settings, bool dark )
	{
		if ( !IsOn ) return;

		// The light theme's white stage takes no tonemapping (see PicassoMenuStudio): no fixed exposure there either
		if ( _exposure.Enabled != dark ) _exposure.Enabled = dark;
		if ( dark && _exposure.MinimumExposure != settings.Exposure )
		{
			_exposure.MinimumExposure = settings.Exposure;
			_exposure.MaximumExposure = settings.Exposure;
		}

		if ( settings.CoolShadows != _builtCool || settings.WarmHighlights != _builtWarm ) BuildCurves( settings.CoolShadows, settings.WarmHighlights );

		_grain.Intensity = dark ? settings.GrainDark : settings.GrainLight;
		_grain.Response = settings.GrainResponse;
		_vignette.Intensity = dark ? settings.VignetteDark : settings.VignetteLight;
		_vignette.Smoothness = settings.VignetteSmoothness;
		_vignette.Color = dark ? settings.VignetteColourDark : settings.VignetteColourLight;
	}

	// Red lifts near white, blue lifts at black and drops near white; green stays: cool shadows, warm highlights. Each
	// point carries the curve's slope so it stays smooth (the shader interpolates with these tangents)
	void BuildCurves( float cool, float warm )
	{
		_builtCool = cool;
		_builtWarm = warm;
		_grading.RedCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, 0f, -1f, 1f ), new Curve.Frame( 0.5f, 0.5f, -1f, 1f ), new Curve.Frame( 0.85f, 0.85f + warm, -1f, 1f ), new Curve.Frame( 1f, 1f, -1f, 1f ) } );
		_grading.GreenCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, 0f, -1f, 1f ), new Curve.Frame( 1f, 1f, -1f, 1f ) } );
		_grading.BlueCurve = new Curve( new Curve.Frame[] { new Curve.Frame( 0f, cool, -1f, 1f ), new Curve.Frame( 0.35f, 0.35f + cool * 0.4f, -1f, 1f ), new Curve.Frame( 0.8f, 0.8f - warm * 0.6f, -1f, 1f ), new Curve.Frame( 1f, 1f - warm, -1f, 1f ) } );
	}

	/// <summary>Takes the grade away.</summary>
	public void Remove()
	{
		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_exposure = null;
		_grading = null;
		_grain = null;
		_vignette = null;
	}
}
