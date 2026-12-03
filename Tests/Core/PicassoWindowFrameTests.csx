/// <summary>
/// Engine-free checks of <see cref="PicassoWindowFrame"/>, a floating window's place: the first placement at its start
/// size, moving held to the screen, sizing held to the least size, a window that isn't resizable keeping its size and
/// never maximising, a saved place fitted to a smaller screen, and where the character stands beside it.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoWindowFrameTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		float w = 1920f;
		float h = 1080f;

		// First placement: the start size, clear of the right edge, centred up and down
		var frame = new PicassoWindowFrame();
		frame.Setup( 720f, 480f, 1040f, 760f, true );
		frame.Fit( w, h );
		Near( failures, "first width", frame.Width, 1040f );
		Near( failures, "first height", frame.Height, 760f );
		Near( failures, "first right gap", w - (frame.Left + frame.Width), PicassoWindowFrame.StartRightGap );
		Near( failures, "first top", frame.Top, (h - 760f) * 0.5f );

		// Moving from one grab, never off screen
		frame.Grab();
		frame.MoveBy( -300f, 50f, w, h );
		var left = frame.Left;
		frame.MoveBy( -600f, 100f, w, h );
		Near( failures, "moved twice from one grab", frame.Left, left - 300f );
		frame.MoveBy( -9000f, -9000f, w, h );
		Near( failures, "moved off the top-left", frame.Left + frame.Top, 0f );
		frame.Grab();
		frame.MoveBy( 9000f, 9000f, w, h );
		Near( failures, "moved off the right", frame.Left + frame.Width, w );
		Near( failures, "moved off the bottom", frame.Top + frame.Height, h );

		// Sizing: the other edges stay, the least size holds
		frame.Grab();
		frame.SizeBy( 9000f, 9000f, -1, -1, w, h );
		Near( failures, "least width", frame.Width, 720f );
		Near( failures, "least height", frame.Height, 480f );
		Near( failures, "right edge stays", frame.Left + frame.Width, w );

		// Maximised and back; moving and sizing wait meanwhile
		frame.ToggleMaximised();
		if ( !frame.Maximised ) failures.Add( "WindowFrame: a resizable window didn't maximise" );
		frame.Grab();
		frame.MoveBy( -100f, -100f, w, h );
		Near( failures, "not moved while maximised", frame.Left + frame.Width, w );
		frame.ToggleMaximised();

		// A smaller screen fits a saved place
		frame.Fit( 1280f, 720f );
		if ( frame.Left < 0f || frame.Top < 0f || frame.Left + frame.Width > 1280f || frame.Top + frame.Height > 720f )
			failures.Add( "WindowFrame: not whole on a 1280×720 screen" );

		// Opening: a dragged place that is whole on the screen stays; one that isn't opens centred up and down
		var kept = new PicassoWindowFrame();
		kept.Setup( 760f, 520f, 1120f, 800f, true );
		kept.KeepClearLeft( 200f );
		kept.Placed = true;
		kept.Left = 400f;
		kept.Top = 30f;
		kept.Width = 900f;
		kept.Height = 600f;
		kept.Restore( w, h );
		Near( failures, "kept place left", kept.Left, 400f );
		Near( failures, "kept place top", kept.Top, 30f );
		kept.Left = 1500f;
		kept.Top = 700f;
		kept.Restore( w, h );
		Near( failures, "off screen recentred top", kept.Top, (h - 800f) * 0.5f );
		Near( failures, "off screen recentred height", kept.Height, 800f );
		// A whole place at the top stays (one you dragged there); a window never placed opens centred, clear of the left
		kept.Placed = true;
		kept.Left = 233f;
		kept.Top = 0f;
		kept.Width = 1120f;
		kept.Height = 717f;
		kept.Restore( 1966f, 1080f );
		Near( failures, "top place kept when whole", kept.Top, 0f );
		kept.Placed = false;
		kept.Restore( 1966f, 1080f );
		Near( failures, "first open centred", kept.Top, (1080f - 800f) * 0.5f );
		if ( kept.Left < 200f ) failures.Add( "WindowFrame: first open over the clear left side" );

		// Not resizable: keeps its size, its edges do nothing, no maximise
		var fixedFrame = new PicassoWindowFrame();
		fixedFrame.Setup( 480f, 360f, 480f, 360f, false );
		fixedFrame.Fit( w, h );
		fixedFrame.Grab();
		fixedFrame.SizeBy( 200f, 200f, 1, 1, w, h );
		Near( failures, "fixed width", fixedFrame.Width, 480f );
		Near( failures, "fixed height", fixedFrame.Height, 360f );
		fixedFrame.ToggleMaximised();
		if ( fixedFrame.Maximised ) failures.Add( "WindowFrame: a fixed window maximised" );
		fixedFrame.Width = 900f;
		fixedFrame.Fit( w, h );
		Near( failures, "fixed width after a stale save", fixedFrame.Width, 480f );

		// The character beside it: the middle of the wider free side
		var beside = new PicassoWindowFrame();
		beside.Setup( 400f, 300f, 600f, 400f, true );
		beside.Fit( w, h );
		beside.Grab();
		beside.MoveBy( -9000f, 0f, w, h );
		Near( failures, "character right of a window on the left", beside.FreeMiddle( 100f, w ), 600f + (w - 600f) * 0.5f );
		Near( failures, "room right of a window on the left", beside.FreeRoom( 100f, w ), w - 600f );
		beside.Grab();
		beside.MoveBy( 9000f, 0f, w, h );
		Near( failures, "room left of a window on the right", beside.FreeRoom( 100f, w ), w - 600f - 100f );

		// The menu's left side kept clear (wordmark, Go back, section rail) for the first place and maximised; a drag or a
		// size may cover it (windows draw above the rail), and a place left there stays, at every screen width
		foreach ( var screen in new float[] { 1280f, 1920f, 2560f } )
		{
			var clear = new PicassoWindowFrame();
			clear.Setup( 760f, 520f, 1120f, 800f, true );
			clear.KeepClearLeft( 260f );
			clear.Fit( screen, h );
			if ( clear.Left < 260f ) failures.Add( "WindowFrame: first place over the clear side at " + screen + " (" + clear.Left + ")" );
			if ( clear.Left + clear.Width > screen ) failures.Add( "WindowFrame: first place off the right at " + screen );
			clear.Grab();
			clear.MoveBy( -9000f, 0f, screen, h );
			Near( failures, "dragged left over the rail to the edge (" + screen + ")", clear.Left, 0f );
			clear.Grab();
			clear.MoveBy( 9000f, 0f, screen, h );
			clear.Grab();
			clear.SizeBy( -9000f, 0f, -1, 0, screen, h );
			Near( failures, "sized left to the edge (" + screen + ")", clear.Left, 0f );
		}
		var remembered = new PicassoWindowFrame();
		remembered.Setup( 760f, 520f, 1120f, 800f, true );
		remembered.Placed = true;
		remembered.Left = 0f;
		remembered.Top = 0f;
		remembered.Width = 1900f;
		remembered.Height = 900f;
		remembered.KeepClearLeft( 260f );
		remembered.Restore( w, h );
		Near( failures, "remembered place over the rail stays", remembered.Left, 0f );
		Near( failures, "remembered width stays", remembered.Width, 1900f );
		remembered.ToggleMaximised();
		Near( failures, "maximised starts at the clear side", remembered.AreaLeft( w ), 260f );
		remembered.ToggleMaximised();

		// Minimised: folds where it stands, keeps its size, doesn't size; Maximise opens it maximised; kept apart from maximised
		var folded = new PicassoWindowFrame();
		folded.Setup( 400f, 300f, 600f, 400f, true );
		folded.Fit( w, h );
		var foldedLeft = folded.Left;
		folded.ToggleMinimised();
		if ( !folded.Minimised ) failures.Add( "WindowFrame: didn't minimise" );
		folded.Grab();
		folded.SizeBy( 100f, 100f, 1, 1, w, h );
		Near( failures, "minimised keeps its width", folded.Width, 600f );
		folded.Grab();
		folded.MoveBy( -50f, 0f, w, h );
		Near( failures, "minimised still moves", folded.Left, foldedLeft - 50f );
		folded.ToggleMaximised();
		if ( folded.Minimised || !folded.Maximised ) failures.Add( "WindowFrame: Maximise on a minimised window didn't open it maximised" );
		folded.ToggleMinimised();
		if ( folded.Maximised ) failures.Add( "WindowFrame: minimised while still maximised" );
		// A screen too narrow for the least width beside the clear side: the least width wins
		var narrow = new PicassoWindowFrame();
		narrow.Setup( 760f, 520f, 1120f, 800f, true );
		narrow.KeepClearLeft( 600f );
		narrow.Fit( 1280f, 720f );
		Near( failures, "narrow screen keeps the least width", narrow.Width, 760f );
		Near( failures, "narrow screen right edge", narrow.Left + narrow.Width, 1280f );
		return failures;
	}

	static void Near( List<string> failures, string what, float value, float expected )
	{
		if ( MathF.Abs( value - expected ) > 0.5f ) failures.Add( "WindowFrame: " + what + " is " + value + ", not " + expected );
	}
}
