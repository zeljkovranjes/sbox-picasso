/// <summary>
/// Where a popup goes when something on screen must stay visible (the part being coloured, the picked cosmetic, your
/// character while you paint): engine-free maths over screen pixels. Rectangles are four floats: left, top, right,
/// bottom.
/// Places tried, each kept on screen: below the control that opened it, above it, beside what must stay visible on
/// the control's side (beside the panel, away from the body), on its other side, beside the control right and left,
/// then below and above what must stay visible. The first that covers none of it (nor the control) wins; when every
/// place covers some (a screen too small), the one covering least, then the one covering the control least.
/// </summary>
public sealed class PicassoClearPlace
{
	/// <summary>
	/// The popup's top left corner and the place it took: (x, y, place), in screen pixels.
	/// </summary>
	/// <param name="screen">The screen.</param>
	/// <param name="anchor">The control that opened it.</param>
	/// <param name="avoid">What must stay visible; no width or height: nothing.</param>
	/// <param name="width">The popup's width.</param>
	/// <param name="height">The popup's height.</param>
	/// <param name="gap">The gap kept to the anchor, to what stays visible and to the screen's edges.</param>
	/// <param name="kept">The place it took last time (-1: none), kept while it still covers nothing, so the popup
	/// doesn't hop between places as the camera moves.</param>
	public float[] Place( float[] screen, float[] anchor, float[] avoid, float width, float height, float gap, int kept )
	{
		var candidates = new List<float>();
		// Below the anchor, then above it (a popover's own places)
		candidates.Add( anchor[0] );
		candidates.Add( anchor[3] + gap );
		candidates.Add( anchor[0] );
		candidates.Add( anchor[1] - gap - height );

		var hasAvoid = avoid[2] - avoid[0] > 0f && avoid[3] - avoid[1] > 0f;
		if ( hasAvoid )
		{
			var middleY = (anchor[1] + anchor[3]) * 0.5f - height * 0.5f;
			var rightOf = MathF.Max( avoid[2], anchor[2] ) + gap;
			var leftOf = MathF.Min( avoid[0], anchor[0] ) - gap - width;
			// Beside what stays visible on the anchor's side (beside the panel, away from the body), then the other;
			// level with the anchor, else over it or under it (a dock along the bottom stays uncovered)
			var anchorRight = (anchor[0] + anchor[2]) * 0.5f >= (avoid[0] + avoid[2]) * 0.5f;
			var near = anchorRight ? rightOf : leftOf;
			var far = anchorRight ? avoid[0] - gap - width : avoid[2] + gap;
			candidates.Add( near );
			candidates.Add( middleY );
			candidates.Add( near );
			candidates.Add( anchor[1] - gap - height );
			candidates.Add( near );
			candidates.Add( anchor[3] + gap );
			candidates.Add( far );
			candidates.Add( middleY );
			candidates.Add( far );
			candidates.Add( anchor[1] - gap - height );
			candidates.Add( far );
			candidates.Add( anchor[3] + gap );
			candidates.Add( anchor[2] + gap );
			candidates.Add( anchor[1] );
			candidates.Add( anchor[0] - gap - width );
			candidates.Add( anchor[1] );
			var middleX = (avoid[0] + avoid[2]) * 0.5f - width * 0.5f;
			candidates.Add( middleX );
			candidates.Add( avoid[3] + gap );
			candidates.Add( middleX );
			candidates.Add( avoid[1] - gap - height );
		}

		// The place taken last time, while it is still clear
		var count = candidates.Count / 2;
		if ( kept >= 0 && kept < count )
		{
			var keptAt = At( candidates, kept, screen, width, height, gap );
			if ( (!hasAvoid || Overlap( keptAt[0], keptAt[1], width, height, avoid ) <= 0f ) && Overlap( keptAt[0], keptAt[1], width, height, anchor ) <= 0f )
				return new float[] { keptAt[0], keptAt[1], kept };
		}

		var best = new float[] { 0f, 0f, 0f };
		var bestCover = float.MaxValue;
		var bestAnchor = float.MaxValue;
		for ( int i = 0; i < count; i++ )
		{
			var at = At( candidates, i, screen, width, height, gap );
			var cover = hasAvoid ? Overlap( at[0], at[1], width, height, avoid ) : 0f;
			var onAnchor = Overlap( at[0], at[1], width, height, anchor );
			if ( cover < bestCover - 0.5f || (MathF.Abs( cover - bestCover ) <= 0.5f && onAnchor < bestAnchor - 0.5f) )
			{
				best[0] = at[0];
				best[1] = at[1];
				best[2] = i;
				bestCover = cover;
				bestAnchor = onAnchor;
			}
			if ( bestCover <= 0f && bestAnchor <= 0f ) break;
		}
		return best;
	}

	/// <summary>The area two rectangles share (a popup at x, y of width × height and a rectangle).</summary>
	public float Overlap( float x, float y, float width, float height, float[] rect )
	{
		var across = MathF.Min( x + width, rect[2] ) - MathF.Max( x, rect[0] );
		var down = MathF.Min( y + height, rect[3] ) - MathF.Max( y, rect[1] );
		return across > 0f && down > 0f ? across * down : 0f;
	}

	// Place i, kept on screen (at the screen's left/top when the popup is bigger than the room)
	float[] At( List<float> candidates, int i, float[] screen, float width, float height, float gap )
	{
		var x = MathF.Max( screen[0] + gap, MathF.Min( candidates[i * 2], screen[2] - gap - width ) );
		var y = MathF.Max( screen[1] + gap, MathF.Min( candidates[i * 2 + 1], screen[3] - gap - height ) );
		return new float[] { x, y };
	}
}
