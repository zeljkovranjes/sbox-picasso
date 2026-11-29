/// <summary>
/// The client's courtesy check for addresses in what a player types or shares (owner, 2026-11-27: no link of any kind,
/// anywhere), with the server's own data (<see cref="PicassoLinkWords"/>, generated from the server's lists) and rules
/// (the server's rules.ts <c>linked</c>; the server checks everything again and decides). The text is read folded:
/// compatibility forms (fullwidth, maths letters, circled letters) to plain ones, invisible characters and combining
/// marks dropped, look-alike letters and accents to Latin, lower case, every dot-like mark a dot; runs of single
/// characters joined ("e x a m p l e . c o m"); spelled-out and bracketed dots read as dots ("example dot com",
/// "example[.]com", "name(at)example(dot)org"). Then any scheme ("https://", "steam://", "mailto:"), "www.", an IPv4 or
/// IPv6 address, "discord gg/x", or a host ending in a top-level domain ("example.com", "example.c0m", "t.me") is an
/// address. Top-level domains that are ordinary words ("skin.It rocks", "this.is") count only with more to show it: a
/// scheme or "//", "www.", a path or port after it, an "@" before it, a third label, or a known short-link host.
/// <see cref="FlagsCode"/> reads code (effect scripts, appearance code, an item's paths): there "//" starts a comment
/// and members are read with dots, so neither counts, and numbers ("0.4f") never do. Check on change, not per frame.
/// Its tables are made on the first check, not when it is made: a check never used costs nothing.
/// </summary>
public sealed class PicassoLinks
{
	public const string Message = "Links aren't allowed: remove it to post.";

	HashSet<string> _tlds = new HashSet<string>();
	HashSet<string> _wordy = new HashSet<string>();
	HashSet<string> _hosts = new HashSet<string>();
	List<string> _dotWords = new List<string>();
	List<string> _pathTlds = new List<string>();
	string _dots = "";
	Dictionary<char, char> _look = new Dictionary<char, char>();
	Dictionary<char, char> _leet = new Dictionary<char, char>();
	// Reused between checks: the words of the text, and the labels of one host
	List<string> _words = new List<string>();
	List<string> _labels = new List<string>();
	// The words the tables are made from on the first check (null once made); null given: the built-in ones
	PicassoLinkWords _source;
	bool _built;

	/// <summary>A check with <paramref name="words"/> (null: <see cref="PicassoLinkWords"/>' own, made on the first check).</summary>
	public PicassoLinks( PicassoLinkWords words )
	{
		_source = words;
	}

	// The tables, folded as the text is (the look-alikes and dots first: folding reads them)
	void Build()
	{
		_built = true;
		var words = _source ?? new PicassoLinkWords();
		_source = null;
		_dots = words.Dots;
		var lookCount = Math.Min( words.LookFrom.Length, words.LookTo.Length );
		for ( int i = 0; i < lookCount; i++ )
		{
			if ( words.LookFrom[i].Length == 0 || words.LookTo[i].Length == 0 ) continue;
			if ( !_look.ContainsKey( words.LookFrom[i][0] ) ) _look[words.LookFrom[i][0]] = words.LookTo[i][0];
		}
		var leetCount = Math.Min( words.LeetFrom.Length, words.LeetTo.Length );
		for ( int i = 0; i < leetCount; i++ )
			if ( !_leet.ContainsKey( words.LeetFrom[i] ) ) _leet[words.LeetFrom[i]] = words.LeetTo[i];
		foreach ( var tld in words.Tlds ) _tlds.Add( Folded( tld ) );
		foreach ( var tld in words.Wordy ) _wordy.Add( Folded( tld ) );
		foreach ( var host in words.Hosts ) _hosts.Add( Folded( host ) );
		foreach ( var word in words.DotWords ) _dotWords.Add( word );
		foreach ( var tld in words.PathTlds ) _pathTlds.Add( tld );
	}

	/// <summary>Whether <paramref name="text"/> (a name, a description, a review, a reply) holds an address of any kind.</summary>
	public bool Flags( string text ) => Finds( text, false );

