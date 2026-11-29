/// <summary>
/// Engine-free checks of <see cref="PicassoModelKeep"/>: models in use always stay, yours stay as the
/// <see cref="PicassoModelKeep.Recent"/> most recent once out of use, another player's go once out of use.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoModelKeepTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		InUse( failures );
		RecentYours( failures );
		Others( failures );
		Promoted( failures );
		return failures;
	}

	// Everything in use stays, however many
	static void InUse( List<string> failures )
	{
		var keep = new PicassoModelKeep();
		keep.BeginUse();
		for ( int i = 0; i < 10; i++ )
		{
			keep.Keep( "m" + i, i % 2 == 0 );
			keep.Use( "m" + i );
		}
		var dropped = keep.Trim();
		if ( dropped.Count != 0 ) failures.Add( "Keep: a model in use was let go (" + dropped.Count + ")" );
		if ( keep.Count != 10 ) failures.Add( "Keep: in use count " + keep.Count );
	}

	// Yours out of use: the Recent most recent stay, the rest go, oldest first
	static void RecentYours( List<string> failures )
	{
		var keep = new PicassoModelKeep();
		for ( int i = 0; i < 7; i++ ) keep.Keep( "y" + i, true );
		keep.Keep( "y0", true );
		keep.BeginUse();
		keep.Use( "y1" );
		var dropped = keep.Trim();
		// Most recent first: y0 (asked again), y6, y5, y4 stay as recent; y1 in use; y2, y3 go
		if ( dropped.Count != 2 || !dropped.Contains( "y2" ) || !dropped.Contains( "y3" ) ) failures.Add( "Keep: recent wrong, let go " + string.Join( ",", dropped ) );
		if ( !keep.Has( "y0" ) || !keep.Has( "y1" ) || !keep.Has( "y6" ) ) failures.Add( "Keep: a recent or in-use model went" );
		if ( keep.Count != PicassoModelKeep.Recent + 1 ) failures.Add( "Keep: count after trim " + keep.Count );
		// Out of use later: only the Recent stay
		keep.BeginUse();
		keep.Trim();
		if ( keep.Count != PicassoModelKeep.Recent ) failures.Add( "Keep: count once nothing is in use " + keep.Count );
	}

	// Another player's model goes as soon as it is out of use (they left), never as a recent one
	static void Others( List<string> failures )
	{
		var keep = new PicassoModelKeep();
		keep.Keep( "theirs", false );
		keep.Keep( "mine", true );
		keep.BeginUse();
		keep.Use( "theirs" );
		if ( keep.Trim().Count != 0 ) failures.Add( "Keep: another player's model in use went" );
		keep.BeginUse();
		var dropped = keep.Trim();
		if ( dropped.Count != 1 || dropped[0] != "theirs" ) failures.Add( "Keep: a left player's model stayed" );
		if ( !keep.Has( "mine" ) ) failures.Add( "Keep: yours went with theirs" );
		keep.Keep( "", true );
		keep.Use( "" );
		if ( keep.Count != 1 ) failures.Add( "Keep: an empty key was kept" );
	}

	// Another player's model you then use yourself stays as recent; their ask never takes yours back
	static void Promoted( List<string> failures )
	{
		var keep = new PicassoModelKeep();
		keep.Keep( "shared", false );
		keep.Keep( "shared", true );
		keep.Keep( "shared", false );
		keep.BeginUse();
		keep.Trim();
		if ( !keep.Has( "shared" ) ) failures.Add( "Keep: a model you used went once its other player left" );
	}
}
