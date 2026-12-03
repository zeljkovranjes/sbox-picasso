/// <summary>
/// The Paint workspace's options bar, as in Photoshop or Krita: a strip at the top of the 3D view with the picked tool's
/// name and only its own settings. Brushes: Size, Opacity, Hardness (the soft ones: brush, eraser) and Finish (not the
/// eraser). Fill: Opacity and Finish. Shapes: how drawn (outline, fill, or both; not a line or curve), Width (its
/// outline's), Sides or Points (a polygon, a star), Opacity and Finish. While the eyes are what you paint on, the
/// Eyes only / Eyes and body switch follows (Customize's eye view, see <see cref="PicassoEyesView"/>). At its right,
/// what needs saying in place: why the last stroke couldn't start, the character still being read, a curve waiting to
/// be bent, that both eyes share one picture. Rebuilt only when the tool changes; its contents slide in.
/// </summary>
public sealed class PicassoPaintOptions : Sandbox.UI.Panel
{
	PicassoBodyPaintSystem _paint;
	Sandbox.UI.Panel _icon;
	Sandbox.UI.Label _caption;
	Sandbox.UI.Panel _fields;
	Sandbox.UI.Label _status;
	string _shown = "";
	string _statusShown = "";
	PicassoSlider _size;
	PicassoSlider _opacity;
	Sandbox.UI.Panel _eyes;
	PicassoSegmented _eyesView;
	int _eyesShown = -1;

	/// <summary>Told when the eye view is switched: true for Eyes only.</summary>
	public System.Action<bool> EyesViewChanged { get; set; }

	/// <summary>Told after any setting changed (the page remembers them).</summary>
	public System.Action Changed { get; set; }

