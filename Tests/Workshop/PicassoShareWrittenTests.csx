/// <summary>
/// Engine-free checks of <see cref="PicassoShareWritten"/> with <see cref="PicassoProfanity"/>, as publishing runs them:
/// paint data whose base64 happens to spell a listed word passes, while a listed word in a name, in an effect's code
/// kept inside an outfit's effects JSON, or in a view model's plain code is still found. A published skin's script and
/// sticker designs are read too, and <see cref="PicassoLinks.FlagsItem"/> refuses a link inside either.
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
		Skins( written, check, failures );
		return failures;
	}

	// A published skin (ExportSkin's JSON: its code with look and script, and its sticker designs): the publish and
	// host checks read the script and the designs' code, and refuse a link anywhere in them
	static void Skins( PicassoShareWritten written, PicassoProfanity check, List<string> failures )
	{
		var links = new PicassoLinks( new PicassoLinkWords() );
		var look = "Skin.Color = Color.Parse( \"#0b1f1c\" );\nSkin.Finish = \"Gloss\";\nSkin.Metalness = 0.8;\nPart( \"Front\" ).Color = Color.Parse( \"#1fd2ff\" );\n"
			+ "Sticker( \"Teal tag\" ).At( 4.2, 0, 1.5, 0, 0, 1 ).Size( 2.5 ).Turn( 15 ).Wear( 0.2 ).Mirror().Material( \"Gold\" ).Seed( 7 );\n";
		var script = "// flash on every shot\nvar flash = Light();\nflash.Color = Color.Parse( \"#19e6c8\" );\n"
			+ "void OnShoot( Shot shot ) { Part( \"Front\" ).Glow = 1; Skin.Revert( 0.15 ); }\n"
			+ "void OnUpdate( float dt ) { Part( \"Front\" ).Color = Color.Lerp( Color.Parse( \"#2bffb0\" ), Color.Parse( \"#1fd2ff\" ), Math.Sin( t ) * 0.5 + 0.5 ); }\n";
		var design = "Sticker.Name( \"Teal tag\" );\nSticker.Colour( Color.Parse( \"#19e6c8\" ) );";

		var clean = Skin( look + script, "Teal tag", design );
		if ( links.FlagsItem( clean ) ) failures.Add( "Written: a clean skin with a script and a sticker design was flagged as a link" );
		if ( Flagged( written, check, clean ) ) failures.Add( "Written: a clean skin with a script and a sticker design was flagged as profane" );
		var texts = written.Read( clean );
		if ( !texts.Contains( look + script ) ) failures.Add( "Written: a skin's code (look and script) wasn't read" );
		if ( !texts.Contains( design ) ) failures.Add( "Written: a skin's sticker design code wasn't read" );

		foreach ( var linked in new string[] { "var site = \"https://example.com\";\n", "// more at example.com\n", "void OnUpdate( float dt ) { }\n// www.example.org\n" } )
			if ( !links.FlagsItem( Skin( look + script + linked, "Teal tag", design ) ) ) failures.Add( "Written: a link in a skin's script wasn't refused: " + linked.Trim() );
		if ( !links.FlagsItem( Skin( look + script, "Teal tag", design + "\n// see discord.gg/abc" ) ) ) failures.Add( "Written: a link in a skin's sticker design wasn't refused" );
		if ( !Flagged( written, check, Skin( look + script, "Teal tag", design + "\n// fuck this" ) ) ) failures.Add( "Written: a listed word in a skin's sticker design was missed" );
		if ( !Flagged( written, check, Skin( look + script + "// shit\n", "Teal tag", design ) ) ) failures.Add( "Written: a listed word in a skin's script was missed" );
	}

	// A skin as ExportSkin writes it: {"Name","Weapon","Source","Effects","Designs":[{"Name","Code"}]}
	static string Skin( string source, string designName, string designCode )
	{
		return "{\"Name\":\"Teal rain\",\"Weapon\":\"weapons/rust_pistol/rust_pistol.vmdl\",\"Source\":\"" + Escaped( source ) + "\",\"Effects\":[],\"Designs\":[{\"Name\":\""
			+ Escaped( designName ) + "\",\"Code\":\"" + Escaped( designCode ) + "\"}]}";
	}

	static string Escaped( string text ) => text.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ).Replace( "\n", "\\n" );

	static bool Flagged( PicassoShareWritten written, PicassoProfanity check, string item )
	{
		foreach ( var text in written.Read( item ) )
			if ( check.Flags( text ) ) return true;
		return false;
	}
}