	/// <summary>
	/// Whether a shared item (its JSON, or a view model's code) holds an address anywhere: names, code, paths and keys,
	/// read as code, with JSON escapes ("\u002e") read as the characters they stand for, as the game reads it parsed.
	/// </summary>
	public bool FlagsItem( string item ) => Finds( Unescaped( item ), true );

	static string Unescaped( string json )
	{
		if ( string.IsNullOrEmpty( json ) || json.IndexOf( "\\u", StringComparison.Ordinal ) < 0 ) return json ?? "";
		var built = new System.Text.StringBuilder( json.Length );
		for ( int i = 0; i < json.Length; i++ )
		{
			var value = json[i] == '\\' && i + 5 < json.Length && json[i + 1] == 'u' ? Hex( json, i + 2 ) : -1;
			if ( value < 0 )
			{
				built.Append( json[i] );
				continue;
			}
			built.Append( (char)value );
			i += 5;
		}
		return built.ToString();
	}

	// The four hex digits at <paramref name="at"/>; -1 when they aren't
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

	/// <summary>Whether <paramref name="code"/> (a script, appearance code, an item's text and paths) holds an address.</summary>
	public bool FlagsCode( string code ) => Finds( code, true );

	bool Finds( string text, bool code )
	{
		if ( string.IsNullOrEmpty( text ) ) return false;
		if ( !_built ) Build();
		var s = Form( text );
		if ( Scheme( s, code ) ) return true;
		if ( s.Contains( "mailto:" ) || s.Contains( "magnet:" ) || s.Contains( "javascript:" ) ) return true;
		if ( Www( s ) || (!code && PathTld( s )) ) return true;
		return Ipv4( s ) || Ipv6( s, code ) || Host( s, code );
	}

	// The text folded, one character at a time
	string Folded( string text )
	{
		var normal = text.Normalize( System.Text.NormalizationForm.FormKC );
		var built = new System.Text.StringBuilder( normal.Length );
		for ( int i = 0; i < normal.Length; i++ )
		{
			var c = normal[i];
			if ( Dropped( c ) ) continue;
			if ( _dots.IndexOf( c ) >= 0 ) built.Append( '.' );
			else if ( char.IsWhiteSpace( c ) ) built.Append( ' ' );
			else
			{
				var lower = char.ToLowerInvariant( c );
				if ( _look.ContainsKey( lower ) ) built.Append( _look[lower] );
				else if ( lower > '\u007F' && char.IsLetter( lower ) ) built.Append( Base( lower ) );
				else built.Append( lower );
			}
		}
		return built.ToString();
	}

	// An accented letter as its base letter, then through the look-alikes
	char Base( char c )
	{
		var decomposed = c.ToString().Normalize( System.Text.NormalizationForm.FormD );
		if ( decomposed.Length < 2 || decomposed[0] == c ) return c;
		return _look.ContainsKey( decomposed[0] ) ? _look[decomposed[0]] : decomposed[0];
	}

	// The text as the check reads it, with a space at each end
	string Form( string text )
	{
		_words.Clear();
		var run = "";
		foreach ( var word in Folded( text ).Split( ' ' ) )
		{
			if ( word == "" ) continue;
			if ( word.Length == 1 )
			{
				run += word;
				continue;
			}
			if ( run != "" ) _words.Add( run );
			run = "";
			_words.Add( word );
		}
		if ( run != "" ) _words.Add( run );
		var s = " " + string.Join( " ", _words ) + " ";
		s = Bracketed( s, "[", "]" );
		s = Bracketed( s, "(", ")" );
		s = Bracketed( s, "{", "}" );
		foreach ( var word in _dotWords ) s = s.Replace( " " + word + " ", " . " );
		return s.Replace( " . ", "." ).Replace( " .", "." ).Replace( " @ ", "@" );
	}

	string Bracketed( string s, string open, string close )
	{
		s = s.Replace( open + " ", open ).Replace( " " + close, close ).Replace( open + "." + close, "." );
		foreach ( var word in _dotWords ) s = s.Replace( open + word + close, "." );
		return s.Replace( open + "at" + close, "@" ).Replace( open + "@" + close, "@" );
	}

