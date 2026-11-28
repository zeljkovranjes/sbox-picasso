/// <summary>
/// A floating window over the 3D view, like the code editor's: a 32px title bar (its title in mono capitals, a slot for
/// tools on its right) to drag it by, a body its owner fills, and, when resizable, edges and corners to size it by and
/// a double-click on the title bar to maximise or restore it. Where it stands and its size are
/// <see cref="PicassoWindowFrame"/>, kept on this machine in its JSON file (<c>FileSystem.Data</c>), saved when a drag
/// ends and on maximise, loaded when it is made, and fitted to the screen whenever the screen changes. Put it in a
/// parent that covers the screen (the menu's <c>WindowHost</c>, or a full-screen page); Escape is its owner's. Its
/// title also stands huge and thin behind the title bar, and its hairlines draw in as it opens (<see cref="PicassoMotion"/>).
/// </summary>
public sealed class PicassoWindow : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Core/Controls/PicassoWindow.scss";

	PicassoWindowFrame _frame;
	string _path;
	Sandbox.UI.Panel _bar;
	Sandbox.UI.Label _title;
	// A chip after the title (which workshop a window shows), hidden while it has no words
	Sandbox.UI.Label _chip;
	float _leastWidth;
	float _leastHeight;
	float _startWidth;
	float _startHeight;
	bool _resizable;
	// The screen in the UI's units, as last fitted, and the left side kept clear (UI units)
	float _screenWidth;
	float _screenHeight;
	float _clearLeft = -1f;
	// What its host keeps clear (PicassoWindowArea), found once
	System.Func<float> _area;
	bool _areaLooked;
	// Whether it was placed once on this screen (its remembered place restored, or centred)
	bool _restored;

	/// <summary>The title bar's right side, for a few tools.</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <summary>What the window holds (a column filling the window under its title bar).</summary>
	public Sandbox.UI.Panel Body { get; private set; }

	/// <summary>Where it stands and how big it is, in the UI's units.</summary>
	public PicassoWindowFrame Frame => _frame;

	/// <summary>Whether a grip is being dragged.</summary>
	public bool Dragging { get; private set; }

	/// <param name="title">Its title (shown in capitals).</param>
	/// <param name="path">Its place's file under <c>FileSystem.Data</c>, e.g. <c>picasso/workshop-window.json</c>.</param>
	/// <param name="leastWidth">The least it can be sized to (UI units); with <paramref name="leastHeight"/>.</param>
	/// <param name="startWidth">Its size the first time (UI units), kept for good when it isn't <paramref name="resizable"/>.</param>
	public PicassoWindow( string title, string path, float leastWidth, float leastHeight, float startWidth, float startHeight, bool resizable )
	{
		_path = path;
		_leastWidth = leastWidth;
		_leastHeight = leastHeight;
		_startWidth = startWidth;
		_startHeight = startHeight;
		_resizable = resizable;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-window" );
		// Unseen and out of the mouse's way until it has a place (the frame after its parent is laid out)
		AddClass( "placing" );
		SetClass( "resizable", resizable );
		_frame = Load();

		// The title bar: the grip under it moves the window; what is on it stays clickable
		_bar = AddChild<Sandbox.UI.Panel>( "window-title" );
		var bar = _bar;
		bar.AddChild( new PicassoWindowGrip( this, 0, 0 ) );
		_title = bar.AddChild( new Sandbox.UI.Label( title ) );
		_title.AddClass( "window-name" );
		_chip = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_chip.AddClass( "window-chip" );
		bar.AddChild<Sandbox.UI.Panel>( "window-spacer" );
		Tools = bar.AddChild<Sandbox.UI.Panel>( "window-tools" );
		// The window's name in huge thin capitals behind its title bar
		PicassoMotion.AddDisplay( bar, title );

		Body = AddChild<Sandbox.UI.Panel>( "window-body" );
		PicassoMotion.AddFrameEdges( this );

		if ( !resizable ) return;
		AddChild( new PicassoWindowGrip( this, -1, 0 ) );
		AddChild( new PicassoWindowGrip( this, 1, 0 ) );
		AddChild( new PicassoWindowGrip( this, 0, -1 ) );
		AddChild( new PicassoWindowGrip( this, 0, 1 ) );
		AddChild( new PicassoWindowGrip( this, -1, -1 ) );
		AddChild( new PicassoWindowGrip( this, 1, -1 ) );
		AddChild( new PicassoWindowGrip( this, -1, 1 ) );
		AddChild( new PicassoWindowGrip( this, 1, 1 ) );
	}

	/// <summary>Puts the close icon at the title bar's right end, after its tools (its owner's Escape does the same).</summary>
	public void AddClose( System.Action close )
	{
		_bar.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "window-close" );
	}

	/// <summary>Its title.</summary>
	public string Title
	{
		get => _title.Text;
		set => _title.Text = value;
	}

	/// <summary>
	/// The chip after the title: <paramref name="words"/> in mono capitals ("" hides it), amber when
	/// <paramref name="warn"/> (never colour alone: the words say it), <paramref name="tip"/> on hover.
	/// </summary>
	public void SetChip( string words, bool warn, string tip )
	{
		_chip.Text = words ?? "";
		_chip.SetClass( "shown", !string.IsNullOrEmpty( words ) );
		_chip.SetClass( "warn", warn );
		_chip.Tooltip = tip ?? "";
	}

	public override void Tick()
	{
		base.Tick();
		FitToScreen();
	}

	/// <summary>
	/// The middle (screen pixels) of the wider free side of the screen beside the window, from <paramref name="from"/>
	/// (the right of the menu's buttons) to the screen's right edge: where your character should stand.
	/// </summary>
	public float FreeMiddle( float from )
	{
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var origin = Parent is not null ? Parent.Box.Rect.Left : 0f;
		return origin + _frame.FreeMiddle( (from - origin) / scale, _screenWidth ) * scale;
	}

	/// <summary>How far (pixels) the camera moves your character from the middle of a <paramref name="width"/> screen to stand beside the window.</summary>
	public float CharacterShift( float from, float width ) => FreeMiddle( from ) - width * 0.5f;

	/// <summary>How wide (screen pixels) the side <see cref="FreeMiddle"/> picks is; 0 until it has a place.</summary>
	public float FreeRoom( float from )
	{
		if ( _screenWidth <= 0f ) return 0f;
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var origin = Parent is not null ? Parent.Box.Rect.Left : 0f;
		return _frame.FreeRoom( (from - origin) / scale, _screenWidth ) * scale;
	}

	/// <summary>Whether it is maximised.</summary>
	public bool IsMaximised => _frame.Maximised;

	/// <summary>Maximised, or back to where it was (a double-click on the title bar); kept. Only a resizable window maximises.</summary>
	public void ToggleMaximised()
	{
		_frame.ToggleMaximised();
		UseFrame();
		Save();
	}

	/// <summary>Moves its top-left corner to (<paramref name="left"/>, <paramref name="top"/>) in UI units, held whole on screen; kept.</summary>
	public void MoveTo( float left, float top )
	{
		_frame.Grab();
		_frame.MoveBy( left - _frame.Left, top - _frame.Top, _screenWidth, _screenHeight );
		UseFrame();
		Save();
	}

	/// <summary>Sizes it from its bottom-right corner to <paramref name="width"/> × <paramref name="height"/> UI units (held to its least size and the screen); kept.</summary>
	public void SizeTo( float width, float height )
	{
		_frame.Grab();
		_frame.SizeBy( width - _frame.Width, height - _frame.Height, 1, 1, _screenWidth, _screenHeight );
		UseFrame();
		Save();
	}

	/// <summary>A grip's drag starts (<see cref="PicassoWindowGrip"/>).</summary>
	public void GripStarted()
	{
		_frame.Grab();
		Dragging = true;
		AddClass( "dragging" );
	}

	/// <summary>A grip was dragged (<paramref name="dx"/>, <paramref name="dy"/>) UI units since it started: the title bar moves the window, an edge or corner sizes it.</summary>
	public void GripMoved( PicassoWindowGrip grip, float dx, float dy )
	{
		if ( grip.Sideways == 0 && grip.Upwards == 0 ) _frame.MoveBy( dx, dy, _screenWidth, _screenHeight );
		else _frame.SizeBy( dx, dy, grip.Sideways, grip.Upwards, _screenWidth, _screenHeight );
		UseFrame();
	}

	/// <summary>A grip's drag ended: the place is kept.</summary>
	public void GripEnded()
	{
		Dragging = false;
		RemoveClass( "dragging" );
		Save();
	}

	// The screen in the UI's units (the parent covers it) and the side its host keeps clear; a change (another
	// resolution, the rail growing) fits the window again. Nothing until the parent is laid out: a window is built
	// before its page joins the screen, so its own scale is still 1 and the screen's pixels would be taken for UI
	// units (at 1305×717 that placed the 800-tall Models window on a 717-tall "screen": stuck to the top for good,
	// 2026-11-28). The parent's scale is the one its Style pixels are read in.
	void FitToScreen()
	{
		var parent = Parent;
		if ( parent is null ) return;
		var size = parent.Box.Rect.Size;
		if ( size.x <= 0f || size.y <= 0f ) return;
		var scale = MathF.Max( parent.ScaleToScreen, 0.01f );
		var width = size.x / scale;
		var height = size.y / scale;
		var clear = ClearLeft( scale );
		if ( width == _screenWidth && height == _screenHeight && clear == _clearLeft ) return;
		_screenWidth = width;
		_screenHeight = height;
		_clearLeft = clear;
		_frame.KeepClearLeft( clear );
		// The first fit opens it where it was left if that is whole on this screen, else centred; later ones hold it
		if ( _restored ) _frame.Fit( width, height );
		else _frame.Restore( width, height );
		_restored = true;
		UseFrame();
	}

	// The host's clear side in UI units from the parent's left (0 with none), rounded so layout jitter refits nothing
	float ClearLeft( float scale )
	{
		if ( !_areaLooked )
		{
			_areaLooked = true;
			_area = PicassoWindowArea.For( this );
		}
		if ( _area is null ) return 0f;
		var origin = Parent is not null ? Parent.Box.Rect.Left : 0f;
		return MathF.Max( MathF.Round( (_area() - origin) / scale ), 0f );
	}

	// The frame on screen: its place and size, or the whole screen when maximised
	void UseFrame()
	{
		var maximised = _frame.Maximised;
		SetClass( "maximised", maximised );
		RemoveClass( "placing" );
		var area = _frame.AreaLeft( _screenWidth );
		Style.Left = Sandbox.UI.Length.Pixels( maximised ? area : _frame.Left );
		Style.Top = Sandbox.UI.Length.Pixels( maximised ? 0f : _frame.Top );
		Style.Width = Sandbox.UI.Length.Pixels( maximised ? _screenWidth - area : _frame.Width );
		Style.Height = Sandbox.UI.Length.Pixels( maximised ? _screenHeight : _frame.Height );
	}

	PicassoWindowFrame Load()
	{
		PicassoWindowFrame frame = null;
		try
		{
			if ( FileSystem.Data.FileExists( _path ) ) frame = Json.Deserialize<PicassoWindowFrame>( FileSystem.Data.ReadAllText( _path ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + _path + ": " + e.Message );
		}
		if ( frame is null ) frame = new PicassoWindowFrame();
		frame.Setup( _leastWidth, _leastHeight, _startWidth, _startHeight, _resizable );
		return frame;
	}

	void Save()
	{
		var folder = _path.LastIndexOf( '/' );
		if ( folder > 0 ) FileSystem.Data.CreateDirectory( _path.Substring( 0, folder ) );
		FileSystem.Data.WriteAllText( _path, Json.Serialize( _frame ) );
	}
}
