/// <summary>
/// Engine-free checks of <see cref="PicassoFraming"/>: a box taller or shorter (a body at 0.6 or 1.5 of its size)
/// stands the camera back in proportion and every corner then lies inside the view's fill; a cut frame or docks
/// (smaller tangents) push it back further. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFramingTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		// 60 degrees across the height of a 1920 by 1080 screen, the whole screen
		var tangents = PicassoFraming.HalfTangents( 60f, false, 1920f, 1080f, 1920f, 1080f );
		var tall = MathF.Tan( 30f * MathF.PI / 180f );
		if ( MathF.Abs( tangents[1] - tall ) > 0.0001f || MathF.Abs( tangents[0] - tall * 1920f / 1080f ) > 0.0001f ) failures.Add( "The half tangents of a 60 degree view were " + tangents[0] + ", " + tangents[1] );
		var across = PicassoFraming.HalfTangents( 90f, true, 1920f, 1080f, 1920f, 1080f );
		if ( MathF.Abs( across[0] - 1f ) > 0.0001f || MathF.Abs( across[1] - 1080f / 1920f ) > 0.0001f ) failures.Add( "A view across its width had " + across[0] + ", " + across[1] );
		var square = PicassoFraming.HalfTangents( 60f, false, 1920f, 1080f, 1080f, 1080f );
		if ( MathF.Abs( square[0] - square[1] ) > 0.0001f ) failures.Add( "A square cut wasn't square" );

		// A body 72 tall, 20 wide, 12 deep seen square on, at 0.6, 1 and 1.5 of its size
		var sizes = new float[] { 0.6f, 1f, 1.5f };
		var distances = new float[3];
		for ( int s = 0; s < 3; s++ )
		{
			var offsets = Box( 10f * sizes[s], 36f * sizes[s], 6f * sizes[s] );
			distances[s] = PicassoFraming.Distance( offsets, tangents[0], tangents[1], 0.9f );
			if ( !Inside( offsets, distances[s], tangents[0], tangents[1], 0.9f ) ) failures.Add( "At " + sizes[s] + " of its size a corner left the view" );
		}
		if ( MathF.Abs( distances[2] / distances[1] - 1.5f ) > 0.01f || MathF.Abs( distances[0] / distances[1] - 0.6f ) > 0.01f ) failures.Add( "The distance didn't follow the size: " + distances[0] + ", " + distances[1] + ", " + distances[2] );
		// The height decides for a standing body: its top corner touches the fill
		var expected = 36f / (tall * 0.9f) + 6f;
		if ( MathF.Abs( distances[1] - expected ) > 0.01f ) failures.Add( "A standing body stood at " + distances[1] + ", not " + expected );

		// Arms out wide on a tall cut: the width decides, and the narrower cut stands further back
		var wide = Box( 40f, 36f, 6f );
		var story = PicassoFraming.HalfTangents( 60f, false, 1920f, 1080f, 608f, 1080f );
		var onScreen = PicassoFraming.Distance( wide, tangents[0], tangents[1], 0.9f );
		var onStory = PicassoFraming.Distance( wide, story[0], story[1], 0.9f );
		if ( onStory <= onScreen || !Inside( wide, onStory, story[0], story[1], 0.9f ) ) failures.Add( "A wide body on a story cut stood at " + onStory + " (screen " + onScreen + ")" );

		// Nothing to frame still stands in front of it
		if ( PicassoFraming.Distance( new float[0], 1f, 1f, 0.9f ) != PicassoFraming.LeastDistance || PicassoFraming.Distance( null, 1f, 1f, 0.9f ) != PicassoFraming.LeastDistance ) failures.Add( "An empty box wasn't at the least distance" );
		return failures;
	}

	// The eight corners of a box half (right, up, forward) round its middle, as offsets
	static float[] Box( float right, float up, float forward )
	{
		var offsets = new float[24];
		for ( int c = 0; c < 8; c++ )
		{
			offsets[c * 3] = (c & 1) == 0 ? -right : right;
			offsets[c * 3 + 1] = (c & 2) == 0 ? -up : up;
			offsets[c * 3 + 2] = (c & 4) == 0 ? -forward : forward;
		}
		return offsets;
	}

	static bool Inside( float[] offsets, float distance, float tanWide, float tanTall, float fill )
	{
		for ( int i = 0; i + 2 < offsets.Length; i += 3 )
		{
			var depth = distance + offsets[i + 2];
			if ( depth <= 0f ) return false;
			if ( MathF.Abs( offsets[i] ) > depth * tanWide * fill + 0.001f || MathF.Abs( offsets[i + 1] ) > depth * tanTall * fill + 0.001f ) return false;
		}
		return true;
	}
}
