/// <summary>
/// Where a floating window (<see cref="PicassoWindow"/>) stands, in the UI's units, and the rules that keep it there:
/// at least its least size (the screen, when that is smaller), at most the screen, always whole on screen. Moved by its
/// title bar and, when resizable, sized from its edges and corners, both measured from where the drag started;
/// maximised (the free area) and restored to where it was; minimised to its title bar where it stands. A window that
/// isn't resizable keeps its start size. Kept on this machine as it is (the window saves it as JSON), so it opens where
/// it was left, fitted to the screen it opens on. The same rules as the code editor's <c>PicassoCodeEditorFrame</c>,
/// for every other window.
/// The screen's left side can be kept clear (<see cref="KeepClearLeft"/>: the menu's back arrow, wordmark and section
/// rail) for the first placement and for maximised only: a window you drag or size may cover it (windows draw above the
/// rail), and a place you left it in stays.
/// </summary>
public sealed class PicassoWindowFrame
{
	/// <summary>The gap between a new window and the screen's right edge (UI units).</summary>
	public const float StartRightGap = 24f;

	public float Left { get; set; }
	public float Top { get; set; }
	public float Width { get; set; }
	public float Height { get; set; }

	/// <summary>Over the free area (the place it restores to is kept).</summary>
	public bool Maximised { get; set; }

	/// <summary>Folded to its title bar where it stands (its place and size are kept).</summary>
	public bool Minimised { get; set; }

	/// <summary>Whether it was ever placed (a new frame is placed the first time it is fitted).</summary>
	public bool Placed { get; set; }

	// What the window allows (set by its owner on every opening, never saved)
	float _leastWidth = 320f;
	float _leastHeight = 240f;
	float _startWidth = 640f;
	float _startHeight = 480f;
	bool _resizable = true;
	// The screen's left side kept clear (UI units from its left edge; set by its owner, never saved)
	float _clearLeft;

	// Where it stood when the drag started
	float _grabLeft;
	float _grabTop;
	float _grabWidth;
	float _grabHeight;

	/// <summary>
	/// What the window allows: its least size, the size it starts at (and keeps, when it isn't
	/// <paramref name="resizable"/>), all in UI units.
	/// </summary>
	public void Setup( float leastWidth, float leastHeight, float startWidth, float startHeight, bool resizable )
	{
		_leastWidth = leastWidth;
		_leastHeight = leastHeight;
		_startWidth = MathF.Max( startWidth, leastWidth );
		_startHeight = MathF.Max( startHeight, leastHeight );
		_resizable = resizable;
		if ( !resizable ) Maximised = false;
	}

	/// <summary>Keeps the screen's first <paramref name="left"/> UI units clear (0: none) for the first placement and maximised.</summary>
	public void KeepClearLeft( float left )
	{
		_clearLeft = IsNumber( left ) ? MathF.Max( left, 0f ) : 0f;
	}

	/// <summary>
	/// Where the free area starts on a screen <paramref name="screenWidth"/> wide: the clear side's edge, moved left only
	/// as far as needed for the least width to fit.
	/// </summary>
	public float AreaLeft( float screenWidth ) => Hold( _clearLeft, 0f, MathF.Max( screenWidth - MathF.Min( _leastWidth, screenWidth ), 0f ) );

	/// <summary>Whether its edges and corners size it (and it maximises).</summary>
	public bool IsResizable() => _resizable;

