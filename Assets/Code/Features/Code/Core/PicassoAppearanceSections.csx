/// <summary>
/// The parts of appearance code a page opens it at ("look", "cosmetics", "paint", "effects", "weapons"): where each
/// part's heading comment (as <see cref="PicassoAppearanceWriter"/> writes it) stands, a heading with a hint to add
/// when the appearance has nothing in that part yet, and mistakes in plain words. Engine-free.
/// </summary>
public static class PicassoAppearanceSections
{
	/// <summary>The heading comment's start for <paramref name="focus"/>; "" for an unknown part (the top).</summary>
	public static string Heading( string focus )
	{
		switch ( focus ?? "" )
		{
			case "look": return "// Look";
			case "cosmetics": return "// Cosmetics";
			case "paint": return "// Paint";
			case "effects": return "// Effects";
			case "weapons": return "// Weapons";
			case "viewmodel": return "// View model";
		}
		return "";
	}

	/// <summary>The line (from 1) of <paramref name="focus"/>'s heading in <paramref name="code"/>; 0 when it has none.</summary>
	public static int LineOf( string code, string focus )
	{
		var heading = Heading( focus );
		if ( heading == "" || code is null ) return 0;

		var line = 1;
		var start = 0;
		while ( start <= code.Length )
		{
			if ( string.CompareOrdinal( code, start, heading, 0, heading.Length ) == 0 ) return line;
			var end = code.IndexOf( '\n', start );
			if ( end < 0 ) break;
			start = end + 1;
			line++;
		}
		return 0;
	}

	/// <summary>
	/// <paramref name="code"/> with <paramref name="focus"/>'s heading and a commented example after it when the code has
	/// no such part yet (nothing worn there); unchanged otherwise. The added lines are comments: they read as nothing.
	/// </summary>
	public static string WithPart( string code, string focus )
	{
		code = code ?? "";
		var hint = Hint( focus );
		if ( hint == "" || LineOf( code, focus ) > 0 ) return code;
		if ( code.Length > 0 && !code.EndsWith( "\n" ) ) code += "\n";
		return code + "\n" + hint;
	}

	// The heading and example for a part with nothing in it
	static string Hint( string focus )
	{
		switch ( focus ?? "" )
		{
			case "look": return "// Look: nothing set yet, your avatar's own. For example:\n// Look.Morph( \"mouthSmile_L\", 0.4 );\n// Look.Colour( \"chest\", Finish.Gold, 0.12, 0.8 );\n";
			case "cosmetics": return "// Cosmetics: none worn yet. For example:\n// var hat = Wear( \"models/citizen_clothes/hat/beanie/beanie.clothing\" );\n// hat.Colour( Finish.Chrome, 0.7, 1 );\n";
			case "paint": return "// Paint: nothing painted yet. Paint on your character in the Paint section; it shows here as pictures.\n";
			case "effects": return "// Effects: none worn yet. For example:\n// Effects.Wear( \"Halo\" );\n";
			case "weapons": return "// Weapons: no skins in use yet. For example:\n// Weapon( \"weapons/pistol/w_pistol.vmdl\" ).Skin( \"Gold rush\" );\n";
			case "viewmodel": return "// View model: the game's own. For example:\n// ViewModel.Fov = 68;\n// ViewModel.Offset = new Vector3( 0, 2, -1 );\n// Weapon( \"weapons/m4a1/w_m4a1.vmdl\" ).ViewModel.Scale = 0.9;\n";
		}
		return "";
	}

	/// <summary>A mistake in plain words with where it is: "Line 3, column 18: …"; "" for none.</summary>
	public static string Describe( PicassoFxError error )
	{
		if ( error is null ) return "";
		if ( error.Line <= 0 ) return error.Message ?? "";
		return error.Column > 0 ? $"Line {error.Line}, column {error.Column}: {error.Message}" : $"Line {error.Line}: {error.Message}";
	}

	/// <summary>The first of <paramref name="errors"/> in plain words, with how many more there are.</summary>
	public static string Summary( List<PicassoFxError> errors )
	{
		if ( errors is null || errors.Count == 0 ) return "";
		var first = Describe( errors[0] );
		if ( errors.Count == 1 ) return first;
		var more = errors.Count - 1;
		return first + $"  (and {more} more mistake{(more == 1 ? "" : "s")})";
	}
}
