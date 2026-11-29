/// <summary>
/// How a cycling part (the Head, the Torso, the limbs) opens instead of a panel:
/// - a round arrow button either side of it steps through its own body group's looks (the Head's
///   shapes) or, without one, the model's skins (the Torso); your avatar's first, wrapping round at either end. Only
///   looks that show the part: nothing here can make a part invisible. With nothing to step through, no arrows;
/// - above it (the Torso and below: upright beside it, on its label's side), its paint (<see cref="PicassoPaint"/>):
///   the Player Model Selector's finishes as swatches (the skin itself first), two colour strips, a hue and how
///   strongly it tints, each with a round handle in the part's current colour, and after a thin divider, the line icon
///   of each other painted part: a click matches it (the body takes the head's finish and colour). Short mono captions
///   name the groups (FINISH, MATCH, COLOUR) and the look under the next arrow (LOOK 2 OF 5); the marks name themselves
///   on hover.
/// Built from the player's current model (see <see cref="PicassoPartOptions"/>). <see cref="PicassoCallouts"/> places it
/// round the part in 3D every frame (<see cref="Place"/>). Every change shows at once and is written to your look.
/// </summary>
public sealed class PicassoPartCycler : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Customize/PicassoPartCycler.scss";
	const string SkinName = "The skin itself";
	// Steps change the look at once; it is written to disk once they settle
	const float SaveDelaySeconds = 0.5f;

	PicassoLookSystem _looks;
	PicassoPaint _paint;
	// The Torso and the parts below it: the paint upright beside the part, not above it
	bool _beside;
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();
	// What the arrows step through: the body group's choices (-1: your avatar's), or else the skins ("": your avatar's)
	string _group = "";
	List<int> _choices = new List<int>();
	List<string> _skins = new List<string>();
	int _at;
	Sandbox.UI.Panel _previous;
	Sandbox.UI.Panel _next;
	// Plain holders code moves every frame: an arrow has CSS transitions, and moving a panel with transitions starts
	// them again (two copies of its whole style each frame)
	Sandbox.UI.Panel _previousAt;
	Sandbox.UI.Panel _nextAt;
	Sandbox.UI.Panel _look;
	// The mono caption under the next arrow: which look of how many
	Sandbox.UI.Label _step;
	// The two colour strips, under their caption
	Sandbox.UI.Panel _stripRow;
	List<Sandbox.UI.Panel> _swatches = new List<Sandbox.UI.Panel>();
	List<string> _swatchFinishes = new List<string>();
	PicassoSlider _hue;
	PicassoSlider _tint;
	PicassoColourSwatch _colourSwatch;
	bool _unsaved;
	float _changedAt;

	/// <param name="parts">Every part, for the ones whose paint this one can match.</param>
	public PicassoPartCycler( PicassoCalloutPart part, PicassoPartOptions options, PicassoLookSystem looks, SkinnedModelRenderer body, PicassoCalloutParts parts )
	{
		_looks = looks;
		_paint = looks.Look.Paint( part.Paint );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-part-cycler" );
		_beside = part.PaintBeside;
		SetClass( "beside", _beside );

		var model = body.Model;
		_group = options.OwnGroup( part, model );
		if ( _group != "" ) GroupLooks( model, options );
		else if ( options.HasSkin( part, model ) ) SkinLooks( model );

		_previousAt = AddChild<Sandbox.UI.Panel>( "arrow-at" );
		_previous = _previousAt.AddChild<Sandbox.UI.Panel>( "arrow previous" );
		PicassoIcons.Add( _previous, "chevron-left" );
		_previous.Tooltip = "Previous look";
		_previous.TooltipClass = "picasso-tooltip";
		System.Action back = () => Step( -1 );
		_previous.AddEventListener( "onclick", back );

		_nextAt = AddChild<Sandbox.UI.Panel>( "arrow-at" );
		_next = _nextAt.AddChild<Sandbox.UI.Panel>( "arrow next" );
		PicassoIcons.Add( _next, "chevron-right" );
		_next.Tooltip = "Next look";
		_next.TooltipClass = "picasso-tooltip";
		System.Action forward = () => Step( 1 );
		_next.AddEventListener( "onclick", forward );
		_step = _nextAt.AddChild( new Sandbox.UI.Label( "" ) );
		_step.AddClass( "step-caption" );
		ShowStep();

		SetClass( "no-steps", Steps < 2 );

		_look = AddChild<Sandbox.UI.Panel>( "look" );
		if ( _paint is null ) _look.AddClass( "unpainted" );
		else
		{
			BuildPaint( part, parts );
			Paint();
		}
	}

	// The group's looks that show the part, your avatar's first
	void GroupLooks( Model model, PicassoPartOptions options )
	{
		_choices.Add( -1 );
		foreach ( var bodyPart in model.BodyParts )
		{
			if ( bodyPart.Name != _group ) continue;

			var index = 0;
			foreach ( var choice in bodyPart.Choices )
			{
				if ( options.Choices.Shows( choice.Name ) ) _choices.Add( index );
				index++;
			}
		}
		_at = Math.Max( 0, _choices.IndexOf( _looks.Look.BodyGroup( _group ) ) );
	}

	// The model's skins, your avatar's first
	void SkinLooks( Model model )
	{
		_skins.Add( "" );
		for ( int i = 0; i < model.MaterialGroupCount; i++ ) _skins.Add( model.GetMaterialGroupName( i ) );
		_at = Math.Max( 0, _skins.IndexOf( _looks.Look.Skin ) );
	}

	int Steps => _group != "" ? _choices.Count : _skins.Count;

	void ShowStep() => _step.Text = $"Look {_at + 1} of {Steps}";

	/// <summary>How wide its paint stands on screen, in screen pixels.</summary>
	public float PaintWidth => _look.Box.Rect.Width;

	// The part's paint: finishes and the match marks, then the two colour strips
	void BuildPaint( PicassoCalloutPart part, PicassoCalloutParts parts )
	{
		var swatches = _look.AddChild<Sandbox.UI.Panel>( "swatches" );
		swatches.AddChild( new Sandbox.UI.Label( "Finish" ) ).AddClass( "paint-caption" );
		Swatch( swatches, "", SkinName );
		foreach ( var finish in _finishes.All ) Swatch( swatches, finish.Name, finish.Name );

		// Any colour: the picker (palette, recent, eyedropper); the colour becomes the nearest hue and strength the finish can show
		_colourSwatch = swatches.AddChild( new PicassoColourSwatch() );
		_colourSwatch.AddClass( "colour-pick" );
		System.Action pickColour = PickColour;
		_colourSwatch.Clicked = pickColour;

		// One icon per other piece's paint (the torso and arms share the chest's)
		var matched = new List<string>();
		foreach ( var other in parts.All )
		{
			if ( other.Paint == "" || other.Paint == part.Paint || matched.Contains( other.Paint ) ) continue;

			if ( matched.Count == 0 )
			{
				swatches.AddChild<Sandbox.UI.Panel>( "divider" );
				swatches.AddChild( new Sandbox.UI.Label( "Match" ) ).AddClass( "paint-caption" );
			}
			matched.Add( other.Paint );
			var match = swatches.AddChild<Sandbox.UI.Panel>( "match" );
			match.Style.SetBackgroundImage( $"/ui/callouts/part-{other.Name.ToLowerInvariant()}.svg" );
			match.Tooltip = $"Match the {other.Name.ToLowerInvariant()}";
			var source = _looks.Look.Paint( other.Paint );
			System.Action copy = () => Match( source );
			match.AddEventListener( "onclick", copy );
		}

		var strips = _look.AddChild<Sandbox.UI.Panel>( "strips" );
		strips.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "paint-caption" );
		_stripRow = strips.AddChild<Sandbox.UI.Panel>( "strip-row" );
		_hue = Strip( "hue", 0.6f, _paint.Hue );
		System.Action<float> hue = value =>
		{
			_paint.Hue = value;
			Changed();
		};
		_hue.Changed = hue;

		_tint = Strip( "strength", 0f, _paint.Tint );
		System.Action<float> tint = value =>
		{
			_paint.Tint = value;
			Changed();
		};
		_tint.Changed = tint;
		swatches.AddChild<Sandbox.UI.Panel>( "divider" );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
		swatches.AddChild( new PicassoIconButton( "code", "Edit your look as code", "", code ) );
		PicassoMotion.Stagger( swatches );
	}

	// Opens the colour picker by the swatch; Escape gives the paint back as it was
	void PickColour()
	{
		var finish = _finishes.Find( _paint.Finish );
		var start = PicassoColours.Hex( _colours.Of( finish, _paint.Hue, _paint.Tint ) );
		var hue = _paint.Hue;
		var tint = _paint.Tint;
		System.Action<string> preview = hex =>
		{
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			if ( hex == start )
			{
				_paint.Hue = hue;
				_paint.Tint = tint;
			}
			else
			{
				var near = _colours.Nearest( _finishes.Find( _paint.Finish ), colour.Value.r, colour.Value.g, colour.Value.b );
				_paint.Hue = near[0];
				_paint.Tint = near[1];
			}
			_hue.Set( _paint.Hue, false );
			_tint.Set( _paint.Tint, false );
			Changed();
		};
		PicassoColourPanel.OpenBelow( _colourSwatch, start, preview, preview );
	}

	void Swatch( Sandbox.UI.Panel swatches, string finish, string title )
	{
		var swatch = swatches.AddChild<Sandbox.UI.Panel>( "swatch" );
		swatch.Tooltip = title;
		var known = _finishes.Find( finish );
		if ( known is null ) swatch.AddClass( "skin" );
		else swatch.Style.BackgroundColor = new Color( known.Red, known.Green, known.Blue );

		System.Action pick = () =>
		{
			_paint.Finish = finish;
			Changed();
		};
		swatch.AddEventListener( "onclick", pick );
		_swatches.Add( swatch );
		_swatchFinishes.Add( finish );
	}

	PicassoSlider Strip( string kind, float start, float value )
	{
		var strip = _stripRow.AddChild( new PicassoSlider() );
		strip.AddClass( kind );
		if ( _beside ) strip.MakeVertical();
		strip.Default = start;
		strip.Set( value, false );
		return strip;
	}

	// Takes another part's paint, strips and all
	void Match( PicassoPaint source )
	{
		_paint.CopyFrom( source );
		_hue.Set( _paint.Hue, false );
		_tint.Set( _paint.Tint, false );
		Changed();
	}

	// The swatch picked, the strength strip running from the finish's own colour to the hue's, and both handles in
	// the part's colour now
	void Paint()
	{
		var finish = _finishes.Find( _paint.Finish );
		for ( int i = 0; i < _swatches.Count; i++ ) _swatches[i].SetClass( "picked", _swatchFinishes[i] == _paint.Finish );

		_hue.Knob.Style.BackgroundColor = _colours.Hue( _paint.Hue );
		_tint.Knob.Style.BackgroundColor = _colours.Of( finish, _paint.Hue, _paint.Tint );
		_colourSwatch.Show( PicassoColours.Hex( _colours.Of( finish, _paint.Hue, _paint.Tint ) ) );
		_colourSwatch.Tooltip = "Any colour: palette, recent, or pick one from the screen";
		var direction = _beside ? "to top" : "to right";
		_tint.Bar.Style.Set( "background-image", $"linear-gradient( {direction}, {Css( _colours.Own( finish ) )}, {Css( _colours.Hue( _paint.Hue ) )} )" );
	}

	// A colour as CSS, in whole numbers (they read the same in every culture)
	static string Css( Color colour ) => $"rgb( {(int)(colour.r * 255f)}, {(int)(colour.g * 255f)}, {(int)(colour.b * 255f)} )";

	/// <summary>
	/// Puts the arrows' and the paint's anchor points, in this panel's units: one arrow either side of the part, its
	/// paint above it, or beside it, standing out to the left when <paramref name="left"/>.
	/// </summary>
	public void Place( Vector2 previous, Vector2 next, Vector2 look, bool left )
	{
		_previousAt.Style.Left = Sandbox.UI.Length.Pixels( previous.x );
		_previousAt.Style.Top = Sandbox.UI.Length.Pixels( previous.y );
		_nextAt.Style.Left = Sandbox.UI.Length.Pixels( next.x );
		_nextAt.Style.Top = Sandbox.UI.Length.Pixels( next.y );
		_look.Style.Left = Sandbox.UI.Length.Pixels( look.x );
		_look.Style.Top = Sandbox.UI.Length.Pixels( look.y );
		// Beside the part, it stands out to the left of its point on the left side, to the right on the right
		SetClass( "beside-left", left );
	}

	// One look on, or back, wrapping round
	void Step( int by )
	{
		var steps = Steps;
		if ( steps < 2 ) return;

		_at = (_at + by + steps) % steps;
		if ( _group != "" ) _looks.Look.SetBodyGroup( _group, _choices[_at] );
		else _looks.Look.Skin = _skins[_at];
		ShowStep();
		Changed();
	}

	void Changed()
	{
		if ( _paint is not null ) Paint();
		_unsaved = true;
		_changedAt = RealTime.Now;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _unsaved && RealTime.Now - _changedAt > SaveDelaySeconds ) SaveNow();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _unsaved ) SaveNow();
	}

	void SaveNow()
	{
		_unsaved = false;
		_looks.Save();
	}
}
