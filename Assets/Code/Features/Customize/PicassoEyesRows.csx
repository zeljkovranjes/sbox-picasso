/// <summary>
/// What the Eyes part's panel holds (see <see cref="PicassoEyes"/>), in folding sections: Designs (built-in eye designs
/// and your own presets, see <see cref="PicassoEyeDesignGrid"/>, "Trace from picture" and "Draw"), Colour (the iris: your
/// avatar's, seven natural colours as s&amp;box's own avatar editor offers them, six bright ones, any colour), Size (iris
/// and pupil in percent), White (the sclera's colour), Glow (its colour and strength) and Pattern (the iris's fibres:
/// the eye's own at 0, another at each step). Every change shows at once and saves once it settles; the panel's undo
/// puts the eyes back as they were when it opened. Your look is asked for its eyes each time (an undo or an outfit
/// puts in new ones), and the sliders follow it.
/// </summary>
public sealed class PicassoEyesRows
{
	PicassoLookSystem _looks;
	PicassoSlider _iris;
	PicassoSlider _pupil;
	PicassoSlider _strength;
	PicassoSlider _pattern;

	// s&box's avatar iris colours (Dresser.EyeColorGradient's stops), then bright ones
	List<string> _irisColours = new List<string> { "#382b24", "#514234", "#8b7b56", "#6d8065", "#678582", "#69879b", "#a2acaf", "#e8a317", "#d0302a", "#8a3fd1", "#19a7e6", "#3bd05a", "#f2f2f2" };
	List<string> _irisNames = new List<string> { "Dark brown", "Brown", "Hazel", "Green", "Teal", "Blue", "Grey", "Amber", "Red", "Violet", "Sky", "Lime", "White" };
	List<string> _whiteColours = new List<string> { "#ffffff", "#f2e3c4", "#e9a3a3", "#ffd84a", "#8fd0ff", "#202020" };
	List<string> _whiteNames = new List<string> { "White", "Ivory", "Bloodshot", "Yellow", "Ice", "Black" };
	Sandbox.UI.Label _leftTitle;
	Sandbox.UI.Panel _rightBlock;
	PicassoToggle _apart;
	bool _apartOn;
	List<string> _glowColours = new List<string> { "#ffd400", "#ff3b30", "#19c3e6", "#3be05a", "#c58cff", "#ffffff" };
	List<string> _glowNames = new List<string> { "Gold", "Red", "Cyan", "Green", "Violet", "White" };
	PicassoButton _trace;
	PicassoButton _draw;

	/// <summary>The Designs grid (built-in designs and your presets).</summary>
	public PicassoEyeDesignGrid Designs { get; private set; }

	public PicassoEyesRows( PicassoLookSystem looks, Sandbox.UI.Panel rows )
	{
		_looks = looks;

		var designs = rows.AddChild( new PicassoPropertySection( "Designs", true ) );
		Designs = designs.Content.AddChild( new PicassoEyeDesignGrid( looks ) );
		var hint = designs.Content.AddChild( new Sandbox.UI.Label( "Shapes, rings and motion: edit your eyes as code" ) );
		hint.AddClass( "hint" );
		System.Action trace = () => Trace();
		_trace = designs.Content.AddChild( new PicassoButton( "Trace from picture", "ghost", trace ) );
		_trace.Tooltip = "Copy an eye from a picture: its colours, rings and shapes become a design you can edit as code";
		// Draw an eye by hand (PicassoEyeDrawPad, EyeDraw's): it applies with its own Undo and opens the look as code
		System.Action draw = () => PicassoEyeDrawPad.Open( Game.ActiveScene );
		_draw = designs.Content.AddChild( new PicassoButton( "Draw", "ghost", draw ) );
		_draw.Tooltip = "Draw an eye by hand: strokes, shapes and symmetry become a design you can edit as code";

		var colour = rows.AddChild( new PicassoPropertySection( "Colour", true ) );
		_leftTitle = Title( colour.Content, "Left eye" );
		System.Func<string> getColour = () => Eyes().Colour ?? "";
		System.Action<string> setColour = value => Eyes().Colour = value;
		colour.Content.AddChild( new PicassoEyeSwatches( looks, "Your avatar's", _irisColours, _irisNames, getColour, setColour ) );
		// Each eye its own colour: a switch, then the right eye's row under it
		var apart = colour.Add( new PicassoPropertyRow( "Each eye its own", "eyes" ) );
		apart.SetTip( "Give the right eye another colour" );
		_apart = apart.AddToggle();
		System.Action<bool> setApart = on =>
		{
			_apartOn = on;
			// Off: both eyes take the left's colour again
			if ( !on ) Eyes().RightColour = "";
			_looks.SaveSoon();
			ShowApart();
		};
		_apart.Changed = setApart;
		_rightBlock = colour.Content.AddChild<Sandbox.UI.Panel>( "eye-right" );
		Title( _rightBlock, "Right eye" );
		System.Func<string> getRight = () => Eyes().RightColour ?? "";
		System.Action<string> setRight = value => Eyes().RightColour = value;
		_rightBlock.AddChild( new PicassoEyeSwatches( looks, "As the left", _irisColours, _irisNames, getRight, setRight ) );
		_apartOn = Eyes().RightRgb() is not null;
		_apart.Set( _apartOn, false );
		ShowApart();

		var size = rows.AddChild( new PicassoPropertySection( "Size", true ) );
		_iris = Percent( size, "Iris", PicassoEyes.LeastIris, PicassoEyes.MostIris, "How wide the coloured ring is" );
		System.Action<float> setIris = value =>
		{
			Eyes().IrisSize = value / 100f;
			_looks.SaveSoon();
		};
		_iris.Changed = setIris;
		_pupil = Percent( size, "Pupil", PicassoEyes.LeastPupil, PicassoEyes.MostPupil, "How wide the black middle is" );
		System.Action<float> setPupil = value =>
		{
			Eyes().PupilSize = value / 100f;
			_looks.SaveSoon();
		};
		_pupil.Changed = setPupil;

		var white = rows.AddChild( new PicassoPropertySection( "White", false ) );
		System.Func<string> getWhite = () => Eyes().Sclera ?? "";
		System.Action<string> setWhite = value => Eyes().Sclera = value;
		white.Content.AddChild( new PicassoEyeSwatches( looks, "The eye's own", _whiteColours, _whiteNames, getWhite, setWhite ) );

		var glow = rows.AddChild( new PicassoPropertySection( "Glow", false ) );
		System.Func<string> getGlow = () => Eyes().Glow ?? "";
		System.Action<string> setGlow = value => Eyes().Glow = value;
		glow.Content.AddChild( new PicassoEyeSwatches( looks, "No glow", _glowColours, _glowNames, getGlow, setGlow ) );
		_strength = Percent( glow, "Strength", 0f, 1f, "How brightly the iris glows" );
		_strength.Default = 50f;
		System.Action<float> setStrength = value =>
		{
			Eyes().GlowStrength = value / 100f;
			_looks.SaveSoon();
		};
		_strength.Changed = setStrength;

		var pattern = rows.AddChild( new PicassoPropertySection( "Pattern", false ) );
		var row = pattern.Add( new PicassoPropertyRow( "Pattern", "eyes" ) );
		row.SetTip( "The iris's fibres and flecks: 0 keeps the eye's own, each other step is another" );
		_pattern = row.AddSlider();
		_pattern.Min = 0f;
		_pattern.Max = PicassoEyes.MostPattern;
		_pattern.Default = 0f;
		_pattern.Step = 1f;
		_pattern.Decimals = 0;
		System.Action<float> setPattern = value =>
		{
			Eyes().Pattern = value < 0.5f ? -1f : MathF.Round( value );
			_looks.SaveSoon();
		};
		_pattern.Changed = setPattern;

		Sync();
	}

