/// <summary>
/// The player's own look (<see cref="PicassoPostFxLook"/>) on their own camera: off until they turn it on, local only
/// (nothing is networked; other players never see it), saved in <c>picasso/postfx.json</c>
/// (<see cref="PicassoPostFxPrefs"/>). At most two full-screen passes (<see cref="PicassoPostFxPass"/>): a picture
/// style (<c>shaders/postfx/picasso_postfx_style.shader</c>, only while a style is picked) and the colour grade
/// (<c>shaders/postfx/picasso_postfx_grade.shader</c>, only while a grade value is off rest). They follow the scene's
/// main camera. Changing the look writes the shaders' values once; a frame costs a camera check and nothing else.
/// <para>
/// API for the menu's settings and photo mode: <see cref="Enabled"/>, <see cref="Look"/> (edit, then
/// <see cref="Changed"/>), <see cref="UsePreset"/>, <see cref="Preset"/>, <see cref="Preview"/> /
/// <see cref="EndPreview"/> (show a look for now without saving it), <see cref="Held"/> (show none for now),
/// <see cref="HighQualityEffects"/> (read by the Effects runtime), <see cref="Revision"/>. Slider and preset lists:
/// <see cref="PicassoPostFxLook.Sliders"/>, <see cref="PicassoPostFxLook.StyleSliders"/>,
/// <see cref="PicassoPostFxPresets"/>, <see cref="PicassoPostFxStyles"/>.
/// </para>
/// </summary>
public sealed class PicassoPostFxSystem : GameObjectSystem
{
	public const string FilePath = "picasso/postfx.json";
	public const string StyleShader = "shaders/postfx/picasso_postfx_style.shader";
	public const string GradeShader = "shaders/postfx/picasso_postfx_grade.shader";
	/// <summary>The style shader's combo (the <see cref="PicassoPostFxStyles"/> id).</summary>
	public const string StyleCombo = "D_PICASSO_POSTFX_STYLE";

	PicassoPostFxPrefs _prefs;
	PicassoPostFxLook _preview;
	PicassoPostFxPass _style;
	PicassoPostFxPass _grade;
	CameraComponent _camera;
	System.Guid _cameraId;
	int _styleOrder = -1;
	int _gradeOrder = -1;
	bool _dirty = true;
	bool _held;
	float _saveAt = -1f;