	/// <summary>
	/// The first placement on a screen this big: its start size (no wider than the free area), right of the middle,
	/// clear of the right edge and of the clear left side, centred up and down.
	/// </summary>
	public void PlaceFirst( float screenWidth, float screenHeight )
	{
		var area = AreaLeft( screenWidth );
		Width = MathF.Min( _startWidth, screenWidth - area );
		Height = _startHeight;
		Left = MathF.Max( screenWidth - Width - StartRightGap, area );
		Top = (screenHeight - Height) * 0.5f;
		Maximised = false;
		Minimised = false;
		Placed = true;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>
	/// Where it opens on a screen this big: the remembered place when it is whole on the screen (a place you dragged it
	/// to stays, over the rail too), else the first placement, centred up and down. A maximised window stays maximised.
	/// </summary>
	public void Restore( float screenWidth, float screenHeight )
	{
		if ( screenWidth <= 0f || screenHeight <= 0f ) return;
		if ( Placed && !Maximised && !Whole( screenWidth, screenHeight ) ) Placed = false;
		Fit( screenWidth, screenHeight );
	}

	// Whole on the screen at no less than its least size (a unit of slack for rounding)
	bool Whole( float screenWidth, float screenHeight )
	{
		if ( !IsNumber( Left ) || !IsNumber( Top ) || !IsNumber( Width ) || !IsNumber( Height ) ) return false;
		if ( Width < MathF.Min( _leastWidth, screenWidth ) - 1f || Height < MathF.Min( _leastHeight, screenHeight ) - 1f ) return false;
		return Left >= -1f && Top >= -1f && Left + Width <= screenWidth + 1f && Top + Height <= screenHeight + 1f;
	}

	/// <summary>Held to the screen: no smaller than the least (or the screen), no bigger than the screen, whole on it.</summary>
	public void Fit( float screenWidth, float screenHeight )
	{
		if ( screenWidth <= 0f || screenHeight <= 0f ) return;
		if ( !Placed || !IsNumber( Left ) || !IsNumber( Top ) || !IsNumber( Width ) || !IsNumber( Height ) )
		{
			PlaceFirst( screenWidth, screenHeight );
			return;
		}

		if ( !_resizable )
		{
			Width = _startWidth;
			Height = _startHeight;
		}
		Width = Hold( Width, MathF.Min( _leastWidth, screenWidth ), screenWidth );
		Height = Hold( Height, MathF.Min( _leastHeight, screenHeight ), screenHeight );
		Left = Hold( Left, 0f, screenWidth - Width );
		Top = Hold( Top, 0f, screenHeight - Height );
	}

	/// <summary>A drag starts: moves and sizes are measured from here.</summary>
	public void Grab()
	{
		_grabLeft = Left;
		_grabTop = Top;
		_grabWidth = Width;
		_grabHeight = Height;
	}

	/// <summary>Moved by (<paramref name="dx"/>, <paramref name="dy"/>) since the grab, whole on screen; not while maximised.</summary>
	public void MoveBy( float dx, float dy, float screenWidth, float screenHeight )
	{
		if ( Maximised ) return;
		Left = _grabLeft + dx;
		Top = _grabTop + dy;
		Width = _grabWidth;
		Height = _grabHeight;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>
	/// Sized by (<paramref name="dx"/>, <paramref name="dy"/>) since the grab from an edge or corner: <paramref name="sideways"/>
	/// -1 the left edge, 1 the right, 0 neither; <paramref name="upwards"/> -1 the top, 1 the bottom, 0 neither. The other
	/// edges stay; it stops at the least size and at the screen's edges. Not while maximised or minimised, nor when not
	/// resizable.
	/// </summary>
	public void SizeBy( float dx, float dy, int sideways, int upwards, float screenWidth, float screenHeight )
	{
		if ( Maximised || Minimised || !_resizable ) return;
		var leastWidth = MathF.Min( _leastWidth, screenWidth );
		var leastHeight = MathF.Min( _leastHeight, screenHeight );
		var left = _grabLeft;
		var top = _grabTop;
		var right = _grabLeft + _grabWidth;
		var bottom = _grabTop + _grabHeight;
		if ( sideways > 0 ) right = Hold( right + dx, left + leastWidth, screenWidth );
		else if ( sideways < 0 ) left = Hold( left + dx, 0f, right - leastWidth );
		if ( upwards > 0 ) bottom = Hold( bottom + dy, top + leastHeight, screenHeight );
		else if ( upwards < 0 ) top = Hold( top + dy, 0f, bottom - leastHeight );
		Left = left;
		Top = top;
		Width = right - left;
		Height = bottom - top;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>
	/// Maximised (over the free area: <see cref="AreaLeft"/> to the right edge), or back to where it was; a window that
	/// isn't resizable stays as it is. A minimised window opens maximised.
	/// </summary>
	public void ToggleMaximised()
	{
		if ( !_resizable ) return;
		if ( Minimised )
		{
			Minimised = false;
			Maximised = true;
			return;
		}
		Maximised = !Maximised;
	}

	/// <summary>Folded to its title bar where it stands (a maximised window folds at its own place), or open again.</summary>
	public void ToggleMinimised()
	{
		Minimised = !Minimised;
		if ( Minimised ) Maximised = false;
	}

	/// <summary>
	/// The middle of the wider free side beside it (left of it or right of it, from <paramref name="from"/> to the screen's
	/// <paramref name="screenWidth"/>, same units), where your character should stand; the free area's middle when it is
	/// maximised, the screen's when it is minimised or leaves no room.
	/// </summary>
	public float FreeMiddle( float from, float screenWidth )
	{
		if ( Maximised ) return (AreaLeft( screenWidth ) + screenWidth) * 0.5f;
		if ( Minimised ) return screenWidth * 0.5f;
		var leftRoom = Left - from;
		var rightRoom = screenWidth - (Left + Width);
		if ( leftRoom <= 0f && rightRoom <= 0f ) return screenWidth * 0.5f;
		return leftRoom >= rightRoom ? from + leftRoom * 0.5f : Left + Width + rightRoom * 0.5f;
	}

	/// <summary>
	/// How wide the side <see cref="FreeMiddle"/> picks is (same units): what your character has to stand in; the free
	/// area when it is maximised, the whole screen when it is minimised or leaves no room.
	/// </summary>
	public float FreeRoom( float from, float screenWidth )
	{
		if ( Maximised ) return screenWidth - AreaLeft( screenWidth );
		if ( Minimised ) return screenWidth;
		var leftRoom = Left - from;
		var rightRoom = screenWidth - (Left + Width);
		if ( leftRoom <= 0f && rightRoom <= 0f ) return screenWidth;
		return MathF.Max( leftRoom, rightRoom );
	}

	static bool IsNumber( float value ) => !float.IsNaN( value ) && !float.IsInfinity( value );

	// Held between least and most; the least wins when they cross
	static float Hold( float value, float least, float most ) => MathF.Max( least, MathF.Min( value, most ) );
}
