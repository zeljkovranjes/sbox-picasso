/// <summary>
/// Engine-free checks of <see cref="PicassoCodeEditorFrame"/>, the code editor window's place: the first placement,
/// moving and sizing from every edge and corner held to the least size and the screen, maximising, a saved place
/// fitted to a smaller screen, and where the character stands beside it. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCodeEditorFrameTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		float w = 1920f;
		float h = 1080f;

		// First placement: 55% wide, right of the middle, clear of the right edge, whole on screen
		var frame = new PicassoCodeEditorFrame();
		frame.Fit( w, h );
		Near( failures, "first width", frame.Width, w * PicassoCodeEditorFrame.StartWidthShare );
		Near( failures, "first right gap", w - (frame.Left + frame.Width), PicassoCodeEditorFrame.StartRightGap );
		if ( frame.Left + frame.Width * 0.5f <= w * 0.5f ) failures.Add( "Frame: the first place isn't right of the middle" );
		OnScreen( failures, "first", frame, w, h );

		// Moving: by the drag since the grab, never off screen
		frame.Grab();
		frame.MoveBy( -300f, 50f, w, h );
		var left = frame.Left;
		frame.MoveBy( -600f, 100f, w, h );
		Near( failures, "moved twice from one grab", frame.Left, left - 300f );
		frame.MoveBy( -5000f, -5000f, w, h );
		Near( failures, "moved off the left", frame.Left, 0f );
		Near( failures, "moved off the top", frame.Top, 0f );
		frame.Grab();
		frame.MoveBy( 9000f, 9000f, w, h );
		Near( failures, "moved off the right", frame.Left + frame.Width, w );
		Near( failures, "moved off the bottom", frame.Top + frame.Height, h );

		// Sizing from each edge and corner: the other edges stay, the least size and the screen hold it
		frame = Placed( 400f, 200f, 800f, 600f );
		frame.Grab();
		frame.SizeBy( 100f, 50f, 1, 1, w, h );
		Box( failures, "bottom-right", frame, 400f, 200f, 900f, 650f );
		frame.Grab();
		frame.SizeBy( -2000f, -2000f, 1, 1, w, h );
		Box( failures, "bottom-right smallest", frame, 400f, 200f, PicassoCodeEditorFrame.LeastWidth, PicassoCodeEditorFrame.LeastHeight );
		frame = Placed( 400f, 200f, 800f, 600f );
		frame.Grab();
		frame.SizeBy( -100f, -50f, -1, -1, w, h );
		Box( failures, "top-left", frame, 300f, 150f, 900f, 650f );
		frame.Grab();
		frame.SizeBy( 2000f, 2000f, -1, -1, w, h );
		Box( failures, "top-left smallest", frame, 1200f - PicassoCodeEditorFrame.LeastWidth, 800f - PicassoCodeEditorFrame.LeastHeight, PicassoCodeEditorFrame.LeastWidth, PicassoCodeEditorFrame.LeastHeight );
		frame = Placed( 400f, 200f, 800f, 600f );
		frame.Grab();
		frame.SizeBy( -9000f, 0f, -1, 0, w, h );
		Box( failures, "left edge to the screen", frame, 0f, 200f, 1200f, 600f );
		frame.Grab();
		frame.SizeBy( 9000f, 9000f, 1, 1, w, h );
		Box( failures, "right edge to the screen", frame, 0f, 200f, w, h - 200f );
		frame = Placed( 400f, 200f, 800f, 600f );
		frame.Grab();
		frame.SizeBy( 300f, 300f, 0, -1, w, h );
		Box( failures, "top edge held at the least height", frame, 400f, 800f - PicassoCodeEditorFrame.LeastHeight, 800f, PicassoCodeEditorFrame.LeastHeight );

		// Maximised: no moving or sizing, the place kept for the restore
		frame = Placed( 400f, 200f, 800f, 600f );
		frame.ToggleMaximised();
		frame.Grab();
		frame.MoveBy( 100f, 100f, w, h );
		frame.SizeBy( 100f, 100f, 1, 1, w, h );
		if ( !frame.Maximised ) failures.Add( "Frame: not maximised" );
		Box( failures, "kept while maximised", frame, 400f, 200f, 800f, 600f );
		frame.ToggleMaximised();
		if ( frame.Maximised ) failures.Add( "Frame: not restored" );

		// A place saved on a big screen opens whole on a small one
		frame = Placed( 2000f, 1200f, 1600f, 1000f );
		frame.Fit( 1280f, 720f );
		OnScreen( failures, "fitted to 1280x720", frame, 1280f, 720f );
		frame.Fit( 400f, 300f );
		Box( failures, "a screen under the least size", frame, 0f, 0f, 400f, 300f );

		// A broken saved place is placed again
		frame = Placed( float.NaN, 0f, 800f, 600f );
		frame.Fit( w, h );
		OnScreen( failures, "placed again", frame, w, h );

		// The character stands in the wider free side
		frame = Placed( 1000f, 100f, 800f, 800f );
		Near( failures, "free side on the left", frame.FreeMiddle( 128f, w ), 128f + (1000f - 128f) * 0.5f );
		frame = Placed( 100f, 100f, 800f, 800f );
		Near( failures, "free side on the right", frame.FreeMiddle( 128f, w ), 900f + (w - 900f) * 0.5f );
		frame.ToggleMaximised();
		Near( failures, "maximised middle", frame.FreeMiddle( 128f, w ), w * 0.5f );

		// The menu's left side kept clear: the first place, drags, sizes, a remembered place and maximised stay right of it
		var clear = new PicassoCodeEditorFrame();
		clear.KeepClearLeft( 300f );
		clear.Fit( w, h );
		if ( clear.Left < 300f ) failures.Add( "Frame: first place over the clear side (" + clear.Left + ")" );
		OnScreen( failures, "first beside the clear side", clear, w, h );
		clear.Grab();
		clear.MoveBy( -9000f, 0f, w, h );
		Near( failures, "dragged left stops at the clear side", clear.Left, 300f );
		clear = Placed( 400f, 100f, 800f, 600f );
		clear.KeepClearLeft( 300f );
		clear.Grab();
		clear.SizeBy( -9000f, 0f, -1, 0, w, h );
		Near( failures, "sized left stops at the clear side", clear.Left, 300f );
		clear = Placed( 0f, 0f, w, 900f );
		clear.KeepClearLeft( 300f );
		clear.Fit( w, h );
		Near( failures, "remembered place moved clear", clear.Left, 300f );
		Near( failures, "remembered place narrowed to the free area", clear.Width, w - 300f );
		clear.ToggleMaximised();
		Near( failures, "maximised starts at the clear side", clear.AreaLeft( w ), 300f );
		Near( failures, "maximised middle of the free area", clear.FreeMiddle( 128f, w ), (300f + w) * 0.5f );
		// Too narrow beside the clear side: the least width wins
		var narrow = new PicassoCodeEditorFrame();
		narrow.KeepClearLeft( 900f );
		narrow.Fit( 1280f, 720f );
		Near( failures, "narrow screen keeps the least width", narrow.Width, PicassoCodeEditorFrame.LeastWidth );
		Near( failures, "narrow screen right edge", narrow.Left + narrow.Width, 1280f );
		return failures;
	}

	static PicassoCodeEditorFrame Placed( float left, float top, float width, float height )
	{
		var frame = new PicassoCodeEditorFrame();
		frame.Left = left;
		frame.Top = top;
		frame.Width = width;
		frame.Height = height;
		frame.Placed = true;
		return frame;
	}

	static void Near( List<string> failures, string what, float got, float want )
	{
		if ( MathF.Abs( got - want ) > 0.01f ) failures.Add( $"Frame: {what}: {got} (want {want})" );
	}

	static void Box( List<string> failures, string what, PicassoCodeEditorFrame frame, float left, float top, float width, float height )
	{
		Near( failures, what + " left", frame.Left, left );
		Near( failures, what + " top", frame.Top, top );
		Near( failures, what + " width", frame.Width, width );
		Near( failures, what + " height", frame.Height, height );
	}

	static void OnScreen( List<string> failures, string what, PicassoCodeEditorFrame frame, float w, float h )
	{
		if ( frame.Left < 0f || frame.Top < 0f || frame.Left + frame.Width > w + 0.01f || frame.Top + frame.Height > h + 0.01f )
			failures.Add( $"Frame: {what}: off screen ({frame.Left}, {frame.Top}, {frame.Width} x {frame.Height})" );
		if ( frame.Width < MathF.Min( PicassoCodeEditorFrame.LeastWidth, w ) - 0.01f || frame.Height < MathF.Min( PicassoCodeEditorFrame.LeastHeight, h ) - 0.01f )
			failures.Add( $"Frame: {what}: under the least size ({frame.Width} x {frame.Height})" );
	}
}