	PicassoEyes Eyes() => _looks.Look.EyesOrNew();

	// A picture of an eye (PicassoEyeTraceSource, EyeTrace's), traced into Look.Eye lines: your eyes become it with Undo,
	// and the code opens so the traced design can be touched up
	void Trace()
	{
		System.Action<string> done = code =>
		{
			var eyes = PicassoEyeDesigns.FromCode( code );
			if ( eyes is null )
			{
				PicassoToasts.Show( Designs, "The traced eye did not read: " + PicassoEyeDesigns.Mistake( code ), "error", "", null );
				return;
			}
			Designs.Apply( "Traced from a picture", eyes );
			Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
		};
		PicassoEyeTraceSource.Open( _trace, done );
	}

	static Sandbox.UI.Label Title( Sandbox.UI.Panel into, string text )
	{
		var label = into.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( "style-title" );
		return label;
	}

	// The right eye's row and the left's title only while each eye has its own colour
	void ShowApart()
	{
		_rightBlock.SetClass( "hidden", !_apartOn );
		_leftTitle.SetClass( "hidden", !_apartOn );
	}

	PicassoSlider Percent( PicassoPropertySection section, string name, float least, float most, string tip )
	{
		var row = section.Add( new PicassoPropertyRow( name, "eyes" ) );
		row.SetTip( tip );
		var slider = row.AddSlider();
		slider.Min = least * 100f;
		slider.Max = most * 100f;
		slider.Default = 100f;
		slider.Decimals = 0;
		slider.Unit = "%";
		return slider;
	}

	// The sliders as your look's eyes are now (an undo, a reset or the code may change them)
	float _irisShown = float.NaN;
	float _pupilShown = float.NaN;
	float _strengthShown = float.NaN;
	float _patternShown = float.NaN;

	/// <summary>Shows on each slider what your look has, where something else changed it.</summary>
	public void Sync()
	{
		var eyes = Eyes();
		// An undo or the code may give the right eye its own colour, or take it away
		var apart = eyes.RightRgb() is not null;
		if ( apart && !_apartOn )
		{
			_apartOn = true;
			_apart.Set( true, false );
			ShowApart();
		}
		var iris = eyes.Iris();
		if ( iris != _irisShown )
		{
			_irisShown = iris;
			_iris.Set( iris * 100f, false );
		}
		var pupil = eyes.Pupil();
		if ( pupil != _pupilShown )
		{
			_pupilShown = pupil;
			_pupil.Set( pupil * 100f, false );
		}
		var strength = eyes.Strength();
		if ( strength != _strengthShown )
		{
			_strengthShown = strength;
			_strength.Set( strength * 100f, false );
		}
		var pattern = eyes.PatternSeed();
		if ( pattern != _patternShown )
		{
			_patternShown = pattern;
			_pattern.Set( pattern < 0f ? 0f : pattern, false );
		}
	}
}
