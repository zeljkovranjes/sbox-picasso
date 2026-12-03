/// <summary>
/// The client's courtesy check of what a player types for others to read (share names and descriptions, reviews, inbox
/// replies, display names), with the server's own word list and rules (<see cref="PicassoProfanityWords"/>, generated
/// from the server's list): fullwidth letters folded to ASCII, zero-width, format and combining characters dropped,
/// lower-cased, accents stripped in every script, leetspeak and look-alike letters mapped, every other non-letter splits words; each word is checked as
/// written and, as a whole word, with repeated letters squeezed ("fuuuck"), and runs of single letters join into one word ("f u c k",
/// "f.u.c.k"); a word masked with <c>*</c> inside or at its end ("sh*t", "f***") matches any listed word of its length.
/// Whole words, so "classic", "assassin" and "Scunthorpe" pass; a few stems are also caught at the start or
/// end of a longer word ("dogshit"), and entries in scripts written without spaces (Chinese, Japanese, Korean) anywhere
/// in the text (fullwidth folded, invisible characters dropped, nothing else changed). Mirrors the server's rules.ts
/// (2026-11-27.3): an allow list ("shitake"), "v" for "u" ("pvta"), leetspeak marks ending a word read as punctuation
/// too ("self!!"), short pieces joined into the strong words ("fu ck"), listed words of 4+ letters inside a run of single
/// letters ("y o u f u c k"), whole phrases ("kill yourself"), and <see cref="ClaimsStaff"/> for display names.
/// The list's own words go through the same fold. Every listed word is refused in every field (owner, 2026-11-27: no
/// curse words anywhere, reviews included). The server checks everything again; this only spares a round trip. Check
/// on change (debounced), not per frame.
/// </summary>
public sealed class PicassoProfanity
{
	HashSet<string> _listed = new HashSet<string>();
	List<string> _listedWords = new List<string>();
	List<string> _stems = new List<string>();
	List<string> _anywhere = new List<string>();
	HashSet<string> _allowed = new HashSet<string>();
	// The words the workshop's staff let through (the server's allow list, Allow), folded as text is
	HashSet<string> _staffAllowed = new HashSet<string>();
	HashSet<string> _joined = new HashSet<string>();
	List<string> _long = new List<string>();
	List<string> _phrases = new List<string>();
	HashSet<string> _staff = new HashSet<string>();
	Dictionary<char, char> _map = new Dictionary<char, char>();
	HashSet<char> _leet = new HashSet<char>();
	// Reused between checks: the folded word being read, and each word with its trailing marks and place in the text
	System.Text.StringBuilder _word = new System.Text.StringBuilder();
	List<string> _words = new List<string>();
	List<int> _marks = new List<int>();
	List<int> _starts = new List<int>();
	List<int> _ends = new List<int>();

	/// <summary>Where the last flagged word starts in the text checked (-1 when none).</summary>
	public int FlaggedStart { get; private set; } = -1;

	/// <summary>How long the last flagged word is in the text checked (0 when none).</summary>
	public int FlaggedLength { get; private set; }

	public PicassoProfanity( PicassoProfanityWords words )
	{
		var lookCount = Math.Min( words.LookFrom.Length, words.LookTo.Length );
		for ( int i = 0; i < lookCount; i++ )
		{
			if ( words.LookFrom[i].Length == 0 || words.LookTo[i].Length == 0 ) continue;
			var from = words.LookFrom[i][0];
			if ( !_map.ContainsKey( from ) ) _map[from] = words.LookTo[i][0];
		}
		var leetCount = Math.Min( words.LeetFrom.Length, words.LeetTo.Length );
		for ( int i = 0; i < leetCount; i++ )
		{
			var from = words.LeetFrom[i];
			if ( !char.IsDigit( from ) ) _leet.Add( from );
			if ( !_map.ContainsKey( from ) ) _map[from] = words.LeetTo[i];
		}

		// The lists as the text will be read: folded the same way, letters only
		foreach ( var word in words.Words ) AddFolded( _listed, _listedWords, word );
		foreach ( var word in words.Stems ) AddFolded( null, _stems, word );
		foreach ( var word in words.Allowed ) AddFolded( _allowed, null, word );
		foreach ( var word in words.Joined ) AddFolded( _joined, null, word );
		foreach ( var word in words.Staff ) AddFolded( _staff, null, word );
		foreach ( var word in _listedWords ) if ( word.Length >= 4 && !_long.Contains( word ) ) _long.Add( word );
		foreach ( var word in _stems ) if ( word.Length >= 4 && !_long.Contains( word ) ) _long.Add( word );
		foreach ( var phrase in words.Phrases )
		{
			Split( phrase );
			_phrases.Add( " " + string.Join( " ", _words ) + " " );
		}
		foreach ( var word in words.Anywhere )
		{
			var plain = Plain( word );
			if ( plain != "" && !_anywhere.Contains( plain ) ) _anywhere.Add( plain );
		}
	}

