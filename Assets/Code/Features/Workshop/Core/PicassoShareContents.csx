/// <summary>
/// Reading what a share holds, as text, without running it: search words out of a script or a list of names, and how
/// often a script makes each kind of layer. Engine-free.
/// </summary>
public sealed class PicassoShareContents
{
	// Words every script has, no use to search by
	string[] _common = new string[]
	{
		"var", "local", "function", "end", "then", "else", "elseif", "return", "true", "false", "new", "for", "while",
		"and", "not", "the", "nil", "break", "public", "void", "int", "float", "string", "bool", "math", "vector3",
		"color", "effect", "layer", "count", "size", "speed"
	};

	/// <summary>
	/// The distinct words (letters and digits, at least 3 long, lower case) of <paramref name="text"/>, common script
	/// words left out, added to <paramref name="words"/> (space separated) while it stays within <paramref name="most"/>
	/// characters; returns the words.
	/// </summary>
	public string AddWords( string words, string text, int most )
	{
		if ( string.IsNullOrEmpty( text ) ) return words ?? "";

		var found = words ?? "";
		var word = "";
		for ( int i = 0; i <= text.Length; i++ )
		{
			var c = i < text.Length ? text[i] : ' ';
			if ( char.IsLetterOrDigit( c ) )
			{
				word += char.ToLowerInvariant( c );
				continue;
			}
			if ( word.Length >= 3 && !IsCommon( word ) && !Has( found, word ) )
			{
				if ( found.Length + word.Length + 1 > most ) return found;
				found = found == "" ? word : found + " " + word;
			}
			word = "";
		}
		return found;
	}

	/// <summary>How many times <paramref name="source"/> calls <paramref name="name"/> (the name, then an opening bracket).</summary>
	public int Calls( string source, string name )
	{
		if ( string.IsNullOrEmpty( source ) ) return 0;
		var count = 0;
		var at = source.IndexOf( name + "(", System.StringComparison.Ordinal );
		while ( at >= 0 )
		{
			// Only the name itself: not the end of a longer one (MySprite)
			if ( at == 0 || !char.IsLetterOrDigit( source[at - 1] ) ) count++;
			at = source.IndexOf( name + "(", at + name.Length, System.StringComparison.Ordinal );
		}
		return count;
	}

	bool IsCommon( string word )
	{
		foreach ( var common in _common )
			if ( common == word ) return true;
		return false;
	}

	// Whether <paramref name="word"/> is a whole word of space-separated <paramref name="words"/>
	static bool Has( string words, string word )
	{
		var at = words.IndexOf( word, System.StringComparison.Ordinal );
		while ( at >= 0 )
		{
			var end = at + word.Length;
			if ( (at == 0 || words[at - 1] == ' ') && (end == words.Length || words[end] == ' ') ) return true;
			at = words.IndexOf( word, at + 1, System.StringComparison.Ordinal );
		}
		return false;
	}
}
