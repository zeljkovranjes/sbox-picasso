/// <summary>
/// Engine-free checks of <see cref="PicassoShareWritten"/> with <see cref="PicassoProfanity"/>, as publishing runs them:
/// paint data whose base64 happens to spell a listed word passes, while a listed word in a name, in an effect's code
/// kept inside an outfit's effects JSON, or in a view model's plain code is still found.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoShareWrittenTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var written = new PicassoShareWritten();
		var check = new PicassoProfanity( new PicassoProfanityWords() );

		var paint = "{\"Name\":\"Purple drift\",\"Paint\":\"{\\\"Layers\\\":[{\\\"Name\\\":\\\"Base\\\",\\\"Pixels\\\":\\\"9HTq4+ew/4kfJwdTQAKSHIT2QhoGV/NkrIdEH\\\"}]}\",\"Scale\":1.5}";
		if ( Flagged( written, check, paint ) ) failures.Add( "Written: base64 paint data was read as words" );
		if ( !written.Read( paint ).Contains( "Base" ) ) failures.Add( "Written: a layer's name inside the paint JSON wasn't read" );

		if ( !Flagged( written, check, "{\"Name\":\"this is dogshit\",\"Scale\":1}" ) ) failures.Add( "Written: a listed word in a name was missed" );
		var outfit = "{\"Name\":\"Fine\",\"Effects\":\"{\\\"Effects\\\":[{\\\"Name\\\":\\\"Halo\\\",\\\"Source\\\":\\\"// fuck this\\\\nEffect.Name = \\\\\\\"Halo\\\\\\\";\\\"}]}\"}";
		if ( !Flagged( written, check, outfit ) ) failures.Add( "Written: a listed word in an outfit effect's code was missed" );
		if ( !Flagged( written, check, "ViewModel.Fov = 70; // shit" ) ) failures.Add( "Written: a listed word in plain code was missed" );
		if ( Flagged( written, check, "{\"Name\":\"Purple drift\",\"Tags\":\"glow\",\"Picture\":\"QUtTSElUc2hpdA==\"}" ) )
			failures.Add( "Written: a clean item with a picture was flagged" );
		return failures;
	}

	static bool Flagged( PicassoShareWritten written, PicassoProfanity check, string item )
	{
		foreach ( var text in written.Read( item ) )
			if ( check.Flags( text ) ) return true;
		return false;
	}
}
