/// <summary>
/// Engine-free checks of the studio's timing: the mood's ease, the lights' breath (±2% stays within ±2%, back where it
/// started after a period) and the dust's wrap. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoMenuEaseTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		if ( PicassoMenuEase.InOut( 0f ) != 0f || PicassoMenuEase.InOut( 1f ) != 1f ) failures.Add( "The ease didn't start at 0 and end at 1" );
		if ( MathF.Abs( PicassoMenuEase.InOut( 0.5f ) - 0.5f ) > 0.0001f ) failures.Add( "The ease wasn't half way at half time" );
		if ( PicassoMenuEase.InOut( 0.1f ) >= 0.1f ) failures.Add( "The ease didn't set off gently" );
		if ( PicassoMenuEase.InOut( 0.9f ) <= 0.9f ) failures.Add( "The ease didn't arrive gently" );
		if ( PicassoMenuEase.InOut( -1f ) != 0f || PicassoMenuEase.InOut( 2f ) != 1f ) failures.Add( "The ease wasn't clamped" );
		var last = 0f;
		for ( int i = 1; i <= 20; i++ )
		{
			var e = PicassoMenuEase.InOut( i / 20f );
			if ( e < last ) failures.Add( "The ease went back at " + i );
			last = e;
		}

		if ( PicassoMenuEase.Progress( 0.2f, 0.4f ) != 0.5f ) failures.Add( "0.2 s of a 0.4 s change wasn't half way" );
		if ( PicassoMenuEase.Progress( 1f, 0.4f ) != 1f ) failures.Add( "A finished change went past 1" );
		if ( PicassoMenuEase.Progress( 0f, 0f ) != 1f ) failures.Add( "A change of no time didn't finish at once" );

		var low = 2f;
		var high = 0f;
		for ( int i = 0; i < 90; i++ )
		{
			var b = PicassoMenuEase.Breath( i * 0.1f, 9f, 0.02f, 0.3f );
			low = MathF.Min( low, b );
			high = MathF.Max( high, b );
		}
		if ( low < 0.98f - 0.0001f || high > 1.02f + 0.0001f ) failures.Add( "The breath left ±2%: " + low + " to " + high );
		if ( high - low < 0.039f ) failures.Add( "The breath didn't reach ±2% over a period" );
		if ( MathF.Abs( PicassoMenuEase.Breath( 0f, 9f, 0.02f, 0f ) - PicassoMenuEase.Breath( 9f, 9f, 0.02f, 0f ) ) > 0.0001f ) failures.Add( "The breath wasn't back after a period" );
		if ( PicassoMenuEase.Breath( 5f, 0f, 0.02f, 0f ) != 1f ) failures.Add( "A breath of no period wasn't steady" );

		if ( MathF.Abs( PicassoMenuEase.Wrap( 12f, 0f, 10f ) - 2f ) > 0.0001f ) failures.Add( "Drift past the top didn't come back at the bottom" );
		if ( MathF.Abs( PicassoMenuEase.Wrap( -3f, 0f, 10f ) - 7f ) > 0.0001f ) failures.Add( "Drift past the bottom didn't come back at the top" );
		if ( PicassoMenuEase.Wrap( 4f, 0f, 10f ) != 4f ) failures.Add( "Drift inside moved" );

		return failures;
	}
}