	// "https://x", "steam://x"; in text also "http : //x"
	static bool Scheme( string s, bool code )
	{
		for ( int at = s.IndexOf( "//", StringComparison.Ordinal ); at >= 0; at = s.IndexOf( "//", at + 1, StringComparison.Ordinal ) )
		{
			if ( at + 2 >= s.Length || char.IsWhiteSpace( s[at + 2] ) ) continue;
			var i = at - 1;
			if ( !code && i >= 0 && s[i] == ' ' ) i--;
			if ( i < 0 || s[i] != ':' ) continue;
			i--;
			if ( !code && i >= 0 && s[i] == ' ' ) i--;
			if ( i >= 0 && char.IsLetterOrDigit( s[i] ) ) return true;
		}
		return false;
	}

	static bool Www( string s )
	{
		for ( int at = s.IndexOf( "www.", StringComparison.Ordinal ); at >= 0; at = s.IndexOf( "www.", at + 1, StringComparison.Ordinal ) )
			if ( at + 4 < s.Length && char.IsLetterOrDigit( s[at + 4] ) ) return true;
		return false;
	}

	// "discord gg/abc"
	bool PathTld( string s )
	{
		foreach ( var tld in _pathTlds )
		{
			var find = " " + tld;
			for ( int at = s.IndexOf( find, StringComparison.Ordinal ); at >= 0; at = s.IndexOf( find, at + 1, StringComparison.Ordinal ) )
			{
				var i = at + find.Length;
				if ( i < s.Length && s[i] == ' ' ) i++;
				if ( i >= s.Length || s[i] != '/' ) continue;
				i++;
				if ( i < s.Length && s[i] == ' ' ) i++;
				if ( i < s.Length && char.IsLetterOrDigit( s[i] ) ) return true;
			}
		}
		return false;
	}

	// Four numbers up to 255 with dots between, not part of a longer number
	static bool Ipv4( string s )
	{
		for ( int start = 0; start < s.Length; start++ )
		{
			if ( !char.IsDigit( s[start] ) || (start > 0 && (char.IsDigit( s[start - 1] ) || s[start - 1] == '.')) ) continue;
			var i = start;
			var parts = 0;
			while ( parts < 4 )
			{
				var from = i;
				var value = 0;
				while ( i < s.Length && s[i] >= '0' && s[i] <= '9' && i - from < 4 )
				{
					value = value * 10 + (s[i] - '0');
					i++;
				}
				if ( i == from || i - from > 3 || value > 255 ) break;
				parts++;
				if ( parts == 4 ) break;
				if ( i >= s.Length || s[i] != '.' ) break;
				i++;
			}
			if ( parts < 4 || (i < s.Length && char.IsDigit( s[i] )) ) continue;
			if ( i + 1 < s.Length && s[i] == '.' && char.IsDigit( s[i + 1] ) ) continue;
			return true;
		}
		return false;
	}

	// Hex groups with colons: all eight, or (in text) shortened with "::"
	static bool Ipv6( string s, bool code )
	{
		var i = 0;
		while ( i < s.Length )
		{
			if ( !Hexy( s[i] ) )
			{
				i++;
				continue;
			}
			var start = i;
			while ( i < s.Length && Hexy( s[i] ) ) i++;
			if ( (start > 0 && Joins( s[start - 1] )) || (i < s.Length && Joins( s[i] )) ) continue;
			var run = s.Substring( start, i - start );
			var groups = run.Split( ':' );
			if ( groups.Length < 3 || run.Contains( ":::" ) ) continue;
			var filled = 0;
			var fits = true;
			foreach ( var group in groups )
			{
				if ( group.Length > 4 ) fits = false;
				if ( group != "" ) filled++;
			}
			if ( fits && (filled == 8 || (!code && run.Contains( "::" ) && filled >= 2)) ) return true;
		}
		return false;
	}

	static bool Hexy( char c ) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || c == ':';

	static bool Joins( char c ) => char.IsLetterOrDigit( c ) || c == ':' || c == '_';

	static bool LabelChar( char c ) => char.IsLetterOrDigit( c ) || c == '-';

