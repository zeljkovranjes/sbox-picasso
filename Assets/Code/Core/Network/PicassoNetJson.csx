/// <summary>
/// JSON as it goes over the network: the same JSON with the layout whitespace between tokens taken out (strings,
/// numbers and every value untouched), so any JSON reader reads it as before and older indented text still reads.
/// Big strings (base64 pictures, scripts) are copied whole, not walked a character at a time.
/// </summary>
public static class PicassoNetJson
{
	/// <summary>
	/// <paramref name="json"/> without the whitespace between its tokens; text that isn't a JSON object or array (""
	/// included) comes back as it is. Already compact text comes back unchanged.
	/// </summary>
	public static string Compact( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return json ?? "";
		var first = json[0];
		if ( first != '{' && first != '[' ) return json;

		var built = new System.Text.StringBuilder( json.Length );
		var length = json.Length;
		var i = 0;
		while ( i < length )
		{
			var c = json[i];
			if ( c == '"' )
			{
				var end = StringEnd( json, i );
				built.Append( json.Substring( i, end - i + 1 ) );
				i = end + 1;
				continue;
			}
			if ( c != ' ' && c != '\n' && c != '\r' && c != '\t' ) built.Append( c );
			i++;
		}
		return built.Length == length ? json : built.ToString();
	}

	// The closing quote of the string opened at <paramref name="open"/> (a quote after an odd run of backslashes is
	// escaped); the last character when it never closes
	static int StringEnd( string json, int open )
	{
		var at = open + 1;
		while ( true )
		{
			var quote = json.IndexOf( '"', at );
			if ( quote < 0 ) return json.Length - 1;
			var slashes = 0;
			for ( int k = quote - 1; k > open && json[k] == '\\'; k-- ) slashes++;
			if ( slashes % 2 == 0 ) return quote;
			at = quote + 1;
		}
	}
}
