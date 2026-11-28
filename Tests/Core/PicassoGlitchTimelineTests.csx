/// <summary>
/// Engine-free checks of the glitch swap's timing (<see cref="PicassoGlitchTimeline"/>): the share of the body left at
/// each of the Houdini look-dev's frames (the overlay's blocks cover the whole body across the swap, so the model change
/// never shows), a clean end under 0.8 s, the chromatic settle, the waiting passes (the body never dropped, under 3 a
/// second) and reduce motion (a veil and nothing else).
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoGlitchTimelineTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Swap( failures );
		Calm( failures );
		Waiting( failures );
		return failures;
	}

	static void Swap( List<string> failures )
	{
		var timeline = new PicassoGlitchTimeline();
		timeline.Playing( 0f, false );
		if ( timeline.Swapped || timeline.Done || timeline.Drop != 0f || timeline.Slice != 0f ) failures.Add( "Glitch: start" );
		var swap = PicassoGlitchTimeline.SwapAt;
		timeline.Playing( swap - 0.001f, false );
		var before = timeline.Drop;
		if ( timeline.Swapped || timeline.Slice < 0.95f || before < 0.6f ) failures.Add( "Glitch: not at its peak before the swap" );
		// The share of the silhouette left (the blocks that aren't holes) at the look-dev's frames: within 0.08 of what
		// its frames show (measured from its renders, 2026-11-28)
		var times = new float[] { 0f, 0.0655f, 0.131f, 0.196f, 0.262f, 0.327f, 0.393f, 0.458f, 0.524f, 0.589f, 0.655f };
		var shown = new float[] { 1f, 0.991f, 0.987f, 0.883f, 0.596f, 0.368f, 0.617f, 0.923f, 0.995f, 0.993f, 0.993f };
		for ( int i = 0; i < times.Length; i++ )
		{
			timeline.Playing( times[i], false );
			if ( MathF.Abs( 1f - timeline.Drop - shown[i] ) > 0.08f ) failures.Add( "Glitch: " + (int)((1f - timeline.Drop) * 100f) + "% of the body left at " + times[i] + " s, the look-dev " + (int)(shown[i] * 100f) + "%" );
		}
		timeline.Playing( swap, false );
		if ( !timeline.Swapped || MathF.Abs( timeline.Drop - before ) > 0.02f ) failures.Add( "Glitch: the dropout doesn't carry over the swap" );
		for ( float t = PicassoGlitchTimeline.CoverFull; t < PicassoGlitchTimeline.CoverHold; t += 0.005f )
		{
			timeline.Playing( t, false );
			if ( timeline.Cover < 1f || timeline.Veil < 1f )
			{
				failures.Add( "Glitch: the body isn't covered at " + t );
				break;
			}
		}
		if ( PicassoGlitchTimeline.CoverFull >= swap - 0.05f || PicassoGlitchTimeline.CoverHold <= swap + 0.05f ) failures.Add( "Glitch: the cover is too short round the swap" );
		timeline.Playing( swap - 0.001f, false );
		var seedBefore = timeline.Seed;
		timeline.Playing( swap, false );
		if ( timeline.Seed - seedBefore < 2f ) failures.Add( "Glitch: the pattern doesn't jump at the swap" );

		// The dropout rises once and falls once; the split swings back once in the settle
		var turns = 0;
		var rising = true;
		var last = 0f;
		var swung = false;
		for ( float t = 0f; t < PicassoGlitchTimeline.Total; t += 0.005f )
		{
			timeline.Playing( t, false );
			if ( rising && timeline.Drop < last - 0.0001f ) { rising = false; turns++; }
			else if ( !rising && timeline.Drop > last + 0.0001f ) turns++;
			last = timeline.Drop;
			if ( t > swap && timeline.Split < 0f ) swung = true;
			if ( !timeline.Active ) failures.Add( "Glitch: idle while playing at " + t );
			if ( timeline.Drop > timeline.Cover ) failures.Add( "Glitch: dark blocks outside the cover at " + t );
		}
		if ( turns != 1 ) failures.Add( "Glitch: the dropout flickers (" + turns + " turns)" );
		if ( !swung ) failures.Add( "Glitch: no chromatic settle" );

		timeline.Playing( PicassoGlitchTimeline.Total, false );
		if ( !timeline.Done || timeline.Active || timeline.Drop != 0f || timeline.Cover != 0f || timeline.Split != 0f || timeline.Slice != 0f ) failures.Add( "Glitch: end" );
		timeline.Playing( PicassoGlitchTimeline.CoverGone, false );
		if ( timeline.Cover > 0.001f ) failures.Add( "Glitch: the cover outstays CoverGone" );
		if ( PicassoGlitchTimeline.Total >= 0.8f ) failures.Add( "Glitch: 0.8 s or longer" );
		if ( PicassoGlitchTimeline.Ease( 0.5f ) != 0.5f || PicassoGlitchTimeline.Ease( 2f ) != 1f ) failures.Add( "Glitch: ease" );
	}

	static void Calm( List<string> failures )
	{
		var timeline = new PicassoGlitchTimeline();
		var most = 0f;
		var last = 0f;
		var falling = false;
		for ( float t = 0f; t < PicassoGlitchTimeline.CalmTotal; t += 0.005f )
		{
			timeline.Playing( t, true );
			if ( timeline.Slice != 0f || timeline.Split != 0f || timeline.Mosh != 0f || timeline.Sort != 0f || timeline.Scan != 0f || timeline.Edge != 0f || timeline.Seed != 0f || timeline.Cover != 0f || timeline.Drop != 0f )
			{
				failures.Add( "Glitch: reduce motion still glitches at " + t );
				break;
			}
			// The veil rises once and falls once (no flashing)
			if ( timeline.Veil < last - 0.0001f ) falling = true;
			else if ( falling && timeline.Veil > last + 0.0001f ) failures.Add( "Glitch: reduce motion's veil flickers at " + t );
			most = MathF.Max( most, timeline.Veil );
			last = timeline.Veil;
		}
		if ( !timeline.Calm || most < 0.95f ) failures.Add( "Glitch: reduce motion's veil doesn't hide the swap" );
		timeline.Playing( PicassoGlitchTimeline.CalmSwapAt, true );
		if ( !timeline.Swapped ) failures.Add( "Glitch: reduce motion doesn't swap" );
		timeline.Playing( PicassoGlitchTimeline.CalmTotal, true );
		if ( !timeline.Done || timeline.Veil != 0f ) failures.Add( "Glitch: reduce motion too long" );
	}

	static void Waiting( List<string> failures )
	{
		var timeline = new PicassoGlitchTimeline();
		var passes = 0;
		var was = false;
		for ( float t = 0f; t < 10f; t += 0.01f )
		{
			timeline.Waiting( t, -1f, false );
			if ( timeline.Drop != 0f || timeline.Done ) failures.Add( "Glitch: waiting drops the body at " + t );
			if ( timeline.Active && !was ) passes++;
			was = timeline.Active;
		}
		if ( passes < 3 || passes > 30 ) failures.Add( "Glitch: waiting passes " + passes + " in 10 s (want some, under 3 a second)" );
		timeline.Waiting( 0.25f, -1f, true );
		if ( timeline.Active ) failures.Add( "Glitch: reduce motion glitches while waiting" );
		timeline.Waiting( 4f, PicassoGlitchTimeline.FadeSeconds, false );
		if ( !timeline.Done || timeline.Active ) failures.Add( "Glitch: a failed wait doesn't fade out" );
	}
}