	void AddFolded( HashSet<string> set, List<string> list, string word )
	{
		var folded = Fold( word );
		if ( folded == "" ) return;
		if ( set is not null ) set.Add( folded );
		if ( list is not null && !list.Contains( folded ) ) list.Add( folded );
	}

	// Letters only, folded as text is
	string Fold( string text )
	{
		Split( text );
		var folded = "";
		foreach ( var word in _words ) folded += word;
		return folded;
	}

	/// <summary>
	/// The words the workshop's staff allowed (the cloud server's allow list, sent folded): a word read as exactly one of
	/// them passes, as the server lets it. Replaces the last list given.
	/// </summary>
	public void Allow( List<string> words )
	{
		_staffAllowed.Clear();
		if ( words is null ) return;
		foreach ( var word in words ) AddFolded( _staffAllowed, null, word );
	}

	/// <summary>
	/// Whether <paramref name="text"/> holds a word that isn't allowed; the first one's place is left in
	/// <see cref="FlaggedStart"/> and <see cref="FlaggedLength"/> (the whole text for an entry found without word breaks
	/// or a phrase).
	/// </summary>
	public bool Flags( string text )
	{
		FlaggedStart = -1;
		FlaggedLength = 0;
		if ( string.IsNullOrEmpty( text ) ) return false;
		Split( text );

		// Each word as written, and without leetspeak marks ending it ("self!!"); the words are kept trimmed
		for ( int i = 0; i < _words.Count; i++ )
		{
			var word = _words[i];
			if ( Refused( word ) ) return Flag( _starts[i], _ends[i] );
			if ( _marks[i] == 0 ) continue;
			var trimmed = word.Substring( 0, word.Length - _marks[i] );
			if ( trimmed != "" && Refused( trimmed ) ) return Flag( _starts[i], _ends[i] );
			_words[i] = trimmed;
		}

		// Short pieces side by side: within a run of pieces up to three letters, single letters in a row are one word
		// with anything listed inside it counting, and up to four pieces join into the strong words
		for ( int start = 0; start < _words.Count; start++ )
		{
			if ( _words[start].Length > 3 || _words[start].Length == 0 ) continue;
			var end = start;
			while ( end + 1 < _words.Count && _words[end + 1].Length <= 3 && _words[end + 1].Length > 0 ) end++;
			var first = -1;
			_word.Clear();
			for ( int i = start; i <= end + 1; i++ )
			{
				if ( i <= end && _words[i].Length == 1 )
				{
					if ( first < 0 ) first = i;
					_word.Append( _words[i] );
					continue;
				}
				if ( _word.Length > 1 && Singles( _word.ToString() ) ) return Flag( _starts[first], _ends[i - 1] );
				_word.Clear();
				first = -1;
			}
			for ( int i = start; i <= end; i++ )
			{
				var joined = _words[i];
				for ( int j = i + 1; j <= end && j < i + 4; j++ )
				{
					joined += _words[j];
					if ( _joined.Contains( joined ) || _joined.Contains( Squeeze( joined ) ) ) return Flag( _starts[i], _ends[j] );
				}
			}
			start = end;
		}

		// Whole phrases
		if ( _phrases.Count > 0 )
		{
			var sentence = " " + string.Join( " ", _words ) + " ";
			foreach ( var phrase in _phrases )
				if ( sentence.Contains( phrase ) ) return Flag( 0, text.Length );
		}

		// Scripts written without spaces: anywhere in the text
		if ( _anywhere.Count == 0 ) return false;
		var plain = Plain( text );
		foreach ( var entry in _anywhere )
			if ( plain.Contains( entry ) ) return Flag( 0, text.Length );
		return false;
	}

	/// <summary>
	/// Whether a display name claims a workshop role ("Admin", "Picasso M0derator", "a d m i n"); the server shows such a
	/// name as "Player". Staff are told apart by their role badge, never by their name.
	/// </summary>
	public bool ClaimsStaff( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return false;
		Split( name );
		_word.Clear();
		foreach ( var word in _words )
		{
			if ( _staff.Contains( word ) || _staff.Contains( Squeeze( word ) ) ) return true;
			if ( word.StartsWith( "admin" ) || word.EndsWith( "admin" ) || word.StartsWith( "moderator" ) ) return true;
			if ( word.Length == 1 ) _word.Append( word );
		}
		if ( _word.Length <= 2 ) return false;
		var singles = _word.ToString();
		foreach ( var staff in _staff )
			if ( staff.Length > 2 && singles.Contains( staff ) ) return true;
		return false;
	}

	// A run of single letters joined: listed as a word, or a listed word of 4+ letters inside
	bool Singles( string run )
	{
		if ( Refused( run ) ) return true;
		foreach ( var word in _long )
			if ( run.Contains( word ) ) return true;
		return false;
	}

