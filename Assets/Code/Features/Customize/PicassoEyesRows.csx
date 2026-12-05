/// <summary>
/// Customise eyes (the Eyes part's second view, see <see cref="PicassoPartPanel"/>), a card each (see
/// <see cref="PicassoPartPanel.Card"/>): Colour (the iris: your avatar's, seven natural colours as s&amp;box's own avatar
/// editor offers them, six bright ones, any colour; each eye its own), Iris (iris and pupil size in percent, and the
/// pattern: the iris's fibres, the eye's own at 0, another at each step), White and glow (the sclera's colour, the
/// glow's colour and strength) and Make your own ("Trace from picture" and "Draw"). Every change shows at once and
/// saves once it settles; the panel's undo puts the eyes back as they were when it opened. Your look is asked for its
/// eyes each time (an undo or an outfit puts in new ones), and the sliders follow it. <see cref="SaveMine"/> keeps your
/// eyes as a preset of your own.
/// </summary>
public sealed class PicassoEyesRows
{
	PicassoLookSystem _looks;
	Sandbox.UI.Panel _anchor;
	PicassoEyePresetStore _store = new PicassoEyePresetStore();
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

	/// <param name="rows">Where the cards go (the panel's scrolling column).</param>
	public PicassoEyesRows( PicassoLookSystem looks, Sandbox.UI.Panel rows )
	{
		_looks = looks;
		_anchor = rows;

		var colour = PicassoPartPanel.Card( rows, "Colour", true );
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

		var iris = PicassoPartPanel.Card( rows, "Iris", true );
		_iris = Percent( iris, "Iris", PicassoEyes.LeastIris, PicassoEyes.MostIris, "How wide the coloured ring is" );
		System.Action<float> setIris = value =>
		{
			Eyes().IrisSize = value / 100f;
			_looks.SaveSoon();
		};
		_iris.Changed = setIris;
		_pupil = Percent( iris, "Pupil", PicassoEyes.LeastPupil, PicassoEyes.MostPupil, "How wide the black middle is" );
		System.Action<float> setPupil = value =>
		{
			Eyes().PupilSize = value / 100f;
			_looks.SaveSoon();
		};
		_pupil.Changed = setPupil;
		var row = iris.Add( new PicassoPropertyRow( "Pattern", "eyes" ) );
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

		var white = PicassoPartPanel.Card( rows, "White and glow", false );
		Title( white.Content, "White" );
		System.Func<string> getWhite = () => Eyes().Sclera ?? "";
		System.Action<string> setWhite = value => Eyes().Sclera = value;
		white.Content.AddChild( new PicassoEyeSwatches( looks, "The eye's own", _whiteColours, _whiteNames, getWhite, setWhite ) );
		Title( white.Content, "Glow" );
		System.Func<string> getGlow = () => Eyes().Glow ?? "";
		System.Action<string> setGlow = value => Eyes().Glow = value;
		white.Content.AddChild( new PicassoEyeSwatches( looks, "No glow", _glowColours, _glowNames, getGlow, setGlow ) );
		_strength = Percent( white, "Strength", 0f, 1f, "How brightly the iris glows" );
		_strength.Default = 50f;
		System.Action<float> setStrength = value =>
		{
			Eyes().GlowStrength = value / 100f;
			_looks.SaveSoon();
		};
		_strength.Changed = setStrength;

		var make = PicassoPartPanel.Card( rows, "Make your own", true );
		var hint = make.Content.AddChild( new Sandbox.UI.Label( "Copy an eye from a picture, or draw one by hand. Either becomes a design you can edit as code." ) );
		hint.AddClass( "hint" );
		var actions = make.Content.AddChild<Sandbox.UI.Panel>( "eye-make" );
		System.Action trace = () => Trace();
		_trace = actions.AddChild( new PicassoButton( "Trace from picture", "secondary", trace ) );
		_trace.Tooltip = "Copy an eye from a picture: its colours, rings and shapes become a design you can edit as code";
		// Draw an eye by hand (PicassoEyeDrawPad, EyeDraw's): it applies with its own Undo and opens the look as code
		System.Action draw = () => PicassoEyeDrawPad.Open( Game.ActiveScene );
		_draw = actions.AddChild( new PicassoButton( "Draw", "secondary", draw ) );
		_draw.Tooltip = "Draw an eye by hand: strokes, shapes and symmetry become a design you can edit as code";

		Sync();
	}

	PicassoEyes Eyes() => _looks.Look.EyesOrNew();

	/// <summary>Keeps your eyes now as a preset of your own, with Undo; a toast says when there is no room.</summary>
	public void SaveMine()
	{
		var eyes = _looks.Look.Eyes;
		if ( eyes is null || !eyes.IsSet() ) return;
		var entry = _store.Add( PicassoEyeDesigns.CodeOf( eyes ) );
		if ( entry is null )
		{
			PicassoToasts.Show( _anchor, $"You have {PicassoEyePresetStore.Most} eye presets: remove one first", "error", "", null );
			return;
		}
		var name = entry.Name;
		System.Action undo = () => _store.Remove( name );
		PicassoToasts.Show( _anchor, "Saved as " + name + " in your presets", "ok", "Undo", undo );
	}

	// A picture of an eye (PicassoEyeTraceSource, EyeTrace's), traced into Look.Eye lines: your eyes become it with Undo,
	// and the code opens so the traced design can be touched up
	void Trace()
	{
		System.Action<string> done = code =>
		{
			var eyes = PicassoEyeDesigns.FromCode( code );
			if ( eyes is null )
			{
				PicassoToasts.Show( _anchor, "The traced eye did not read: " + PicassoEyeDesigns.Mistake( code ), "error", "", null );
				return;
			}
			PicassoEyeDesignGrid.Put( _looks, _anchor, "Traced from a picture", eyes );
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
