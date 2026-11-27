/// <summary>
/// The workshop's profanity check for names and descriptions, run by the host on publish and edit. Text is lowered,
/// leetspeak read as letters (0 o, 1 ! | i, 3 e, 4 @ a, 5 $ s, 7 + t, 8 b, 9 g), cut into words at anything else, and
/// each word compared whole against the list, as written and with repeated letters squeezed ("fuuuck"); runs of
/// single letters ("f u c k", "f.u.c.k") are joined into one word first. Whole words only, so "Scunthorpe", "class"
/// or "assassin" pass. Engine-free.
/// </summary>
public sealed class PicassoShareProfanity
{
	// Whole words; plurals and common endings are listed, not guessed
	string[] _words = new string[]
	{
		"fuck", "fucks", "fucked", "fucker", "fuckers", "fucking", "fuckin", "motherfucker", "motherfuckers", "fck", "fuk",
		"shit", "shits", "shitty", "bullshit", "shithead",
		"cunt", "cunts", "twat", "twats",
		"bitch", "bitches", "bastard", "bastards",
		"dick", "dicks", "dickhead", "cock", "cocks", "cocksucker", "prick", "pricks",
		"pussy", "pussies", "asshole", "assholes", "arsehole", "wanker", "wankers",
		"whore", "whores", "slut", "sluts",
		"nigger", "niggers", "nigga", "niggas", "faggot", "faggots", "fag", "fags",
		"retard", "retards", "retarded", "tranny", "trannies", "spic", "spics", "chink", "chinks", "kike", "kikes",
		"rape", "raped", "rapist", "nazi", "hitler", "porn", "porno"
	};

	/// <summary>Whether <paramref name="text"/> holds a listed word.</summary>
	public bool Finds( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return false;

		var word = "";
		var joined = "";
		for ( int i = 0; i <= text.Length; i++ )
		{
			var c = i < text.Length ? Letter( text[i] ) : ' ';
			if ( c != ' ' )
			{
				word += c;
				continue;
			}
			if ( word == "" ) continue;

			if ( Listed( word ) ) return true;
			// A single letter joins the run of single letters around it; a longer word ends that run
			if ( word.Length == 1 ) joined += word;
			else
			{
				if ( joined.Length > 1 && Listed( joined ) ) return true;
				joined = "";
			}
			word = "";
		}
		return joined.Length > 1 && Listed( joined );
	}

	bool Listed( string word )
	{
		if ( Is( word ) ) return true;
		var squeezed = Squeeze( word );
		return squeezed != word && Is( squeezed );
	}

	bool Is( string word )
	{
		foreach ( var listed in _words )
			if ( listed == word ) return true;
		return false;
	}

	// Repeated letters as one: "fuuuck" is "fuck" (and "assholle" "ashole", which the list doesn't need)
	static string Squeeze( string word )
	{
		var squeezed = "";
		for ( int i = 0; i < word.Length; i++ )
			if ( i == 0 || word[i] != word[i - 1] ) squeezed += word[i];
		return squeezed;
	}

	// The letter <paramref name="c"/> stands for, lower case; ' ' for none
	static char Letter( char c )
	{
		if ( c >= 'a' && c <= 'z' ) return c;
		if ( c >= 'A' && c <= 'Z' ) return (char)(c + 32);
		switch ( c )
		{
			case '0': return 'o';
			case '1': return 'i';
			case '!': return 'i';
			case '|': return 'i';
			case '3': return 'e';
			case '4': return 'a';
			case '@': return 'a';
			case '5': return 's';
			case '$': return 's';
			case '7': return 't';
			case '+': return 't';
			case '8': return 'b';
			case '9': return 'g';
		}
		return char.IsLetter( c ) ? char.ToLowerInvariant( c ) : ' ';
	}
}