	// Fullwidth folded and invisible characters dropped, nothing else changed
	string Plain( string text )
	{
		_word.Clear();
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( Dropped( c ) ) continue;
			if ( c >= '\uFF01' && c <= '\uFF5E' ) c = (char)(c - 0xFEE0);
			_word.Append( c );
		}
		var plain = _word.ToString();
		_word.Clear();
		return plain;
	}

	bool Flag( int start, int end )
	{
		FlaggedStart = start;
		FlaggedLength = end - start;
		return true;
	}

	// Not allowed as written, with repeated letters squeezed, or with "v" read as "u" ("pvta")
	bool Refused( string word )
	{
		if ( _allowed.Contains( word ) || _staffAllowed.Contains( word ) ) return false;
		if ( Listed( word ) ) return true;
		if ( word.IndexOf( '*' ) >= 0 ) return false;
		// Squeezed, whole words only: stems read the word as written ("shiitake" passes)
		var squeezed = Squeeze( word );
		if ( squeezed != word && _listed.Contains( squeezed ) ) return true;
		return word.IndexOf( 'v' ) >= 0 && word.IndexOf( 'u' ) < 0 && Refused( word.Replace( 'v', 'u' ) );
	}

	// A listed word, a masked word matching one ("sh*t"), or a longer word starting or ending with a stem
	bool Listed( string word )
	{
		if ( _listed.Contains( word ) ) return true;
		if ( word.IndexOf( '*' ) > 0 )
		{
			foreach ( var listed in _listedWords )
				if ( Masks( word, listed ) ) return true;
			return false;
		}
		foreach ( var stem in _stems )
			if ( word.Length > stem.Length && (word.StartsWith( stem ) || word.EndsWith( stem )) ) return true;
		return false;
	}

	// "sh*t" against "shit": the same length, every letter the same, * any letter
	static bool Masks( string masked, string word )
	{
		if ( masked.Length != word.Length ) return false;
		for ( int i = 0; i < masked.Length; i++ )
			if ( masked[i] != '*' && masked[i] != word[i] ) return false;
		return true;
	}

	static string Squeeze( string word )
	{
		var repeated = false;
		for ( int i = 1; i < word.Length && !repeated; i++ ) repeated = word[i] == word[i - 1];
		if ( !repeated ) return word;
		var squeezed = new System.Text.StringBuilder( word.Length );
		for ( int i = 0; i < word.Length; i++ )
			if ( i == 0 || word[i] != word[i - 1] ) squeezed.Append( word[i] );
		return squeezed.ToString();
	}

	// The text as folded words, each with its trailing leetspeak marks and where it starts and ends in the text
	void Split( string text )
	{
		_words.Clear();
		_marks.Clear();
		_starts.Clear();
		_ends.Clear();
		_word.Clear();
		var start = -1;
		var end = 0;
		var marks = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( Dropped( c ) ) continue;
			// Fullwidth forms to ASCII
			if ( c >= '\uFF01' && c <= '\uFF5E' ) c = (char)(c - 0xFEE0);
			var mark = _leet.Contains( c );
			c = char.ToLowerInvariant( c );
			if ( _map.ContainsKey( c ) ) c = _map[c];
			else if ( c > '\u007F' && char.IsLetter( c ) ) c = Base( c );
			// A mask inside or at the end of a word is part of it ("sh*t", "f***")
			if ( char.IsLetter( c ) || (c == '*' && _word.Length > 0) )
			{
				if ( start < 0 ) start = i;
				_word.Append( c );
				marks = mark ? marks + 1 : 0;
				end = i + 1;
				continue;
			}
			EndWord( start, end, marks );
			start = -1;
			marks = 0;
		}
		EndWord( start, end, marks );
	}

	// An accented letter as its base letter, in every script ("fück", "μαλάκα"), then through the look-alikes
	char Base( char c )
	{
		var decomposed = c.ToString().Normalize( System.Text.NormalizationForm.FormD );
		if ( decomposed.Length < 2 || decomposed[0] == c ) return c;
		var base1 = decomposed[0];
		return _map.ContainsKey( base1 ) ? _map[base1] : base1;
	}

	void EndWord( int start, int end, int marks )
	{
		if ( start < 0 || _word.Length == 0 ) return;
		_words.Add( _word.ToString() );
		_marks.Add( Math.Min( marks, _word.Length ) );
		_starts.Add( start );
		_ends.Add( end );
		_word.Clear();
	}

	// Zero-width and format characters, and combining marks
	static bool Dropped( char c )
	{
		if ( c >= '\u200B' && c <= '\u200F' ) return true;
		if ( c >= '\u2060' && c <= '\u2064' ) return true;
		if ( c == '\uFEFF' || c == '\u0489' ) return true;
		return c >= '\u0300' && c <= '\u036F';
	}
}
