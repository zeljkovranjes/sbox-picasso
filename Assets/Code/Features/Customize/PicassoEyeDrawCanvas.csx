/// <summary>
/// The eye pad's round canvas (<see cref="PicassoEyeDrawPad"/>): the drawing painted by <see cref="PicassoEyeDrawRaster"/>
/// into a 256 picture shown in an iris disc, and the mouse's tools on it. Pen and eraser draw every copy as you move,
/// line and circle show a guide until you let go, fill floods, stamp puts the armed shape down, select picks the mark
/// under a click (Shift adds) or every mark a lasso goes round, and its frame moves (drag inside), turns (the round
/// handle above, 15 degree steps unless Shift) and scales (the square corner) the selection. A change of a whole mark
/// paints the picture again behind the one shown, a little a frame; strokes are added as they grow. Keys go to the pad.
/// </summary>
public sealed class PicassoEyeDrawCanvas : Sandbox.UI.Panel
{
	const int Size = 256;
	// Pixels painted and uploaded a frame (each well inside a script's instruction budget)
	const int PaintPerFrame = 60000;
	const int UploadPerFrame = 16384;
	const float InvByte = 1f / 255f;
	// Screen pixels from a handle that still take it
	const float HandleReach = 12f;
	// The turn handle above the frame's top (UI pixels)
	const float TurnLift = 24f;
	const int MostLassoDots = 160;

	PicassoEyeDrawPad _pad;
	PicassoEyeDrawRaster _front = new PicassoEyeDrawRaster( Size );
	PicassoEyeDrawRaster _back = new PicassoEyeDrawRaster( Size );
	int _shown = -1;
	Bitmap _bitmap;
	Texture _texture;
	Sandbox.UI.Panel _disc;
	Sandbox.UI.Panel _overlay;
	Sandbox.UI.Panel _frame;
	Sandbox.UI.Panel _guideLine;
	Sandbox.UI.Panel _guideRing;
	List<Sandbox.UI.Panel> _dots = new List<Sandbox.UI.Panel>();
	// Upload: rectangles still to copy into the bitmap (left, top, right, bottom per four), and rows of a whole one
	List<int> _upload = new List<int>();
	int _uploadRow = Size;
	int _framedRevision = -1;
	int _framedPicks = -1;
	float[] _box = new float[4];
	float[] _at = new float[2];

	// The drag: 0 none, 1 stroke, 2 line, 3 circle, 4 move, 5 turn, 6 scale, 7 lasso
	int _drag;
	PicassoEyeMark _stroke;
	int _strokeIndex;
	float _startX;
	float _startY;
	float _lastX;
	float _lastY;
	float _centreX;
	float _centreY;
	float _applied;
	List<float> _lasso = new List<float>();

	public PicassoEyeDrawing Drawing { get; set; }
	/// <summary>pen, eraser, line, circle, fill, stamp or select.</summary>
	public string Tool { get; set; } = "pen";
	public string Colour { get; set; } = "#000000";
	/// <summary>The pen's width, iris radii.</summary>
	public float PenWidth { get; set; } = 0.04f;
	/// <summary>Circles come filled instead of outlined.</summary>
	public bool FilledCircles { get; set; }
	/// <summary>The armed shape's marks and whether it keeps its own colours (else the pen's).</summary>
	public string StampMarks { get; set; } = "";
	public bool StampOwnColours { get; set; }
	public bool Dragging => _drag != 0;

	public PicassoEyeDrawCanvas( PicassoEyeDrawPad pad, PicassoEyeDrawing drawing )
	{
		_pad = pad;
		Drawing = drawing;
		AddClass( "ed-canvas" );
		AcceptsFocus = true;
		_disc = AddChild<Sandbox.UI.Panel>( "ed-disc" );
		var picture = _disc.AddChild<Sandbox.UI.Panel>( "ed-picture" );
		_bitmap = new Bitmap( Size, Size );
		_texture = _bitmap.ToTexture( false );
		picture.Style.SetBackgroundImage( _texture );
		_overlay = AddChild<Sandbox.UI.Panel>( "ed-overlay" );
		_frame = _overlay.AddChild<Sandbox.UI.Panel>( "ed-frame hidden" );
		_frame.AddChild<Sandbox.UI.Panel>( "ed-turn" );
		_frame.AddChild<Sandbox.UI.Panel>( "ed-scale" );
		_guideLine = _overlay.AddChild<Sandbox.UI.Panel>( "ed-guide-line hidden" );
		_guideRing = _overlay.AddChild<Sandbox.UI.Panel>( "ed-guide-ring hidden" );
	}

