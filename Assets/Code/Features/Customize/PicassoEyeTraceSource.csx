/// <summary>
/// "Trace from picture" in the Eyes panel: a popover listing the eye pictures (PNG or JPG) the player put in the game's
/// data folder under <see cref="Folder"/>; picking one traces it (<see cref="PicassoEyeTracer"/>, a little each frame)
/// and hands the eye code to the caller, who applies it with Undo. Big pictures are read twice: shrunk to find the
/// iris, then the iris alone at up to <see cref="TraceSide"/> pixels. "The iris fills the picture" skips the search.
/// </summary>
public sealed class PicassoEyeTraceSource : Sandbox.UI.Panel
{
	/// <summary>Where the pictures are, in the game's data folder.</summary>
	public const string Folder = "picasso/eye-pictures";
	const string StyleSheetPath = "/Code/Features/Customize/PicassoEyeTrace.scss";
	const string FillsKey = "eyes.trace.fills";
	// The shrunk picture the iris is found in, and the most the iris alone is read at (pixels, its longer side)
	const int FindSide = 320;
	const int TraceSide = 400;
	// Work a frame: picture pixels copied, and the tracer's units (each well under the script's instruction limit)
	const int PixelsPerFrame = 12000;
	const int UnitsPerFrame = 12000;
	const int MostPictures = 48;
	// How much of the iris round it is read, iris radii each way
	const float Margin = 1.35f;

	System.Action<string> _done;
	PicassoPopover _popover;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _status;
	Sandbox.UI.Panel _bar;
	PicassoToggle _fills;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();

	// The work: 0 waiting for a pick, 1 copying the shrunk picture, 2 finding the iris, 3 copying the iris, 4 tracing
	int _phase;
	Bitmap _picture;
	Color32[] _pixels;
	int _sourceWidth;
	byte[] _bytes;
	int _width;
	int _height;
	int _cursor;
	// The copy: its corner in the source, and source pixels per copied pixel each way
	int _fromX;
	int _fromY;
	int _step;
	float _scale;
	PicassoEyeTracer _tracer;

