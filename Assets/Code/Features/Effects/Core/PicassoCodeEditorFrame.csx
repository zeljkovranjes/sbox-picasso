/// <summary>
/// Where the code editor's floating window stands, in the UI's units, and the rules that keep it there: at least
/// <see cref="LeastWidth"/> × <see cref="LeastHeight"/> (the screen, when that is smaller), at most the screen, always
/// whole on screen. Moved by its title bar and sized from its edges and corners, both measured from where the drag
/// started; maximised (the whole screen) and restored to where it was. Kept on this machine as it is (the editor saves
/// it in <c>picasso/code-window.json</c>), so it opens where it was left, fitted to the screen it opens on. The screen's
/// left side can be kept clear (<see cref="KeepClearLeft"/>: the menu's back arrow, wordmark and section rail), as
/// <see cref="PicassoWindowFrame"/> does: it never stands, sizes or maximises over it, a remembered place included.
/// </summary>
public sealed class PicassoCodeEditorFrame
{
	/// <summary>The least it can be sized to (UI units).</summary>
	public const float LeastWidth = 520f;
	public const float LeastHeight = 340f;

	/// <summary>The first time: this share of the screen wide and high, right of the middle, this far from the right edge.</summary>
	public const float StartWidthShare = 0.55f;
	public const float StartHeightShare = 0.78f;
	public const float StartRightGap = 64f;

	public float Left { get; set; }
	public float Top { get; set; }
	public float Width { get; set; }
	public float Height { get; set; }

	/// <summary>Over the whole screen (the place it restores to is kept).</summary>
	public bool Maximised { get; set; }

	/// <summary>Whether it was ever placed (a new frame is placed the first time it is fitted).</summary>
	public bool Placed { get; set; }

	/// <summary>Whether the reference pane was open beside the code (it opens so next time).</summary>
	public bool ReferenceOpen { get; set; }

	// Where it stood when the drag started
	float _grabLeft;
	float _grabTop;
	float _grabWidth;
	float _grabHeight;
	// The screen's left side kept clear (UI units from its left edge; set by the editor, never saved)
	float _clearLeft;

	/// <summary>The code's text size (UI px) the editor's zoom picked; 0 for the usual size.</summary>
	public float CodeSize { get; set; }

	/// <summary>Keeps the screen's first <paramref name="left"/> UI units clear (0: none); the next <see cref="Fit"/> moves it out.</summary>
	public void KeepClearLeft( float left )
	{
		_clearLeft = IsNumber( left ) ? MathF.Max( left, 0f ) : 0f;
	}

	/// <summary>
	/// Where the free area starts on a screen <paramref name="screenWidth"/> wide: the clear side's edge, moved left only
	/// as far as needed for the least width to fit.
	/// </summary>
	public float AreaLeft( float screenWidth ) => Hold( _clearLeft, 0f, MathF.Max( screenWidth - MathF.Min( LeastWidth, screenWidth ), 0f ) );

	/// <summary>The first placement on a screen this big: 55% wide (no wider than the free area), 78% high, right of the middle, clear of the right edge.</summary>
	public void PlaceFirst( float screenWidth, float screenHeight )
	{
		Width = MathF.Min( screenWidth * StartWidthShare, screenWidth - AreaLeft( screenWidth ) );
		Height = screenHeight * StartHeightShare;
		Left = screenWidth - Width - StartRightGap;
		Top = (screenHeight - Height) * 0.5f;
		Maximised = false;
		Placed = true;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>Held to the screen: no smaller than the least (or the screen), no bigger than the free area, whole in it.</summary>
	public void Fit( float screenWidth, float screenHeight )
	{
		if ( screenWidth <= 0f || screenHeight <= 0f ) return;
		if ( !Placed || !IsNumber( Left ) || !IsNumber( Top ) || !IsNumber( Width ) || !IsNumber( Height ) )
		{
			PlaceFirst( screenWidth, screenHeight );
			return;
		}

		var area = AreaLeft( screenWidth );
		Width = Hold( Width, MathF.Min( LeastWidth, screenWidth ), screenWidth - area );
		Height = Hold( Height, MathF.Min( LeastHeight, screenHeight ), screenHeight );
		Left = Hold( Left, area, screenWidth - Width );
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
	/// edges stay; it stops at the least size and at the screen's edges. Not while maximised.
	/// </summary>
	public void SizeBy( float dx, float dy, int sideways, int upwards, float screenWidth, float screenHeight )
	{
		if ( Maximised ) return;
		var leastWidth = MathF.Min( LeastWidth, screenWidth );
		var leastHeight = MathF.Min( LeastHeight, screenHeight );
		var area = AreaLeft( screenWidth );
		var left = _grabLeft;
		var top = _grabTop;
		var right = _grabLeft + _grabWidth;
		var bottom = _grabTop + _grabHeight;
		if ( sideways > 0 ) right = Hold( right + dx, left + leastWidth, screenWidth );
		else if ( sideways < 0 ) left = Hold( left + dx, area, right - leastWidth );
		if ( upwards > 0 ) bottom = Hold( bottom + dy, top + leastHeight, screenHeight );
		else if ( upwards < 0 ) top = Hold( top + dy, 0f, bottom - leastHeight );
		Left = left;
		Top = top;
		Width = right - left;
		Height = bottom - top;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>Maximised (over the free area: <see cref="AreaLeft"/> to the right edge), or back to where it was.</summary>
	public void ToggleMaximised() => Maximised = !Maximised;

	/// <summary>
	/// The middle of the wider free side beside it (left of it or right of it, from <paramref name="from"/> to the screen's
	/// <paramref name="screenWidth"/>, same units), where your character should stand; the screen's middle when it is
	/// maximised or leaves no room.
	/// </summary>
	public float FreeMiddle( float from, float screenWidth )
	{
		if ( Maximised ) return (AreaLeft( screenWidth ) + screenWidth) * 0.5f;
		var leftRoom = Left - from;
		var rightRoom = screenWidth - (Left + Width);
		if ( leftRoom <= 0f && rightRoom <= 0f ) return screenWidth * 0.5f;
		return leftRoom >= rightRoom ? from + leftRoom * 0.5f : Left + Width + rightRoom * 0.5f;
	}

	static bool IsNumber( float value ) => !float.IsNaN( value ) && !float.IsInfinity( value );

	// Held between least and most; the least wins when they cross
	static float Hold( float value, float least, float most ) => MathF.Max( least, MathF.Min( value, most ) );
}