	// Every run of labels and dots; within it, each stretch of two or more labels with single dots between
	bool Host( string s, bool code )
	{
		var i = 0;
		while ( i < s.Length )
		{
			if ( !LabelChar( s[i] ) )
			{
				i++;
				continue;
			}
			var end = i;
			while ( end < s.Length && (LabelChar( s[end] ) || s[end] == '.') ) end++;
			_labels.Clear();
			var first = i;
			var last = i;
			var label = i;
			for ( int at = i; at <= end; at++ )
			{
				if ( at < end && s[at] != '.' ) continue;
				if ( at > label )
				{
					if ( _labels.Count == 0 ) first = label;
					_labels.Add( s.Substring( label, at - label ) );
					last = at;
				}
				else
				{
					if ( _labels.Count >= 2 && Stretch( s, first, last, code ) ) return true;
					_labels.Clear();
				}
				label = at + 1;
			}
			if ( _labels.Count >= 2 && Stretch( s, first, last, code ) ) return true;
			i = end;
		}
		return false;
	}

	// The labels in _labels, from first to last (exclusive) in s: a host when one of them is a TLD
	bool Stretch( string s, int first, int last, bool code )
	{
		var before = s.Substring( Math.Max( 0, first - 2 ), first - Math.Max( 0, first - 2 ) );
		var after = s.Substring( last, Math.Min( 2, s.Length - last ) );
		var word = false;
		var named = true;
		for ( int k = 1; k < _labels.Count; k++ )
		{
			word = word || HasLetter( _labels[k - 1] );
			named = named && HasLetterOrDigit( _labels[k - 1] );
			var tld = Tld( _labels[k], word );
			if ( !named || !_tlds.Contains( tld ) ) continue;
			if ( !_wordy.Contains( tld ) ) return true;
			if ( before.EndsWith( "@" ) || _labels[0] == "www" || _hosts.Contains( _labels[k - 1] + "." + tld ) ) return true;
			if ( !code && (before == "//" || k >= 2) ) return true;
			if ( k == _labels.Count - 1 && after.Length == 2 && ((after[0] == '/' && char.IsLetterOrDigit( after[1] )) || (after[0] == ':' && char.IsDigit( after[1] ))) ) return true;
		}
		return false;
	}

	// A label as a TLD: "" without a letter; leetspeak digits read as letters only after a word ("example.c0m", not "0.4f")
	string Tld( string label, bool afterWord )
	{
		if ( !HasLetter( label ) ) return "";
		if ( !afterWord ) return label;
		var built = new System.Text.StringBuilder( label.Length );
		for ( int i = 0; i < label.Length; i++ )
		{
			var c = label[i];
			built.Append( c >= '0' && c <= '9' && _leet.ContainsKey( c ) ? _leet[c] : c );
		}
		return built.ToString();
	}

	static bool HasLetter( string text )
	{
		for ( int i = 0; i < text.Length; i++ )
			if ( char.IsLetter( text[i] ) ) return true;
		return false;
	}

	static bool HasLetterOrDigit( string text )
	{
		for ( int i = 0; i < text.Length; i++ )
			if ( char.IsLetterOrDigit( text[i] ) ) return true;
		return false;
	}

	// Invisible format characters (zero-width, direction marks, soft hyphen, variation selectors) and combining marks
	static bool Dropped( char c )
	{
		if ( c == '\u00AD' || c == '\u034F' || c == '\u061C' || c == '\u180E' || c == '\uFEFF' || c == '\u0488' || c == '\u0489' ) return true;
		if ( c >= '\u200B' && c <= '\u200F' ) return true;
		if ( c >= '\u202A' && c <= '\u202E' ) return true;
		if ( c >= '\u2060' && c <= '\u206F' ) return true;
		if ( c >= '\uFE00' && c <= '\uFE0F' ) return true;
		if ( c >= '\u0300' && c <= '\u036F' ) return true;
		if ( c >= '\u1AB0' && c <= '\u1AFF' ) return true;
		if ( c >= '\u1DC0' && c <= '\u1DFF' ) return true;
		if ( c >= '\u20D0' && c <= '\u20FF' ) return true;
		return c >= '\uFE20' && c <= '\uFE2F';
	}
}
