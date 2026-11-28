/// <summary>
/// Engine-free checks of the shaders' level of detail: the frame time smoothed, each step down past its threshold and
/// back only under the lower one (no flicker in the gap), straight to lowest on a very slow game, and the distance
/// bands. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoShaderLodMeterTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Steps( failures );
		Gaps( failures );
		Distances( failures );
		return failures;
	}

	// Runs frames of `ms` for `seconds`; whether the level changed on any of them
	static bool Frames( PicassoShaderLodMeter meter, float ms, float seconds )
	{
		var changed = false;
		var frames = (int)(seconds * 1000f / ms);
		for ( int i = 0; i < frames; i++ ) if ( meter.Step( ms / 1000f ) ) changed = true;
		return changed;
	}

	static void Steps( List<string> failures )
	{
		var meter = new PicassoShaderLodMeter();
		Frames( meter, 16.7f, 10f );
		Expect( failures, "60 fps", meter.Level, 0 );
		if ( Math.Abs( meter.FrameMs - 16.7f ) > 0.5f ) failures.Add( "60 fps smoothed to " + meter.FrameMs + " ms" );

		// One slow frame is smoothed away
		meter.Step( 0.1f );
		Expect( failures, "a single 100 ms hitch", meter.Level, 0 );

		if ( !Frames( meter, 27f, 10f ) ) failures.Add( "37 fps didn't report a change" );
		Expect( failures, "37 fps", meter.Level, 1 );
		Frames( meter, 40f, 10f );
		Expect( failures, "25 fps", meter.Level, 2 );
		Frames( meter, 20f, 10f );
		Expect( failures, "50 fps after 25", meter.Level, 1 );
		Frames( meter, 12f, 10f );
		Expect( failures, "83 fps", meter.Level, 0 );

		// From lowest straight back to full on a fast game
		Frames( meter, 50f, 10f );
		Expect( failures, "20 fps", meter.Level, 2 );
		Frames( meter, 10f, 10f );
		Expect( failures, "100 fps after 20", meter.Level, 0 );

		// Zero-length frames change nothing
		if ( meter.Step( 0f ) ) failures.Add( "A zero-length frame changed the level" );

		// A 30 s loading stall reads as one slow frame: a fast game is back to full within 5 s
		var stalled = new PicassoShaderLodMeter();
		stalled.Step( 30f );
		if ( stalled.FrameMs > 300f ) failures.Add( "A 30 s stall smoothed to " + stalled.FrameMs + " ms" );
		Frames( stalled, 10f, 5f );
		Expect( failures, "100 fps 5 s after a stall", stalled.Level, 0 );
	}

	// Inside each gap the level holds whichever way it came
	static void Gaps( List<string> failures )
	{
		var meter = new PicassoShaderLodMeter();
		Frames( meter, 18f, 10f );
		Expect( failures, "18 ms from full", meter.Level, 0 );
		Frames( meter, 25f, 10f );
		Expect( failures, "25 ms", meter.Level, 1 );
		if ( Frames( meter, 18f, 10f ) ) failures.Add( "18 ms from reduced changed the level" );
		Expect( failures, "18 ms from reduced", meter.Level, 1 );
		Frames( meter, 40f, 10f );
		if ( Frames( meter, 28f, 10f ) ) failures.Add( "28 ms from lowest changed the level" );
		Expect( failures, "28 ms from lowest", meter.Level, 2 );

		// Thresholds are read as they are set
		meter.LowestAboveMs = 60f;
		meter.ReducedBelowMs = 30f;
		Frames( meter, 28f, 2f );
		Expect( failures, "28 ms with the way back raised to 30", meter.Level, 1 );
	}

	static void Distances( List<string> failures )
	{
		Expect( failures, "near", PicassoShaderLodMeter.DistanceLevel( 100f, 600f, 1500f ), 0 );
		Expect( failures, "at the first band", PicassoShaderLodMeter.DistanceLevel( 600f, 600f, 1500f ), 1 );
		Expect( failures, "between the bands", PicassoShaderLodMeter.DistanceLevel( 1000f, 600f, 1500f ), 1 );
		Expect( failures, "far", PicassoShaderLodMeter.DistanceLevel( 5000f, 600f, 1500f ), 2 );
	}

	static void Expect( List<string> failures, string what, int got, int wanted )
	{
		if ( got != wanted ) failures.Add( what + ": level " + got + ", expected " + wanted );
	}
}
