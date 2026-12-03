/// <summary>
/// Engine-free checks of how Dresser edits travel while players dress one character together
/// (<see cref="PicassoDresserCoEditText"/>): parts are plain words CoEdit accepts, an edit's index and item read back
/// exactly and anything malformed names nothing, and the owner takes only placement and colours from a guest, refusing
/// absurd numbers. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoDresserCoEditTextTests
{
	const string Hat = "models/citizen_clothes/hat/army_helmet/army_helmet.clothing";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var text = new PicassoDresserCoEditText();

		// Parts: lower-case words, punctuation gone, at most 48, never empty
		if ( text.Part( "Chef's Hat" ) != "chef s hat" ) failures.Add( $"Part of Chef's Hat was '{text.Part( "Chef's Hat" )}'" );
		if ( text.Part( "  Army   Helmet!! " ) != "army helmet" ) failures.Add( $"Part kept extra spaces: '{text.Part( "  Army   Helmet!! " )}'" );
		if ( text.Part( "" ) != "cosmetic" || text.Part( null ) != "cosmetic" || text.Part( "★★" ) != "cosmetic" ) failures.Add( "An empty or symbol-only title gave no part" );
		var longPart = text.Part( new string( 'a', 30 ) + " " + new string( 'b', 30 ) );
		if ( longPart.Length > 48 || longPart.EndsWith( " " ) ) failures.Add( $"A long title's part was {longPart.Length} long: '{longPart}'" );

		// Packing: index and item read back; the body keeps its own new lines
		var packed = text.Pack( 3, Hat, "{\"a\":1}\nmore" );
		if ( text.Index( packed ) != 3 || text.Item( packed ) != Hat || text.Body( packed ) != "{\"a\":1}\nmore" ) failures.Add( $"A packed edit didn't read back: {text.Index( packed )} '{text.Item( packed )}' '{text.Body( packed )}'" );
		if ( text.Index( text.Pack( 12, Hat, "" ) ) != 12 ) failures.Add( "Index 12 didn't read back" );
		if ( text.Index( "x\n" + Hat + "\n" ) != -1 || text.Index( "-1\n" + Hat + "\n" ) != -1 || text.Index( "1234\n" + Hat + "\n" ) != -1 || text.Index( "" ) != -1 || text.Index( null ) != -1 ) failures.Add( "A malformed index was read" );
		if ( text.Item( text.Pack( 0, "models/a.vmdl", "" ) ) != "" ) failures.Add( "A path that isn't clothing was read as an item" );
		if ( text.Item( "0\n" + Hat ) != "" ) failures.Add( "An edit without its body's line read an item" );
		if ( text.Item( text.Pack( 0, "a\nb.clothing", "" ) ) != "ab.clothing" ) failures.Add( "A new line in an item path split the edit" );

		// Copy: placement and colours, nothing else; absurd numbers refuse the whole edit
		var guest = new PicassoCosmetic();
		guest.Item = "models/other.clothing";
		guest.Free = true;
		guest.Avatar = true;
		guest.PaintCode = "Part( \"Body\" ).Paint();";
		guest.Package = "evil.pkg";
		guest.Up = 2f;
		guest.Scale = 1.5f;
		guest.Paint.Finish = "Gold";
		guest.Paint.Tint = 0.5f;
		for ( int i = 0; i < 40; i++ )
		{
			var part = new PicassoPaint();
			part.Part = "part" + i;
			part.Tint = 0.2f;
			guest.Parts.Add( part );
		}
		var bad = new PicassoPaint();
		bad.Part = "nan";
		bad.Hue = float.NaN;
		guest.Parts.Insert( 0, bad );

		var mine = new PicassoCosmetic();
		mine.Item = Hat;
		if ( !text.Copy( guest, mine ) ) failures.Add( "A sane guest edit was refused" );
		if ( mine.Item != Hat || mine.Free || mine.Avatar || mine.PaintCode != "" || mine.Package != "" ) failures.Add( "A guest's edit changed more than placement and colours" );
		if ( mine.Up != 2f || mine.Scale != 1.5f || mine.Paint.Finish != "Gold" || mine.Paint.Tint != 0.5f ) failures.Add( "A guest's placement or colour didn't land" );
		if ( mine.Parts.Count != 32 || mine.Parts[0].Part != "part0" ) failures.Add( $"Parts weren't capped at 32 sane ones: {mine.Parts.Count}, first '{(mine.Parts.Count > 0 ? mine.Parts[0].Part : "")}'" );

		var absurd = new PicassoCosmetic();
		absurd.Forward = float.PositiveInfinity;
		var kept = new PicassoCosmetic();
		kept.Up = 4f;
		if ( text.Copy( absurd, kept ) || kept.Up != 4f ) failures.Add( "An infinite move was taken" );
		absurd.Forward = 0f;
		absurd.Scale = 1e9f;
		if ( text.Copy( absurd, kept ) ) failures.Add( "A size of a billion was taken" );

		// What a guest sends carries no paint strokes, package or flags
		var sent = text.Placement( guest );
		if ( sent.PaintCode != "" || sent.Package != "" || sent.Free || sent.Avatar || sent.Up != 2f || sent.Item != guest.Item ) failures.Add( "What a guest sends carries more than placement and colours" );

		var nulls = new PicassoCosmetic();
		nulls.Paint.Finish = null;
		var into = new PicassoCosmetic();
		text.Copy( nulls, into );
		if ( into.Paint.Finish is null ) failures.Add( "A null finish was copied as null" );

		return failures;
	}
}