	/// <summary>
	/// Opens the picker below <paramref name="anchor"/>; <paramref name="done"/> gets the traced eye code once, and the
	/// popover closes. Closing it first (Escape, a press outside, the close icon) drops the work.
	/// </summary>
	public static PicassoPopover Open( Sandbox.UI.Panel anchor, System.Action<string> done )
	{
		var popover = PicassoPopover.Below( anchor );
		popover.AddClass( "picasso-eye-trace" );
		// Size and edges on the panel itself: the controls' themed .picasso-popover rule wins over a sheet's
		popover.Style.Set( "width", "320px" );
		popover.Style.Set( "padding", "0px" );
		popover.Style.Set( "gap", "0px" );
		popover.Layer.StyleSheet.Load( StyleSheetPath );
		var head = popover.AddChild<Sandbox.UI.Panel>( "et-head" );
		head.AddChild( new Sandbox.UI.Label( "Trace from picture" ) ).AddClass( "et-title" );
		System.Action close = () => { popover.Close(); };
		head.AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "et-close" );
		var body = popover.AddChild( new PicassoEyeTraceSource( popover, done ) );
		body.AddClass( "et-body" );
		return popover;
	}

	public PicassoEyeTraceSource( PicassoPopover popover, System.Action<string> done )
	{
		_popover = popover;
		_done = done;
		var fills = AddChild<Sandbox.UI.Panel>( "et-row" );
		PicassoText.Clip( fills.AddChild( new Sandbox.UI.Label( "The iris fills the picture" ) ) ).AddClass( "et-label" );
		_fills = fills.AddChild( new PicassoToggle() );
		_fills.Set( PicassoUiMemory.GetFlag( FillsKey, false ), false );
		System.Action<bool> changed = on => { PicassoUiMemory.SetFlag( FillsKey, on ); };
		_fills.Changed = changed;
		fills.Tooltip = "On: the picture is the iris, cropped to it. Off: the iris is found in the picture";
		fills.TooltipClass = "picasso-tooltip";
		_list = AddChild<Sandbox.UI.Panel>( "et-list picasso-scroll" );
		var foot = AddChild<Sandbox.UI.Panel>( "et-foot" );
		_bar = foot.AddChild<Sandbox.UI.Panel>( "et-bar" );
		_bar.AddChild<Sandbox.UI.Panel>( "et-fill" );
		_status = PicassoText.Clamp( foot.AddChild( new Sandbox.UI.Label( "" ) ), 3, 18f );
		_status.AddClass( "et-status" );
		List();
	}

	// The pictures in the folder, newest names last; a hint when there are none
	void List()
	{
		_list.DeleteChildren( true );
		_rows.Clear();
		var files = new List<string>();
		var data = FileSystem.Data;
		if ( !data.DirectoryExists( Folder ) ) data.CreateDirectory( Folder );
		foreach ( var pattern in new string[] { "*.png", "*.jpg", "*.jpeg" } )
			foreach ( var file in data.FindFile( Folder, pattern, false ) )
				if ( files.Count < MostPictures && !files.Contains( file ) ) files.Add( file );
		// By name, any case (StringComparer is out of scripts' reach)
		for ( int a = 1; a < files.Count; a++ )
			for ( int b = a; b > 0 && string.Compare( files[b - 1], files[b], StringComparison.OrdinalIgnoreCase ) > 0; b-- )
			{
				var swap = files[b - 1];
				files[b - 1] = files[b];
				files[b] = swap;
			}
		if ( files.Count == 0 )
		{
			var hint = _list.AddChild( new Sandbox.UI.Label( "Put pictures of an eye (PNG or JPG) in the game's data folder, under " + Folder + ", then open this again" ) );
			hint.AddClass( "et-hint" );
			return;
		}
		foreach ( var file in files )
		{
			var path = Folder + "/" + file;
			var row = _list.AddChild<Sandbox.UI.Panel>( "et-picture" );
			var thumb = row.AddChild<Sandbox.UI.Panel>( "et-thumb" );
			var texture = Texture.Load( FileSystem.Data, path, false );
			if ( texture is not null ) thumb.Style.SetBackgroundImage( texture );
			PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( file ) ) ).AddClass( "et-name" );
			System.Action<Sandbox.UI.PanelEvent> pick = e => { Pick( path ); };
			row.AddEventListener( "onclick", pick );
			_rows.Add( row );
		}
	}

	/// <summary>Traces the picture at <paramref name="path"/> in the data folder (a row's click); ignored while one is tracing.</summary>
	public void Pick( string path )
	{
		if ( _phase != 0 ) return;
		var texture = Texture.Load( FileSystem.Data, path, false );
		_picture = texture is null ? null : texture.GetBitmap( 0 );
		if ( _picture is null )
		{
			Fail( "That picture doesn't load: use a PNG or JPG" );
			return;
		}
		foreach ( var row in _rows ) row.AddClass( "busy" );
		SetClass( "working", true );
		if ( _fills.Value )
		{
			// The picture is the iris: read it whole, round its middle
			var side = MathF.Min( _picture.Width, _picture.Height );
			ReadIris( _picture.Width * 0.5f - 0.5f, _picture.Height * 0.5f - 0.5f, side * 0.5f );
			return;
		}
		// Find the iris in the picture shrunk
		var longest = Math.Max( _picture.Width, _picture.Height );
		_scale = longest > FindSide ? FindSide / (float)longest : 1f;
		var small = _scale < 1f ? _picture.Resize( Math.Max( 1, (int)(_picture.Width * _scale) ), Math.Max( 1, (int)(_picture.Height * _scale) ), true ) : _picture;
		_scale = small.Width / (float)_picture.Width;
		Copy( small.GetPixels32(), small.Width, 0, 0, small.Width, small.Height, 1 );
		if ( small != _picture ) small.Dispose();
		_phase = 1;
	}

	// Reads the iris round (x, y) radius r (source pixels) at up to TraceSide pixels, to trace with the circle as a hint
	void ReadIris( float x, float y, float r )
	{
		var half = r * Margin;
		var left = Math.Max( 0, (int)MathF.Floor( x - half ) );
		var top = Math.Max( 0, (int)MathF.Floor( y - half ) );
		var right = Math.Min( _picture.Width, (int)MathF.Ceiling( x + half ) + 1 );
		var bottom = Math.Min( _picture.Height, (int)MathF.Ceiling( y + half ) + 1 );
		var step = Math.Max( 1, (int)MathF.Ceiling( Math.Max( right - left, bottom - top ) / (float)TraceSide ) );
		Copy( _picture.GetPixels32(), _picture.Width, left, top, (right - left) / step, (bottom - top) / step, step );
		_hintX = (x - left + 0.5f) / step - 0.5f;
		_hintY = (y - top + 0.5f) / step - 0.5f;
		_hintR = r / step;
		_phase = 3;
	}

	float _hintX;
	float _hintY;
	float _hintR;

	void Copy( Color32[] pixels, int sourceWidth, int fromX, int fromY, int width, int height, int step )
	{
		_pixels = pixels;
		_sourceWidth = sourceWidth;
		_fromX = fromX;
		_fromY = fromY;
		_width = Math.Max( width, 1 );
		_height = Math.Max( height, 1 );
		_step = step;
		_bytes = new byte[_width * _height * 4];
		_cursor = 0;
	}

	// Copies a frame's share of the picture into the tracer's bytes, each pixel the mean of its step x step source pixels
	bool Copying()
	{
		var total = _width * _height;
		var budget = PixelsPerFrame;
		while ( budget > 0 && _cursor < total )
		{
			var i = _cursor % _width;
			var j = _cursor / _width;
			var r = 0;
			var g = 0;
			var b = 0;
			var a = 0;
			for ( int sy = 0; sy < _step; sy++ )
				for ( int sx = 0; sx < _step; sx++ )
				{
					var c = _pixels[(_fromY + j * _step + sy) * _sourceWidth + _fromX + i * _step + sx];
					r += c.r;
					g += c.g;
					b += c.b;
					a += c.a;
				}
			var n = _step * _step;
			var o = _cursor * 4;
			_bytes[o] = (byte)(r / n);
			_bytes[o + 1] = (byte)(g / n);
			_bytes[o + 2] = (byte)(b / n);
			_bytes[o + 3] = (byte)(a / n);
			budget -= n;
			_cursor++;
		}
		return _cursor >= total;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _phase == 1 && Copying() )
		{
			_pixels = null;
			_tracer = new PicassoEyeTracer( _bytes, _width, _height );
			_tracer.StopAfterCircle = true;
			_phase = 2;
		}
		else if ( _phase == 2 && _tracer.Step( UnitsPerFrame ) )
		{
			if ( _tracer.Mistake != "" )
			{
				Fail( _tracer.Mistake );
				return;
			}
			// Back to the full picture's pixels (pixel centres)
			ReadIris( (_tracer.CircleX + 0.5f) / _scale - 0.5f, (_tracer.CircleY + 0.5f) / _scale - 0.5f, _tracer.CircleRadius / _scale );
		}
		else if ( _phase == 3 && Copying() )
		{
			_pixels = null;
			_tracer = new PicassoEyeTracer( _bytes, _width, _height );
			_tracer.Hint( _hintX, _hintY, _hintR );
			_phase = 4;
		}
		else if ( _phase == 4 && _tracer.Step( UnitsPerFrame ) )
		{
			if ( _tracer.Mistake != "" )
			{
				Fail( _tracer.Mistake );
				return;
			}
			var code = _tracer.Code;
			Finish();
			_popover.Close();
			_done?.Invoke( code );
			return;
		}
		Show();
	}

	// Progress: copying the shrunk picture, finding the iris, copying the iris, tracing
	void Show()
	{
		if ( _phase == 0 ) return;
		var copied = _width * _height > 0 ? _cursor / (float)(_width * _height) : 1f;
		var found = _phase == 2 && _tracer is not null ? MathF.Min( _tracer.Progress / 0.3f, 1f ) : (_phase > 2 ? 1f : 0f);
		var fills = _fills.Value;
		var amount = 0f;
		if ( _phase == 1 ) amount = 0.05f * copied;
		else if ( _phase == 2 ) amount = 0.05f + 0.25f * found;
		else if ( _phase == 3 ) amount = (fills ? 0f : 0.3f) + (fills ? 0.1f : 0.05f) * copied;
		else if ( _phase == 4 ) amount = (fills ? 0.1f : 0.35f) + (fills ? 0.9f : 0.65f) * _tracer.Progress;
		var words = _phase == 4 ? _tracer.Stage : (_phase == 2 ? "Finding the iris" : "Reading the picture");
		_status.Text = words + " " + (int)(amount * 100f) + "%";
		_status.SetClass( "error", false );
		_bar.GetChild( 0 ).Style.Set( "width", (amount * 100f).ToString( "0.#" ) + "%" );
	}

	void Fail( string why )
	{
		Finish();
		_status.Text = why;
		_status.SetClass( "error", true );
		_bar.GetChild( 0 ).Style.Set( "width", "0%" );
	}

	// Back to waiting for a pick, the pictures freed
	void Finish()
	{
		_phase = 0;
		_tracer = null;
		_pixels = null;
		_bytes = null;
		_picture?.Dispose();
		_picture = null;
		foreach ( var row in _rows ) row.RemoveClass( "busy" );
		SetClass( "working", false );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_picture?.Dispose();
		_picture = null;
	}
}
