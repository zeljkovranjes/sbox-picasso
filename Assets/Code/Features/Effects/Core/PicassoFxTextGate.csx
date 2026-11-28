/// <summary>
/// Whether a 3D text an effect shows (<c>Text( "…", place )</c>, <c>layer.Text</c>) may be shown: the local word list
/// (<see cref="PicassoProfanity"/>) and the address check (<see cref="PicassoLinks"/>), never any network call. Each
/// distinct text is checked once and remembered (<see cref="PicassoFxCaps.TextChecksCached"/>, the least recently used
/// forgotten first), shared by every effect in the scene; texts of only digits and number marks need no check. A
/// player may have at most <see cref="PicassoFxCaps.TextNewPerSecond"/> new texts checked a second (a bucket of that
/// many): past it a text waits, unshown, until a later frame has room. Receivers check what they show themselves.
/// </summary>
public sealed class PicassoFxTextGate
{
	public const int Shown = 1;
	public const int Refused = 0;
	public const int Waiting = -1;
	const int Most = PicassoFxCaps.TextChecksCached;
	const int MostOwners = 64;

	PicassoProfanity _words;
	PicassoLinks _links;
	Dictionary<string, int> _index = new Dictionary<string, int>();
	string[] _texts = new string[Most];
	bool[] _allowed = new bool[Most];
	long[] _used = new long[Most];
	int _count;
	long _clock;

	string[] _owners = new string[MostOwners];
	float[] _tokens = new float[MostOwners];
	float[] _filledAt = new float[MostOwners];
	int _ownerCount;

	/// <summary>How many texts were run through the word and link checks (for tests and measuring).</summary>
	public int Checks { get; private set; }

	public PicassoFxTextGate( PicassoProfanity words, PicassoLinks links )
	{
		_words = words;
		_links = links;
	}

	/// <summary><paramref name="text"/> as it may be shown: control characters dropped, trimmed, at most <see cref="PicassoFxCaps.TextMostLength"/> characters.</summary>
	public static string Clean( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		// Most texts are fine as they are: no copy
		var plain = text.Length <= PicassoFxCaps.TextMostLength && text[0] != ' ' && text[text.Length - 1] != ' ';
		for ( int i = 0; i < text.Length && plain; i++ ) plain = !char.IsControl( text[i] ) && !char.IsSurrogate( text[i] );
		if ( plain ) return text;

		// Rare (a text with control characters or too long): a few small copies are fine here
		string kept = "";
		for ( int i = 0; i < text.Length && kept.Length < PicassoFxCaps.TextMostLength * 4; i++ )
		{
			char c = text[i];
			if ( char.IsControl( c ) || char.IsSurrogate( c ) ) continue;
			kept = kept + c;
		}
		string cleaned = kept.Trim();
		return cleaned.Length > PicassoFxCaps.TextMostLength ? cleaned.Substring( 0, PicassoFxCaps.TextMostLength ) : cleaned;
	}

	/// <summary>Whether <paramref name="text"/> is only digits and number marks (<c>-+.,%:</c> and spaces), which need no check.</summary>
	public static bool IsNumber( string text )
	{
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c >= '0' && c <= '9' ) continue;
			if ( c == '-' || c == '+' || c == '.' || c == ',' || c == '%' || c == ':' || c == ' ' ) continue;
			return false;
		}
		return true;
	}

	/// <summary>
	/// Whether <paramref name="owner"/>'s effect may show <paramref name="text"/> (already <see cref="Clean"/>ed) at
	/// <paramref name="now"/> (seconds): <see cref="Shown"/>, <see cref="Refused"/>, or <see cref="Waiting"/> when the
	/// player has had too many new texts checked this second.
	/// </summary>
	public int Ask( string owner, string text, float now )
	{
		if ( text is null || text == "" ) return Refused;
		if ( IsNumber( text ) ) return Shown;
		_clock++;
		if ( _index.ContainsKey( text ) )
		{
			var at = _index[text];
			_used[at] = _clock;
			return _allowed[at] ? Shown : Refused;
		}

		if ( !TakeNew( owner ?? "", now ) ) return Waiting;
		Checks++;
		var allowed = !_words.Flags( text ) && !_links.Flags( text );
		Remember( text, allowed );
		return allowed ? Shown : Refused;
	}

	void Remember( string text, bool allowed )
	{
		int slot;
		if ( _count < Most ) slot = _count++;
		else
		{
			slot = 0;
			for ( int i = 1; i < Most; i++ ) if ( _used[i] < _used[slot] ) slot = i;
			_index.Remove( _texts[slot] );
		}
		_texts[slot] = text;
		_allowed[slot] = allowed;
		_used[slot] = _clock;
		_index[text] = slot;
	}

	/// <summary>How many distinct texts it remembers.</summary>
	public int Remembered => _count;

	// The player's bucket of new texts: refilled at TextNewPerSecond, holding as many
	bool TakeNew( string owner, float now )
	{
		var o = -1;
		for ( int i = 0; i < _ownerCount; i++ ) if ( _owners[i] == owner ) o = i;
		if ( o < 0 )
		{
			if ( _ownerCount < MostOwners ) o = _ownerCount++;
			else
			{
				o = 0;
				for ( int i = 1; i < MostOwners; i++ ) if ( _filledAt[i] < _filledAt[o] ) o = i;
			}
			_owners[o] = owner;
			_tokens[o] = PicassoFxCaps.TextNewPerSecond;
			_filledAt[o] = now;
		}
		var full = PicassoFxCaps.TextNewPerSecond;
		var since = float.IsFinite( now - _filledAt[o] ) ? Math.Max( 0f, now - _filledAt[o] ) : 0f;
		_tokens[o] = MathF.Min( full, _tokens[o] + since * full );
		_filledAt[o] = now;
		if ( _tokens[o] < 1f ) return false;
		_tokens[o] -= 1f;
		return true;
	}
}
