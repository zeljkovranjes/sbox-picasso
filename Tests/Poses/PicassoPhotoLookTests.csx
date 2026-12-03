/// <summary>
/// Engine-free checks of photo mode's look: the frame an aspect cuts out of wide, tall and odd screens, a look read
/// back with unknown names or numbers out of range, and the expressions' morph and weight tables matching.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPhotoLookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// The whole screen, and an unknown aspect, keep every pixel
		var whole = PicassoPhotoLook.FrameOf( "screen", 1920, 1080 );
		if ( whole[0] != 0 || whole[1] != 0 || whole[2] != 1920 || whole[3] != 1080 ) failures.Add( "The whole screen wasn't the whole screen" );
		var unknown = PicassoPhotoLook.FrameOf( "7:2:1", 1920, 1080 );
		if ( unknown[2] != 1920 || unknown[3] != 1080 ) failures.Add( "An unknown aspect cut the screen" );

		// A square on a wide screen: full height, centred across
		var square = PicassoPhotoLook.FrameOf( "1:1", 1920, 1080 );
		if ( square[2] != 1080 || square[3] != 1080 || square[0] != 420 || square[1] != 0 ) failures.Add( "A square on 1920x1080 was " + Show( square ) );

		// Cinema on a wide screen: full width, bars above and below
		var cinema = PicassoPhotoLook.FrameOf( "21:9", 1920, 1080 );
		if ( cinema[2] != 1920 || cinema[3] != 803 || cinema[1] != 138 ) failures.Add( "Cinema on 1920x1080 was " + Show( cinema ) );

		// A story on a tall screen and on a wide one
		var storyTall = PicassoPhotoLook.FrameOf( "9:16", 1080, 2400 );
		if ( storyTall[2] != 1080 || storyTall[3] != 1920 || storyTall[1] != 240 ) failures.Add( "A story on 1080x2400 was " + Show( storyTall ) );
		var storyWide = PicassoPhotoLook.FrameOf( "9:16", 1920, 1080 );
		if ( storyWide[3] != 1080 || storyWide[2] != 608 ) failures.Add( "A story on 1920x1080 was " + Show( storyWide ) );

		// Never bigger than the screen, never empty
		for ( int i = 0; i < PicassoPhotoLook.AspectCount; i++ )
		{
			var aspect = PicassoPhotoLook.AspectAt( i );
			var frame = PicassoPhotoLook.FrameOf( aspect, 1366, 768 );
			if ( frame[0] < 0 || frame[1] < 0 || frame[0] + frame[2] > 1366 || frame[1] + frame[3] > 768 || frame[2] < 1 || frame[3] < 1 ) failures.Add( aspect + " left the screen: " + Show( frame ) );
			if ( PicassoPhotoLook.AspectNameAt( i ) == "" ) failures.Add( aspect + " has no name" );
		}
		var tiny = PicassoPhotoLook.FrameOf( "21:9", 3, 1 );
		if ( tiny[2] < 1 || tiny[3] < 1 ) failures.Add( "A tiny screen's frame was empty" );

		// A look read back from a file: unknown names and numbers out of range are put right
		var look = new PicassoPhotoLook();
		look.Aspect = "cinemascope";
		look.Expression = "smirk";
		look.Mood = "sepia";
		look.Fov = 500f;
		look.Exposure = -9f;
		look.ClipSeconds = 30f;
		look.ClipSide = 1000;
		look.Tidy();
		if ( look.Aspect != "screen" || look.Expression != "" || look.Mood != "natural" ) failures.Add( "Unknown names weren't put back" );
		if ( look.Fov != 120f || look.Exposure != -3f ) failures.Add( "Numbers weren't held in range" );
		if ( look.ClipSeconds != 8f || look.ClipSide != 480 ) failures.Add( "A clip's length or size wasn't held to its choices" );
		var kept = new PicassoPhotoLook();
		kept.Aspect = "4:5";
		kept.Expression = "wink";
		kept.Tidy();
		if ( kept.Aspect != "4:5" || kept.Expression != "wink" ) failures.Add( "Known names were changed" );

		// Every expression has a name and as many weights as morphs, each 0 to 1
		for ( int i = 0; i < PicassoPhotoExpression.Count; i++ )
		{
			var id = PicassoPhotoExpression.IdAt( i );
			var morphs = PicassoPhotoExpression.MorphsOf( id );
			var weights = PicassoPhotoExpression.WeightsOf( id );
			if ( morphs.Length != weights.Length ) failures.Add( "Expression " + id + " has " + morphs.Length + " morphs and " + weights.Length + " weights" );
			if ( (id == "") != (morphs.Length == 0) ) failures.Add( "Expression '" + id + "' sets the wrong morphs" );
			foreach ( var weight in weights )
				if ( weight < 0f || weight > 1f ) failures.Add( "Expression " + id + " has a weight out of range" );
			if ( PicassoPhotoExpression.NameAt( i ) == "" ) failures.Add( "Expression " + id + " has no name" );
		}
		if ( PicassoPhotoExpression.Known( null ) ) failures.Add( "No expression counted as known" );

		return failures;
	}

	static string Show( int[] frame ) => frame[0] + "," + frame[1] + " " + frame[2] + "x" + frame[3];
}
