/// <summary>
/// Engine-free checks of the network's JSON compaction: indented (older) sections come out compact, strings keep their
/// spaces, escapes and quotes, compact text comes back as it is, and text that isn't JSON is left alone.
/// </summary>
public static class PicassoNetJsonTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// An indented section, as Json.Serialize writes it and older clients sent it
		var indented = "{\n  \"Character\": \"models/citizen_human/human.vmdl\",\n  \"Look\": {\n    \"Morphs\": [],\n    \"Paints\": [\n      {\n        \"Part\": \"chest\",\n        \"Hue\": 0.5,\n        \"Tint\": 0.9\n      }\n    ]\n  }\n}";
		var compact = "{\"Character\":\"models/citizen_human/human.vmdl\",\"Look\":{\"Morphs\":[],\"Paints\":[{\"Part\":\"chest\",\"Hue\":0.5,\"Tint\":0.9}]}}";
		Check( failures, "indented section", PicassoNetJson.Compact( indented ), compact );

		// Round trip: compacting compact text changes nothing (and gives the same string back)
		var again = PicassoNetJson.Compact( compact );
		Check( failures, "compact again", again, compact );
		if ( !object.ReferenceEquals( again, compact ) ) failures.Add( "Compact text was copied instead of handed back" );

		// Strings keep everything: spaces, tabs as escapes, escaped quotes and backslashes, braces, unicode
		var strings = "{ \"Source\" : \"Skin.Color = Color.Parse( \\\"#20d060\\\" );\\n\\tPart( \\\"A B\\\" ) { } [ ]\",\n \"Path\": \"C:\\\\x\\\\\", \"Name\": \"héllo  wörld\" }";
		var stringsCompact = "{\"Source\":\"Skin.Color = Color.Parse( \\\"#20d060\\\" );\\n\\tPart( \\\"A B\\\" ) { } [ ]\",\"Path\":\"C:\\\\x\\\\\",\"Name\":\"héllo  wörld\"}";
		Check( failures, "strings", PicassoNetJson.Compact( strings ), stringsCompact );

		// A nested JSON section carried as a string (stickers in cosmetics) is left as it was sent
		var nested = "{\n  \"Stickers\": \"{\\n  \\\"Placements\\\": []\\n}\"\n}";
		Check( failures, "nested JSON string", PicassoNetJson.Compact( nested ), "{\"Stickers\":\"{\\n  \\\"Placements\\\": []\\n}\"}" );

		// A long base64 picture (a paint layer) survives whole
		var png = new System.Text.StringBuilder();
		for ( int i = 0; i < 4000; i++ ) png.Append( "iVBO+/w=" );
		var picture = "{\n  \"Layers\": [\n    {\n      \"Key\": \"body\",\n      \"Png\": \"" + png + "\"\n    }\n  ]\n}";
		Check( failures, "picture", PicassoNetJson.Compact( picture ), "{\"Layers\":[{\"Key\":\"body\",\"Png\":\"" + png + "\"}]}" );

		// Arrays, numbers, literals, Windows line ends
		Check( failures, "array", PicassoNetJson.Compact( "[\r\n 1 ,\r\n -2.5e3 , true, null, \"a b\" ]" ), "[1,-2.5e3,true,null,\"a b\"]" );

		// Not JSON, empty and null: unchanged ("" stays "", meaning none)
		Check( failures, "empty", PicassoNetJson.Compact( "" ), "" );
		Check( failures, "null", PicassoNetJson.Compact( null ), "" );
		Check( failures, "not JSON", PicassoNetJson.Compact( " hello world " ), " hello world " );

		// A string that never closes (a cut text) keeps its end and doesn't throw
		Check( failures, "unclosed", PicassoNetJson.Compact( "{ \"a\": \"b c" ), "{\"a\":\"b c" );
		return failures;
	}

	static void Check( List<string> failures, string what, string got, string want )
	{
		if ( got != want ) failures.Add( $"{what}: got {Shorten( got )}, want {Shorten( want )}" );
	}

	static string Shorten( string text ) => text is null ? "null" : text.Length > 120 ? text.Substring( 0, 120 ) + "…" : text;
}
