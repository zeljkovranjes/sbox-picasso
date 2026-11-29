/// <summary>
/// Engine-free checks of a weapon skin's reference in the code window (<see cref="PicassoItemSkinDocs"/>): every entry
/// whole (name, signature, description, example) under a key of its own, with no dot or dash characters; the guide the
/// reference opens on; an entry for every look field; every example reading as a skin without a mistake and its
/// script compiling; the effects reference as it was once the skin closes; and the names texts take completing inside
/// quotes and after <c>Skin.</c>. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemSkinDocsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var docs = Make();
		Entries( failures, docs );
		Examples( failures, docs );
		Shadowing( failures, docs );
		Completion( failures, docs );
		return failures;
	}

	static PicassoItemSkinDocs Make() => new PicassoItemSkinDocs( "Physgun",
		new List<string> { "Front", "Back", "Grip", "Core" },
		new List<string> { "Gold", "Chrome", "Gloss", "My teal" },
		new List<string> { "Stripes", "Camo", "Carbon" },
		new List<string> { "Rainbow", "Rain", "Cycl", "Pulse", "Palette" },
		new List<string> { "My tag", "Picasso holo" },
		new List<string> { "Ember hands" } );

	static void Entries( List<string> failures, PicassoItemSkinDocs docs )
	{
		var keys = new List<string>();
		foreach ( var entry in docs.Entries )
		{
			if ( keys.Contains( entry.Key ) ) failures.Add( $"SkinDocs: key {entry.Key} twice" );
			keys.Add( entry.Key );
			if ( entry.Key == "" || entry.Name == "" || entry.Signature == "" || entry.Summary == "" || entry.Example == "" ) failures.Add( $"SkinDocs: {entry.Key} has no name, signature, description or example" );
			if ( !PicassoUiTextTests.Clean( entry.Summary ) || !PicassoUiTextTests.Clean( entry.Signature ) || !PicassoUiTextTests.Clean( entry.Example ) ) failures.Add( $"SkinDocs: {entry.Key} has a dot or dash character" );
		}

		var home = Find( docs, PicassoItemSkinDocs.Home );
		if ( home is null || home.Kind != PicassoFxDoc.KindGuide ) failures.Add( "SkinDocs: no guide to open the reference on" );
		foreach ( var field in new List<string> { "Color", "Finish", "Metalness", "Roughness", "Glow", "Pattern", "PatternColor", "PatternScale", "PatternScroll", "Motion", "Speed", "Bands", "Palette" } )
			if ( Find( docs, "Skin." + field ) is null ) failures.Add( $"SkinDocs: no entry for Skin.{field}" );
		foreach ( var key in new List<string> { "Part", "Sticker", ".Paint", "Effects.Add", "Brush.Fill", "Brush.Spray", "Weapon parts", "Skin finishes", "Skin patterns", "Skin motions", "Sticker designs" } )
			if ( Find( docs, key ) is null ) failures.Add( $"SkinDocs: no entry for {key}" );
		var parts = Find( docs, "Weapon parts" );
		if ( parts is not null && parts.Summary.IndexOf( "Grip" ) < 0 ) failures.Add( "SkinDocs: the weapon's parts aren't listed" );
		var sticker = Find( docs, "Sticker" );
		if ( sticker is not null && sticker.Summary.IndexOf( "My tag" ) < 0 ) failures.Add( "SkinDocs: your sticker designs aren't listed" );
	}

	// Every example is skin code: its look reads without a mistake and its script compiles
	static void Examples( List<string> failures, PicassoItemSkinDocs docs )
	{
		var compiler = new PicassoFxCompiler( new PicassoFxLibrary() );
		foreach ( var entry in docs.Entries )
		{
			var source = new PicassoItemSkinSource();
			source.Read( entry.Example );
			if ( source.Errors.Count > 0 ) failures.Add( $"SkinDocs: {entry.Key}'s example doesn't read: {source.Errors[0]}" );
			var script = source.ScriptOf( entry.Example );
			if ( script == "" ) continue;
			var program = compiler.Compile( script );
			if ( !program.IsGood ) failures.Add( $"SkinDocs: {entry.Key}'s script doesn't compile: {program.Errors[0]}" );
		}

		var guide = Find( docs, PicassoItemSkinDocs.Home );
		if ( guide is not null && new PicassoItemSkinSource().ScriptOf( guide.Example ) == "" ) failures.Add( "SkinDocs: the guide's example has no script" );
	}

	// Open in the code window, the skin's entries stand in for the language's; closed, the effects reference is as it was
	static void Shadowing( List<string> failures, PicassoItemSkinDocs docs )
	{
		var effects = new PicassoFxDocs( new PicassoFxLibrary() );
		var own = effects.Entries.Count;
		effects.SetExtra( docs.Entries );
		foreach ( var entry in docs.Entries )
		{
			var shown = effects.Find( entry.Key );
			if ( shown is null || shown.Summary != entry.Summary ) failures.Add( $"SkinDocs: {entry.Key} shows another entry in a skin" );
		}
		effects.SetExtra( null );
		if ( effects.Entries.Count != own ) failures.Add( $"SkinDocs: closing a skin left {effects.Entries.Count - own} entries in the effects reference" );
	}

	static void Completion( List<string> failures, PicassoItemSkinDocs docs )
	{
		var library = new PicassoFxLibrary();
		var effects = new PicassoFxDocs( library );
		effects.SetExtra( docs.Entries );
		docs.PutValues( effects.Values );
		var completer = new PicassoFxCompleter( library, effects );
		var outline = new PicassoFxOutline();

		Offers( failures, completer, outline, "Skin.Metal", "Metalness" );
		Offers( failures, completer, outline, "Skin.PatternSc", "PatternScale" );
		Offers( failures, completer, outline, "Part( \"Gr", "Grip" );
		Offers( failures, completer, outline, "Skin.Finish = \"Go", "Gold" );
		Offers( failures, completer, outline, "Part( \"Front\" ).Pattern = \"Car", "Carbon" );
		Offers( failures, completer, outline, "Skin.Motion = \"Pul", "Pulse" );
		Offers( failures, completer, outline, "Sticker( \"My", "My tag" );
		Offers( failures, completer, outline, "Sticker( \"My tag\" ).At( 0, 0, 0, 0, 0, 1 ).Size( 2 ).Material( \"Ho", "Holo" );
		Offers( failures, completer, outline, "Effects.Add( \"Em", "Ember hands" );
		Offers( failures, completer, outline, "Part( \"Grip\" ).Paint( Brush.Fill, Color.Parse( \"#295fc4\" ), \"Me", "Metal" );
		effects.SetExtra( null );
	}

	static void Offers( List<string> failures, PicassoFxCompleter completer, PicassoFxOutline outline, string typed, string wanted )
	{
		foreach ( var offered in completer.At( typed, typed.Length, outline, true ) )
			if ( offered.Label == wanted ) return;
		failures.Add( $"SkinDocs: '{typed}' didn't offer {wanted}" );
	}

	static PicassoFxDoc Find( PicassoItemSkinDocs docs, string key )
	{
		foreach ( var entry in docs.Entries )
			if ( entry.Key == key ) return entry;
		return null;
	}
}
