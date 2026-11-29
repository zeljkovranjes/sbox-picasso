/// <summary>
/// The player-written text inside a shared item, read as the server reads it (rules.ts <c>namesIn</c> and
/// <c>codeIn</c>): every string under a name-like key (name, title, label, text, description, caption, tag, tags) and
/// code under "Source" or "Code" (a skin's sticker designs, <c>Designs: [{ "Name", "Code" }]</c>), reading on into JSON
/// kept as a string under an effects, paint or look key. Paint layers, pictures and other data stay out, so their
/// base64 is never read as words. Text that isn't JSON (a view model's code) is read whole. Engine-free: the JSON is
/// scanned, not parsed into objects.
/// </summary>
public sealed class PicassoShareWritten
{
	const int Deepest = 8;
	const int LongestName = 200;

	System.Text.StringBuilder _string = new System.Text.StringBuilder();
	// Where the string read last ended (just past its closing quote)
	int _end;

	/// <summary>The texts the last <see cref="Read"/> found, in the item's order.</summary>
	public List<string> Texts { get; private set; } = new List<string>();

	/// <summary>Reads <paramref name="item"/> and returns its player-written texts (<see cref="Texts"/>).</summary>
	public List<string> Read( string item )
	{
		Texts.Clear();
		if ( string.IsNullOrWhiteSpace( item ) ) return Texts;
		var first = item.TrimStart();
		if ( first[0] != '{' && first[0] != '[' ) Texts.Add( item );
		else Scan( item, 0 );
		return Texts;
	}

	// Every string in the JSON, each either a key (a colon follows) or a value; a value is kept when the key just
	// before it is one of the written ones
	void Scan( string json, int depth )
	{
		if ( depth > Deepest ) return;
		string key = null;
		var i = 0;
		while ( i < json.Length )
		{
			if ( json[i] != '"' )
			{
				// Anything else after a key (a number, an object, a list) means that key's value isn't a string
				if ( key is not null && !char.IsWhiteSpace( json[i] ) && json[i] != ':' ) key = null;
				i++;
				continue;
			}
			var text = ReadString( json, i );
			i = _end;
			var next = i;
			while ( next < json.Length && char.IsWhiteSpace( json[next] ) ) next++;
			if ( next < json.Length && json[next] == ':' )
			{
				key = text.ToLowerInvariant();
				i = next + 1;
				continue;
			}
			if ( key is not null ) Value( key, text, depth );
			key = null;
		}
	}

	void Value( string key, string text, int depth )
	{
		if ( text.Trim() == "" ) return;
		if ( key == "source" || key == "code" ) Texts.Add( text );
		else if ( Named( key ) ) Texts.Add( text.Length > LongestName ? text.Substring( 0, LongestName ) : text );
		else if ( text.TrimStart().StartsWith( "{" ) && (key.Contains( "effects" ) || key.Contains( "paint" ) || key.Contains( "look" )) )
			Scan( text, depth + 1 );
	}

	// The string starting at the quote at <paramref name="at"/>, its escapes read; <see cref="_end"/> is past its end
	string ReadString( string json, int at )
	{
		_string.Clear();
		var i = at + 1;
		while ( i < json.Length && json[i] != '"' )
		{
			var c = json[i];
			if ( c != '\\' || i + 1 >= json.Length )
			{
				_string.Append( c );
				i++;
				continue;
			}
			var e = json[i + 1];
			i += 2;
			if ( e == 'n' ) _string.Append( '\n' );
			else if ( e == 't' ) _string.Append( '\t' );
			else if ( e == 'r' ) _string.Append( '\r' );
			else if ( e == 'b' ) _string.Append( '\b' );
			else if ( e == 'f' ) _string.Append( '\f' );
			else if ( e == 'u' && i + 4 <= json.Length && Hex( json, i ) >= 0 )
			{
				_string.Append( (char)Hex( json, i ) );
				i += 4;
			}
			else _string.Append( e );
		}
		_end = i + 1;
		return _string.ToString();
	}

	// The four hex digits at <paramref name="at"/>, or -1 when they aren't
	static int Hex( string text, int at )
	{
		var value = 0;
		for ( int i = at; i < at + 4; i++ )
		{
			var c = char.ToLowerInvariant( text[i] );
			var digit = c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : -1;
			if ( digit < 0 ) return -1;
			value = value * 16 + digit;
		}
		return value;
	}

	static bool Named( string key ) => key == "name" || key == "title" || key == "label" || key == "text" || key == "description"
		|| key == "caption" || key == "tag" || key == "tags";
}