	public PicassoPostFxSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across. The prefs (Prefs) and the
		// passes (Step) are made when first needed: every scene makes this system, card previews and thumbnails too
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.FinishUpdate, 20, Step, "PicassoPostFx" );
	}

	/// <summary>Pass orders and the save delay; read live.</summary>
	public PicassoPostFxSettings Settings { get; private set; } = new PicassoPostFxSettings();

	/// <summary>Counts every change to what shows (look, on/off, preview, hold), for panels to notice and refresh.</summary>
	public int Revision { get; private set; }

	/// <summary>Whether the player's look shows on their camera; saved.</summary>
	public bool Enabled
	{
		get => Prefs.Enabled;
		set
		{
			if ( Prefs.Enabled == value ) return;
			Prefs.Enabled = value;
			Touch( true );
		}
	}

	/// <summary>
	/// The saved look, live: change its values (<see cref="PicassoPostFxLook.Set"/> or its properties), then call
	/// <see cref="Changed"/>.
	/// </summary>
	public PicassoPostFxLook Look => Prefs.Look;

	/// <summary>The preset the saved look matches, or "" for a custom one.</summary>
	public string Preset => Prefs.Preset;

	/// <summary>
	/// Whether effects draw with their high-quality shaders where a layer's shader has one (the Effects runtime reads
	/// this each time it picks a layer's material); saved. Off by default.
	/// </summary>
	public bool HighQualityEffects
	{
		get => Prefs.HighQualityEffects;
		set
		{
			if ( Prefs.HighQualityEffects == value ) return;
			Prefs.HighQualityEffects = value;
			Touch( true );
		}
	}

	/// <summary>While true, no look shows (the saved one and any preview stay as they are); not saved.</summary>
	public bool Held
	{
		get => _held;
		set
		{
			if ( _held == value ) return;
			_held = value;
			Touch( false );
		}
	}

	/// <summary>The look on screen now: the preview, else the saved look while on; null for none.</summary>
	public PicassoPostFxLook Showing
	{
		get
		{
			if ( _held ) return null;
			if ( _preview is not null ) return _preview;
			return Prefs.Enabled ? Prefs.Look : null;
		}
	}

	/// <summary>Whether a preview is showing in place of the saved look.</summary>
	public bool Previewing => _preview is not null;

	/// <summary>Call after changing <see cref="Look"/>: shows it now, names its preset (or none) and saves it shortly.</summary>
	public void Changed()
	{
		Prefs.Look.Clamp();
		Prefs.Preset = PicassoPostFxPresets.NameOf( Prefs.Look );
		Touch( true );
	}

	/// <summary>
	/// Makes the saved look the preset <paramref name="name"/> (any case; see <see cref="PicassoPostFxPresets.Names"/>)
	/// and turns the look on, except for "Natural", which turns it off. False for an unknown name.
	/// </summary>
	public bool UsePreset( string name )
	{
		var found = PicassoPostFxPresets.Find( name );
		var look = found == "" ? null : PicassoPostFxPresets.Make( found );
		if ( look is null ) return false;
		Prefs.Look.CopyFrom( look );
		Prefs.Preset = found;
		Prefs.Enabled = found != PicassoPostFxPresets.Natural;
		Touch( true );
		return true;
	}

	/// <summary>Puts every value of the saved look back to rest ("Natural"); the look stays on or off.</summary>
	public void Reset()
	{
		Prefs.Look.CopyFrom( new PicassoPostFxLook() );
		Prefs.Preset = PicassoPostFxPresets.Natural;
		Touch( true );
	}

	/// <summary>
	/// Shows <paramref name="look"/> instead of the saved look (on or off) until <see cref="EndPreview"/>: photo mode,
	/// or hovering a preset. The look is read live: change it and call <see cref="Preview"/> again to show the change.
	/// Never saved.
	/// </summary>
	public void Preview( PicassoPostFxLook look )
	{
		_preview = look;
		Touch( false );
	}

	/// <summary>Back to the saved look (or none while it is off).</summary>
	public void EndPreview()
	{
		if ( _preview is null ) return;
		_preview = null;
		Touch( false );
	}

	PicassoPostFxPrefs Prefs
	{
		get
		{
			if ( _prefs is null ) _prefs = Load();
			return _prefs;
		}
	}

	void Touch( bool save )
	{
		_dirty = true;
		Revision++;
		if ( save ) _saveAt = RealTime.Now + Settings.SaveDelaySeconds;
	}

	void Step()
	{
		if ( _saveAt >= 0f && RealTime.Now >= _saveAt )
		{
			_saveAt = -1f;
			Save();
		}

		if ( !PicassoGameScene.Is( Scene ) )
		{
			Detach();
			return;
		}

		var camera = Scene.Camera;
		if ( camera is null || !camera.IsValid() )
		{
			Detach();
			return;
		}

		var s = Settings;
		if ( _camera is null || !_camera.IsValid() || camera.Id != _cameraId || s.StyleOrder != _styleOrder || s.GradeOrder != _gradeOrder )
		{
			if ( _style is null )
			{
				_style = new PicassoPostFxPass( StyleShader, "Picasso look: style" );
				_grade = new PicassoPostFxPass( GradeShader, "Picasso look: grade" );
			}
			_style.Attach( camera, s.StyleOrder );
			_grade.Attach( camera, s.GradeOrder );
			_camera = camera;
			_cameraId = camera.Id;
			_styleOrder = s.StyleOrder;
			_gradeOrder = s.GradeOrder;
		}

		if ( !_dirty ) return;
		_dirty = false;
		Apply( Showing );
	}

	void Detach()
	{
		if ( _camera is null ) return;
		_style.Detach();
		_grade.Detach();
		_camera = null;
	}

	void Apply( PicassoPostFxLook look )
	{
		if ( look is null || look.IsNeutral )
		{
			_style.Show( false );
			_grade.Show( false );
			return;
		}

		var g = _grade.Attributes;
		g.Set( "PostExposure", look.Exposure );
		g.Set( "PostContrast", look.Contrast );
		g.Set( "PostSaturation", look.Saturation );
		g.Set( "PostVibrance", look.Vibrance );
		g.Set( "PostWarmth", look.Warmth );
		g.Set( "PostTint", look.Tint );
		g.Set( "PostSplitTone", look.SplitTone );
		g.Set( "PostFade", look.Fade );
		g.Set( "PostVignette", look.Vignette );
		g.Set( "PostGrain", look.Grain );
		g.Set( "PostSharpen", look.Sharpen );
		g.Set( "PostFringe", look.Fringe );
		_grade.Show( !look.GradeIsNeutral );

		var st = _style.Attributes;
		st.SetCombo( StyleCombo, look.HasStyle ? look.Style : 0 );
		st.Set( "PostStyleAmount", look.StyleAmount );
		st.Set( "PostStyleSize", look.StyleSize );
		_style.Show( look.HasStyle );
	}

	static PicassoPostFxPrefs Load()
	{
		var prefs = new PicassoPostFxPrefs();
		try
		{
			if ( FileSystem.Data.FileExists( FilePath ) )
			{
				var loaded = Json.Deserialize<PicassoPostFxPrefs>( FileSystem.Data.ReadAllText( FilePath ) );
				if ( loaded is not null ) prefs = loaded;
			}
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + FilePath + ": " + e.Message );
		}
		prefs.Repair();
		return prefs;
	}

	void Save()
	{
		try
		{
			FileSystem.Data.CreateDirectory( "picasso" );
			FileSystem.Data.WriteAllText( FilePath, Json.Serialize( Prefs ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't save " + FilePath + ": " + e.Message );
		}
	}
}