	/// <summary>The picture shown now (probes read it).</summary>
	public PicassoEyeDrawRaster Shown => _front;

	// The mouse in iris radii (y up), from the disc's place on screen
	float MouseX()
	{
		var rect = _disc.Box.Rect;
		return (Mouse.Position.x - rect.Left - rect.Width * 0.5f) / MathF.Max( rect.Width * 0.5f, 1f );
	}

	float MouseY()
	{
		var rect = _disc.Box.Rect;
		return -(Mouse.Position.y - rect.Top - rect.Height * 0.5f) / MathF.Max( rect.Height * 0.5f, 1f );
	}

	// Iris radii to screen pixels across the disc
	float ScreenPerRadius => _disc.Box.Rect.Width * 0.5f;

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left || Drawing is null ) return;
		Focus();
		var x = MouseX();
		var y = MouseY();
		_startX = x;
		_startY = y;
		_lastX = x;
		_lastY = y;
		var before = Drawing.Revision;
		if ( Tool == "pen" || Tool == "eraser" )
		{
			_stroke = Drawing.BeginStroke( Colour, PenWidth, Tool == "eraser", x, y );
			if ( _stroke is null ) return;
			_strokeIndex = Drawing.Marks.Count - 1;
			Grow( before, _strokeIndex, 0 );
			_drag = 1;
		}
		else if ( Tool == "line" || Tool == "circle" ) _drag = Tool == "line" ? 2 : 3;
		else if ( Tool == "fill" )
		{
			if ( Drawing.AddFill( Colour, x, y ) is null ) return;
			Grow( before, Drawing.Marks.Count - 1, 0 );
			_pad.Edited();
		}
		else if ( Tool == "stamp" )
		{
			if ( StampMarks == "" ) return;
			var count = Drawing.Paste( StampMarks, x, y, true, StampOwnColours ? "" : Colour );
			for ( int i = Drawing.Marks.Count - count; i < Drawing.Marks.Count; i++ ) Grow( i == Drawing.Marks.Count - count ? before : Drawing.Revision, i, 0 );
			_pad.Edited();
		}
		else if ( Tool == "select" ) PressSelect( x, y, e.HasShift );
	}

	void PressSelect( float x, float y, bool add )
	{
		var handle = Handle();
		if ( handle != 0 )
		{
			Drawing.Remember();
			_drag = handle;
			_centreX = (_box[0] + _box[2]) * 0.5f;
			_centreY = (_box[1] + _box[3]) * 0.5f;
			_applied = handle == 5 ? 0f : 1f;
			return;
		}
		_drag = 7;
		_lasso.Clear();
		_lasso.Add( x );
		_lasso.Add( y );
	}

	// Which part of the selection's frame the mouse is on: 4 inside, 5 the turn handle, 6 the scale corner, 0 none
	int Handle()
	{
		if ( !Drawing.SelectionBox( _box ) ) return 0;
		var rect = _disc.Box.Rect;
		var scale = ScreenPerRadius;
		var mouse = Mouse.Position;
		var left = rect.Left + (_box[0] + 1f) * scale;
		var right = rect.Left + (_box[2] + 1f) * scale;
		var top = rect.Top + (1f - _box[3]) * scale;
		var bottom = rect.Top + (1f - _box[1]) * scale;
		var lift = TurnLift * ScaleToScreen;
		if ( Near( mouse, (left + right) * 0.5f, top - lift ) ) return 5;
		if ( Near( mouse, right, bottom ) ) return 6;
		if ( mouse.x >= left && mouse.x <= right && mouse.y >= top && mouse.y <= bottom ) return 4;
		return 0;
	}

	static bool Near( Vector2 mouse, float x, float y ) => MathF.Abs( mouse.x - x ) <= HandleReach && MathF.Abs( mouse.y - y ) <= HandleReach;

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( _drag == 0 || Drawing is null ) return;
		var x = MouseX();
		var y = MouseY();
		if ( _drag == 1 )
		{
			var before = Drawing.Revision;
			if ( Drawing.Extend( _stroke, x, y ) ) Grow( before, _strokeIndex, _stroke.PointCount - 1 );
		}
		else if ( _drag == 2 ) GuideLine( _startX, _startY, x, y );
		else if ( _drag == 3 ) GuideRing( _startX, _startY, Distance( _startX, _startY, x, y ) );
		else if ( _drag == 4 ) Drawing.MoveSelection( x - _lastX, y - _lastY );
		else if ( _drag == 5 )
		{
			var turn = (MathF.Atan2( y - _centreY, x - _centreX ) - MathF.Atan2( _startY - _centreY, _startX - _centreX )) * 180f / MathF.PI;
			turn = PicassoEyeMark.Wrap( turn );
			if ( !e.HasShift ) turn = MathF.Round( turn / 15f ) * 15f;
			if ( turn != _applied ) Drawing.TransformSelection( _centreX, _centreY, turn - _applied, 1f, false );
			_applied = turn;
		}
		else if ( _drag == 6 )
		{
			var from = Distance( _centreX, _centreY, _startX, _startY );
			var scale = Math.Clamp( Distance( _centreX, _centreY, x, y ) / MathF.Max( from, 0.001f ), 0.05f, 20f );
			if ( scale != _applied ) Drawing.TransformSelection( _centreX, _centreY, 0f, scale / _applied, false );
			_applied = scale;
		}
		else if ( _drag == 7 && Distance( _lastX, _lastY, x, y ) > 0.01f && _lasso.Count < MostLassoDots * 2 )
		{
			_lasso.Add( x );
			_lasso.Add( y );
			Dot( _lasso.Count / 2 - 1, x, y );
		}
		else return;
		_lastX = x;
		_lastY = y;
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left || _drag == 0 ) return;
		var drag = _drag;
		_drag = 0;
		var x = MouseX();
		var y = MouseY();
		var before = Drawing.Revision;
		if ( drag == 1 )
		{
			Drawing.EndStroke( _stroke );
			// Thinning moves no point further than a quarter pixel: the picture shown stays right
			if ( _shown == before ) _shown = Drawing.Revision;
			_stroke = null;
		}
		else if ( drag == 2 )
		{
			_guideLine.AddClass( "hidden" );
			if ( Drawing.AddLine( Colour, PenWidth, _startX, _startY, x, y ) is null ) return;
			Grow( before, Drawing.Marks.Count - 1, 0 );
		}
		else if ( drag == 3 )
		{
			_guideRing.AddClass( "hidden" );
			var radius = Distance( _startX, _startY, x, y );
			if ( radius < 0.01f || Drawing.AddCircle( Colour, FilledCircles ? 0f : PenWidth, _startX, _startY, radius ) is null ) return;
			Grow( before, Drawing.Marks.Count - 1, 0 );
		}
		else if ( drag >= 4 && drag <= 6 ) Drawing.Settle();
		else if ( drag == 7 )
		{
			foreach ( var dot in _dots ) dot.AddClass( "hidden" );
			// A press that hardly moved picks what is under it; a loop picks what it goes round
			if ( _lasso.Count < 8 ) Drawing.SelectId( _front.IdAt( _startX, _startY ), e.HasShift );
			else Drawing.SelectLasso( _lasso, e.HasShift );
		}
		_pad.Edited();
	}

	static float Distance( float ax, float ay, float bx, float by ) => MathF.Sqrt( (bx - ax) * (bx - ax) + (by - ay) * (by - ay) );

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		var name = (e.HasCtrl ? "ctrl+" : "") + (e.HasShift ? "shift+" : "") + e.Button.ToLowerInvariant();
		if ( _pad.Key( name ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}

	// A mark grew (index, from point from): painted on the shown picture when it was up to date, else it waits for
	// the next whole painting
	void Grow( int before, int index, int from )
	{
		if ( _shown != before || _back.Busy ) return;
		_front.Add( Drawing, index, from );
		_shown = Drawing.Revision;
		_upload.AddRange( _front.Dirty );
		_front.Dirty.Clear();
	}

	public override void Tick()
	{
		base.Tick();
		if ( Drawing is null ) return;
		if ( _shown != Drawing.Revision && !_back.Busy ) _back.Begin( Drawing, true, false );
		if ( _back.Busy && _back.Work( PaintPerFrame ) )
		{
			var shown = _front;
			_front = _back;
			_back = shown;
			_shown = _front.Revision;
			_upload.Clear();
			_uploadRow = 0;
		}
		Upload();
		Frame();
	}

	// Copies a frame's share of what changed into the bitmap and sends it to the texture
	void Upload()
	{
		var budget = UploadPerFrame;
		var any = false;
		while ( _uploadRow < Size && budget > 0 )
		{
			CopyRect( 0, _uploadRow, Size - 1, _uploadRow );
			_uploadRow++;
			budget -= Size;
			any = true;
		}
		while ( _upload.Count >= 4 && budget > 0 )
		{
			var left = _upload[0];
			var top = _upload[1];
			var right = _upload[2];
			var bottom = _upload[3];
			_upload.RemoveRange( 0, 4 );
			CopyRect( left, top, right, bottom );
			budget -= (right - left + 1) * (bottom - top + 1);
			any = true;
		}
		if ( any ) _texture.Update( _bitmap );
	}

	void CopyRect( int left, int top, int right, int bottom )
	{
		var rgba = _front.Rgba;
		for ( int y = top; y <= bottom; y++ )
			for ( int x = left; x <= right; x++ )
			{
				var o = (y * Size + x) * 4;
				_bitmap.SetPixel( x, y, new Color( rgba[o] * InvByte, rgba[o + 1] * InvByte, rgba[o + 2] * InvByte, rgba[o + 3] * InvByte ) );
			}
	}

	// The selection's frame and handles, placed when the drawing or the selection changed
	void Frame()
	{
		if ( _framedRevision == Drawing.Revision && _framedPicks == Drawing.Picks ) return;
		_framedRevision = Drawing.Revision;
		_framedPicks = Drawing.Picks;
		var any = Drawing.SelectionBox( _box );
		_frame.SetClass( "hidden", !any );
		if ( !any ) return;
		_frame.Style.Left = Sandbox.UI.Length.Percent( (_box[0] + 1f) * 50f );
		_frame.Style.Top = Sandbox.UI.Length.Percent( (1f - _box[3]) * 50f );
		_frame.Style.Width = Sandbox.UI.Length.Percent( (_box[2] - _box[0]) * 50f );
		_frame.Style.Height = Sandbox.UI.Length.Percent( (_box[3] - _box[1]) * 50f );
	}

	void GuideLine( float x0, float y0, float x1, float y1 )
	{
		_guideLine.RemoveClass( "hidden" );
		var length = Distance( x0, y0, x1, y1 ) * ScreenPerRadius * ScaleFromScreen;
		var angle = -MathF.Atan2( y1 - y0, x1 - x0 ) * 180f / MathF.PI;
		_guideLine.Style.Left = Sandbox.UI.Length.Percent( (x0 + 1f) * 50f );
		_guideLine.Style.Top = Sandbox.UI.Length.Percent( (1f - y0) * 50f );
		_guideLine.Style.Width = Sandbox.UI.Length.Pixels( length );
		_guideLine.Style.Set( "transform", "rotate( " + (int)MathF.Round( angle ) + "deg )" );
	}

	void GuideRing( float x, float y, float radius )
	{
		_guideRing.RemoveClass( "hidden" );
		_guideRing.Style.Left = Sandbox.UI.Length.Percent( (x - radius + 1f) * 50f );
		_guideRing.Style.Top = Sandbox.UI.Length.Percent( (1f - y - radius) * 50f );
		_guideRing.Style.Width = Sandbox.UI.Length.Percent( radius * 100f );
		_guideRing.Style.Height = Sandbox.UI.Length.Percent( radius * 100f );
	}

	// The lasso's path as dots, kept for the next lasso
	void Dot( int index, float x, float y )
	{
		while ( _dots.Count <= index ) _dots.Add( _overlay.AddChild<Sandbox.UI.Panel>( "ed-dot" ) );
		var dot = _dots[index];
		dot.RemoveClass( "hidden" );
		dot.Style.Left = Sandbox.UI.Length.Percent( (x + 1f) * 50f );
		dot.Style.Top = Sandbox.UI.Length.Percent( (1f - y) * 50f );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_texture?.Dispose();
		_bitmap?.Dispose();
	}
}
