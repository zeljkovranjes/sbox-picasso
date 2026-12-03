/// <summary>
/// Engine-free checks of part props in skin code (<see cref="PicassoItemSkinSource"/>): a prop with its offset, angles
/// and scale written and read back the same; names matched in any case and kept as listed; an unknown prop, a prop on
/// the whole skin and bad values refused with a line; values clamped; the cap of props a skin; a part with a prop hides
/// and keeps its paint for the prop; the statements are the look, not the script; and Reset or Copy paint carry the prop.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoItemPropTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		RoundTrip( failures );
		Names( failures );
		Refused( failures );
		Clamped( failures );
		Cap( failures );
		LookNotScript( failures );
		Copies( failures );
		return failures;
	}

	static void Check( List<string> failures, bool ok, string what )
	{
		if ( !ok ) failures.Add( "Props: " + what );
	}

	static void RoundTrip( List<string> failures )
	{
		var look = new PicassoItemLook();
		var magazine = look.Part( "Magazine" );
		magazine.Prop = "Soda can";
		magazine.PropX = 0.5f;
		magazine.PropZ = -1.25f;
		magazine.PropYaw = 90f;
		magazine.PropRoll = -45f;
		magazine.PropScale = 1.5f;
		magazine.Colour = "#e11103";
		magazine.Glow = 0.4f;
		var code = new PicassoItemSkinSource();
		var first = code.Write( look );
		Check( failures, first.Contains( "Part( \"Magazine\" ).Prop = \"Soda can\";" ), "the prop isn't written: " + first );
		Check( failures, first.Contains( ".PropOffset = new Vector3( 0.5, 0, -1.25 );" ), "the offset isn't written as a Vector3: " + first );
		Check( failures, first.Contains( ".PropAngles = new Angles( 0, 90, -45 );" ), "the angles aren't written as Angles: " + first );
		var read = code.Read( first );
		Check( failures, code.Errors.Count == 0, "a prop skin read with errors: " + string.Join( "; ", code.Errors ) );
		var back = read.Find( "Magazine" );
		Check( failures, back is not null && back.Prop == "Soda can" && back.PropX == 0.5f && back.PropZ == -1.25f && back.PropYaw == 90f
			&& back.PropRoll == -45f && back.PropScale == 1.5f && back.Colour == "#e11103", "the prop lost something in the round trip" );
		Check( failures, code.Write( read ) == first, "round trip changed the code:\n" + first + "\n---\n" + code.Write( read ) );

		// A prop left in the middle, unturned and fitted writes one line
		var plain = new PicassoItemLook();
		plain.Part( "Grip" ).Prop = "Hotdog";
		var written = code.Write( plain );
		Check( failures, written == "Part( \"Grip\" ).Prop = \"Hotdog\";\n", "a plain prop should be one line: " + written );
	}

	static void Names( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( "Part( \"Magazine\" ).Prop = \"soda CAN\";\nPart( \"Grip\" ).Prop = \"models/citizen_props/coffeemug01.vmdl\";" );
		Check( failures, code.Errors.Count == 0, "listed names in any case or a listed path should read" );
		Check( failures, look.Find( "Magazine" )?.Prop == "Soda can", "a prop's name should be kept as listed" );
		Check( failures, look.Find( "Grip" )?.Prop == "Coffee mug", "a listed path should be kept as its name" );
		Check( failures, PicassoItemProps.PathOf( "Soda can" ) == "models/citizen_props/sodacan01.vmdl", "the soda can's path" );
		Check( failures, PicassoItemProps.PathOf( "models/evil/thing.vmdl" ) == "", "an unlisted path has no model" );
		Check( failures, PicassoItemProps.Find( "../../secret" ) == "", "an unlisted name is no prop" );

		var cleared = code.Read( "Part( \"Magazine\" ).Prop = \"\";" );
		Check( failures, code.Errors.Count == 0 && cleared.Find( "Magazine" ) is null, "an empty prop takes the prop away without a mistake" );
	}

	static void Refused( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( "Skin.Color = Color.Parse( \"#ffffff\" );\nPart( \"Magazine\" ).Prop = \"models/evil/thing.vmdl\";\nSkin.Prop = \"Soda can\";\nPart( \"Grip\" ).PropOffset = new Vector3( 1, 2 );\nPart( \"Grip\" ).PropAngles = new Vector3( 1, 2, 3 );\nPart( \"Grip\" ).PropScale = \"big\";" );
		// new Vector3 with two numbers isn't a plain value: that line is script, not a mistake
		var errors = new List<string>( code.Errors );
		Check( failures, errors.Count == 4, "four bad prop lines should be four mistakes, found " + errors.Count + ": " + string.Join( "; ", errors ) );
		Check( failures, code.ScriptOf( "Part( \"Grip\" ).PropOffset = new Vector3( 1, 2 );" ) != "", "new Vector3 with two numbers is script" );
		Check( failures, errors.Count > 0 && errors[0].StartsWith( "Line 2:" ), "the unknown prop's mistake names its line" );
		Check( failures, look.Find( "Magazine" ) is null, "an unknown prop isn't kept" );
		Check( failures, look.Whole.Prop == "" && look.Whole.Colour == "#ffffff", "the whole skin takes no prop, and the good line still counts" );
	}

	static void Clamped( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var look = code.Read( "Part( \"Magazine\" ).Prop = \"Crate\";\nPart( \"Magazine\" ).PropOffset = new Vector3( 500, -500, 3 );\nPart( \"Magazine\" ).PropAngles = new Angles( 270, -190, 720 );\nPart( \"Magazine\" ).PropScale = 99;" );
		var part = look.Find( "Magazine" );
		Check( failures, code.Errors.Count == 0 && part is not null, "out of range values read, clamped" );
		if ( part is null ) return;
		Check( failures, part.PropX == PicassoItemSkinSource.MaxPropOffset && part.PropY == -PicassoItemSkinSource.MaxPropOffset && part.PropZ == 3f, "the offset should be clamped to " + PicassoItemSkinSource.MaxPropOffset );
		Check( failures, part.PropPitch == -90f && part.PropYaw == 170f && part.PropRoll == 0f, "angles should be turned into -180 to 180, got " + part.PropPitch + " " + part.PropYaw + " " + part.PropRoll );
		Check( failures, part.PropScale == PicassoItemSkinSource.MaxPropScale, "the scale should be clamped" );
	}

	static void Cap( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i <= PicassoItemLook.MaxProps; i++ ) text.Append( "Part( \"Part " + i + "\" ).Prop = \"Coin\";\n" );
		// Setting a part's prop again isn't one more
		text.Append( "Part( \"Part 0\" ).Prop = \"Cube\";\n" );
		var look = code.Read( text.ToString() );
		Check( failures, look.PropCount() == PicassoItemLook.MaxProps, "a skin should hold at most " + PicassoItemLook.MaxProps + " props, held " + look.PropCount() );
		Check( failures, code.Errors.Count == 1 && code.Errors[0].StartsWith( "Line " + (PicassoItemLook.MaxProps + 1) + ":" ), "the prop past the cap should be one mistake on its line: " + string.Join( "; ", code.Errors ) );
		Check( failures, look.Find( "Part 0" )?.Prop == "Cube", "a part's prop can be changed at the cap" );
	}

	static void LookNotScript( List<string> failures )
	{
		var code = new PicassoItemSkinSource();
		var source = "Part( \"Magazine\" ).Prop = \"Soda can\";\nPart( \"Magazine\" ).PropOffset = new Vector3( 0, 0, 1 );\nPart( \"Magazine\" ).PropAngles = new Angles( 0, 90, 0 );\n";
		Check( failures, code.ScriptOf( source ) == "", "prop statements are the look, not script" );
		var look = code.Read( source );
		var part = look.Find( "Magazine" );
		Check( failures, look.HasParts && part is not null && part.Hides && !part.Hidden, "a part with a prop isn't drawn, without being Hidden" );
		var rewritten = code.Rewrite( source + "var t = 0;\n", look );
		Check( failures, rewritten.Contains( ".PropOffset = new Vector3( 0, 0, 1 );" ) && rewritten.Contains( "var t = 0;" ), "a rewrite keeps the prop and the script" );
	}

	static void Copies( List<string> failures )
	{
		var paint = new PicassoItemPaint();
		paint.Prop = "Wheel";
		paint.PropY = 2f;
		paint.PropScale = 0.5f;
		var copy = new PicassoItemPaint();
		copy.CopyLook( paint );
		Check( failures, copy.Prop == "Wheel" && copy.PropY == 2f && copy.PropScale == 0.5f, "copy paint carries the prop" );
		var merged = new PicassoItemPaint();
		var whole = new PicassoItemPaint();
		whole.Colour = "#ffcc00";
		merged.Merge( paint, whole );
		Check( failures, merged.Prop == "Wheel" && merged.PropY == 2f, "a part's prop survives merging over the whole" );
		paint.Reset();
		Check( failures, paint.Prop == "" && paint.PropY == 0f && !paint.HasLook, "reset takes the prop away" );
	}
}