	public PicassoPaintOptions( PicassoBodyPaintSystem paint )
	{
		_paint = paint;
		AddClass( "paint-options" );
		var head = AddChild<Sandbox.UI.Panel>( "options-head" );
		_icon = head.AddChild<Sandbox.UI.Panel>( "options-icon" );
		_caption = head.AddChild( new Sandbox.UI.Label( "" ) );
		_caption.AddClass( "options-caption" );
		_fields = AddChild<Sandbox.UI.Panel>( "options-fields" );
		_eyes = AddChild<Sandbox.UI.Panel>( "options-field" );
		_eyes.AddClass( "options-eyes" );
		_eyes.AddChild( new Sandbox.UI.Label( "View" ) ).AddClass( "options-label" );
		_eyesView = _eyes.AddChild( new PicassoSegmented() );
		_eyesView.AddClass( "options-modes" );
		_eyesView.Add( "eyes", "Eyes only", "", "Only the eyes are drawn while you paint them" );
		_eyesView.Add( "body", "Eyes and body", "", "Everything is drawn as usual" );
		System.Action<string> view = value =>
		{
			var told = EyesViewChanged;
			if ( told is not null ) told( value == "eyes" );
		};
		_eyesView.Changed = view;
		_eyes.Style.Display = DisplayMode.None;
		_status = AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "options-status" );
		PicassoText.Clip( _status );
	}

	/// <summary>Shows tool <paramref name="id"/>'s settings (nothing is rebuilt when it is the one shown).</summary>
	public void Show( string id )
	{
		if ( id == _shown ) return;
		_shown = id;
		_icon.Style.SetBackgroundImage( PicassoIcons.Path( PicassoPaintToolColumn.IconOf( id ) ) );
		_caption.Text = PicassoPaintToolColumn.CaptionOf( id ).ToUpperInvariant();
		PicassoMotion.Flicker( _caption );
		_fields.DeleteChildren( true );
		_size = null;
		_opacity = null;
		// Restarted, so the new settings slide in
		_fields.SetClass( "swap-a", !_fields.HasClass( "swap-a" ) );
		_fields.SetClass( "swap-b", !_fields.HasClass( "swap-a" ) );

		var brush = _paint.Brush;
		if ( id == PicassoPaintToolColumn.Select || id == PicassoPaintToolColumn.Stickers ) return;
		var shape = id.StartsWith( PicassoPaintToolColumn.ShapePrefix ) ? id.Substring( PicassoPaintToolColumn.ShapePrefix.Length ) : "";
		var tool = brush.Tool;

		if ( shape != "" && !PicassoPaintShapes.Open( shape ) )
		{
			var modes = _fields.AddChild( new PicassoSegmented() );
			modes.AddClass( "options-modes" );
			modes.Add( PicassoPaintBrush.OutlineMode, "Outline", "", "Only its outline, in the colour" );
			modes.Add( PicassoPaintBrush.FillMode, "Fill", "", "Filled with the colour" );
			modes.Add( PicassoPaintBrush.BothMode, "Both", "", "Filled with the second colour, outlined in the colour" );
			modes.Set( brush.ShapeMode, false );
			System.Action<string> mode = value =>
			{
				_paint.Brush.ShapeMode = value;
				Told();
			};
			modes.Changed = mode;
		}
		if ( !tool.Fills )
		{
			_size = Slider( shape != "" ? "Width" : "Size", PicassoPaintBrush.MinSize, PicassoPaintBrush.MaxSize, 0.8f, brush.Size, "\"", 1f, 2 );
			_size.Tooltip = shape != "" ? "The outline's width, in inches ([ and ])" : "The brush's size on your character, in inches ([ and ])";
			System.Action<float> size = value =>
			{
				_paint.Brush.Size = value;
				Told();
			};
			_size.Changed = size;
		}
		if ( PicassoPaintShapes.Counted( shape ) )
		{
			var sides = Slider( shape == PicassoPaintShapes.Star ? "Points" : "Sides", PicassoPaintShapes.MinSides, PicassoPaintShapes.MaxSides, 5f, brush.Sides, "", 1f, 0 );
			sides.Step = 1f;
			System.Action<float> count = value =>
			{
				_paint.Brush.Sides = (int)MathF.Round( value );
				Told();
			};
			sides.Changed = count;
		}
		if ( !tool.Erases )
		{
			_opacity = Slider( "Opacity", PicassoPaintBrush.MinOpacity, 1f, 1f, brush.Opacity, "%", 100f, 0 );
			_opacity.Tooltip = "How much each stroke covers (1 to 0 for 10% to 100%)";
			System.Action<float> opacity = value =>
			{
				_paint.Brush.Opacity = value;
				Told();
			};
			_opacity.Changed = opacity;
		}
		if ( tool.Soft )
		{
			var hardness = Slider( "Hardness", 0f, 1f, 0.5f, 1f - brush.Softness, "%", 100f, 0 );
			hardness.Tooltip = "How sharp the edge is: 0% soft all the way in, 100% hard";
			System.Action<float> hard = value =>
			{
				_paint.Brush.Softness = 1f - value;
				Told();
			};
			hardness.Changed = hard;
		}
		if ( !tool.Erases )
		{
			var group = _fields.AddChild<Sandbox.UI.Panel>( "options-field" );
			group.AddChild( new Sandbox.UI.Label( "Finish" ) ).AddClass( "options-label" );
			var finish = group.AddChild( new PicassoDropdown() );
			finish.AddClass( "options-finish" );
			for ( int i = 0; i < PicassoPaintFinishes.Count; i++ ) finish.Add( PicassoPaintFinishes.NameAt( i ), PicassoPaintFinishes.TitleAt( i ) );
			finish.Default = "";
			finish.Set( PicassoPaintFinishes.Canonical( brush.Finish ?? "" ), false );
			finish.Tooltip = "How the paint's surface looks: matte, satin, gloss, metal, chrome or glowing";
			finish.TooltipClass = "picasso-tooltip";
			System.Action<string> pickFinish = value =>
			{
				_paint.Brush.Finish = value;
				Told();
			};
			finish.Changed = pickFinish;
		}
	}

	/// <summary>Shows the brush's size and opacity again (changed by keys).</summary>
	public void ShowValues()
	{
		_size?.Set( _paint.Brush.Size, false );
		_opacity?.Set( _paint.Brush.Opacity, false );
	}

	/// <summary>Shows the eye view switch (only while the eyes are painted), set to Eyes only or Eyes and body.</summary>
	public void ShowEyesView( bool shown, bool eyesOnly )
	{
		var state = !shown ? 0 : eyesOnly ? 1 : 2;
		if ( state == _eyesShown ) return;
		_eyesShown = state;
		_eyes.Style.Display = shown ? DisplayMode.Flex : DisplayMode.None;
		if ( shown ) _eyesView.Set( eyesOnly ? "eyes" : "body", false );
	}

	/// <summary>Shows <paramref name="text"/> at the bar's right ("" for nothing).</summary>
	public void Status( string text )
	{
		if ( text == _statusShown ) return;
		_statusShown = text;
		_status.Text = text;
		_status.SetClass( "shown", text != "" );
	}

	PicassoSlider Slider( string title, float min, float max, float start, float value, string unit, float scale, int decimals )
	{
		var group = _fields.AddChild<Sandbox.UI.Panel>( "options-field" );
		group.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "options-label" );
		var slider = group.AddChild( new PicassoSlider() );
		slider.AddClass( "options-slider" );
		slider.Min = min;
		slider.Max = max;
		slider.Default = start;
		slider.DisplayScale = scale;
		slider.Decimals = decimals;
		slider.Unit = unit;
		slider.TooltipClass = "picasso-tooltip";
		slider.Set( value, false );
		return slider;
	}

	void Told()
	{
		var changed = Changed;
		if ( changed is not null ) changed();
	}
}
