/// <summary>
/// Reads JSON into <see cref="PicassoAnimationJson"/> a slice at a time (<see cref="Step"/>: at most a number of
/// values each), without recursion, so a big glTF's description never takes more than a frame's share. Long texts
/// (embedded base64) are found by one search each. Engine-free.
/// </summary>
public sealed class PicassoAnimationJsonReader
{
	// What comes next
	const int WantValue = 0;
	const int WantKeyOrClose = 1;
	const int WantValueOrClose = 2;
	const int WantAfter = 3;
	const int WantKey = 4;
	// Deepest nesting read
	const int MostDepth = 64;

	string _text;
	int _at;
	int _want = WantValue;
	List<PicassoAnimationJson> _open = new List<PicassoAnimationJson>();
	List<string> _keys = new List<string>();

	/// <summary>The value read (once <see cref="Done"/> without <see cref="Failed"/>).</summary>
	public PicassoAnimationJson Root { get; private set; }
	public bool Done { get; private set; }
	public bool Failed { get; private set; }
	/// <summary>0 to 1: how far through the text.</summary>
	public float Progress => _text is null || _text.Length == 0 ? 1f : (float)_at / _text.Length;

	public PicassoAnimationJsonReader( string text )
	{
		_text = text ?? "";
	}

	/// <summary>Reads up to <paramref name="values"/> more values; true once done (see <see cref="Failed"/>).</summary>
	public bool Step( int values )
	{
		for ( int n = 0; n < values && !Done; n++ ) Next();
		return Done;
	}

	/// <summary>Reads to the end at once (tests).</summary>
	public void RunAll()
	{
		while ( !Done ) Step( 100000 );
	}

	void Next()
	{
		Space();
		if ( _want == WantAfter && _open.Count == 0 )
		{
			if ( _at < _text.Length ) Fail();
			else Done = true;
			return;
		}
		if ( _at >= _text.Length )
		{
			Fail();
			return;
		}
		var c = _text[_at];
		if ( _want == WantAfter )
		{
			var top = _open[_open.Count - 1];
			if ( c == ',' )
			{
				_at++;
				_want = top.Kind == PicassoAnimationJson.Object ? WantKey : WantValue;
				return;
			}
			if ( (c == '}' && top.Kind == PicassoAnimationJson.Object) || (c == ']' && top.Kind == PicassoAnimationJson.Array) )
			{
				_at++;
				Close();
				return;
			}
			Fail();
			return;
		}
		if ( _want == WantKeyOrClose && c == '}' )
		{
			_at++;
			Close();
			return;
		}
		if ( _want == WantValueOrClose && c == ']' )
		{
			_at++;
			Close();
			return;
		}
		if ( _want == WantKeyOrClose || _want == WantKey )
		{
			if ( c != '"' )
			{
				Fail();
				return;
			}
			var key = ReadText();
			if ( key is null ) return;
			Space();
			if ( _at >= _text.Length || _text[_at] != ':' )
			{
				Fail();
				return;
			}
			_at++;
			_keys[_keys.Count - 1] = key;
			_want = WantValue;
			return;
		}

		// A value
		var value = new PicassoAnimationJson();
		if ( c == '{' || c == '[' )
		{
			if ( _open.Count >= MostDepth )
			{
				Fail();
				return;
			}
			_at++;
			value.Kind = c == '{' ? PicassoAnimationJson.Object : PicassoAnimationJson.Array;
			_open.Add( value );
			_keys.Add( "" );
			_want = c == '{' ? WantKeyOrClose : WantValueOrClose;
			return;
		}
		if ( c == '"' )
		{
			var words = ReadText();
			if ( words is null ) return;
			value.Kind = PicassoAnimationJson.Text;
			value.Words = words;
		}
		else if ( Word( "true" ) )
		{
			value.Kind = PicassoAnimationJson.Bool;
			value.Value = 1;
		}
		else if ( Word( "false" ) ) value.Kind = PicassoAnimationJson.Bool;
		else if ( Word( "null" ) ) value.Kind = PicassoAnimationJson.Null;
		else
		{
			var start = _at;
			while ( _at < _text.Length && IsNumberChar( _text[_at] ) ) _at++;
			var number = PicassoAnimationNumbers.Parse( _text, start, _at );
			if ( _at == start || float.IsNaN( number ) )
			{
				Fail();
				return;
			}
			value.Kind = PicassoAnimationJson.Number;
			value.Value = number;
		}
		Attach( value );
	}

	static bool IsNumberChar( char c ) => (c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';

	// The innermost open value is whole: it goes into its parent (or is the root)
	void Close()
	{
		var last = _open.Count - 1;
		var value = _open[last];
		_open.RemoveAt( last );
		_keys.RemoveAt( last );
		Attach( value );
	}

	void Attach( PicassoAnimationJson value )
	{
		_want = WantAfter;
		if ( _open.Count == 0 )
		{
			Root = value;
			return;
		}
		var top = _open[_open.Count - 1];
		top.Items.Add( value );
		if ( top.Kind == PicassoAnimationJson.Object ) top.Keys.Add( _keys[_keys.Count - 1] );
	}

	// A text from its opening quote: found by searching for the closing one; escapes read only when there are any
	string ReadText()
	{
		var start = _at + 1;
		var end = _text.IndexOf( '"', start );
		if ( end < 0 )
		{
			Fail();
			return null;
		}
		var slash = _text.IndexOf( '\\', start, end - start );
		if ( slash < 0 )
		{
			_at = end + 1;
			return _text.Substring( start, end - start );
		}
		var words = new System.Text.StringBuilder();
		var i = start;
		while ( i < _text.Length && _text[i] != '"' )
		{
			var c = _text[i];
			if ( c != '\\' )
			{
				words.Append( c );
				i++;
				continue;
			}
			if ( i + 1 >= _text.Length )
			{
				Fail();
				return null;
			}
			var e = _text[i + 1];
			if ( e == 'n' ) words.Append( '\n' );
			else if ( e == 't' ) words.Append( '\t' );
			else if ( e == 'r' ) words.Append( '\r' );
			else if ( e == 'b' || e == 'f' ) words.Append( ' ' );
			else if ( e == 'u' && i + 5 < _text.Length )
			{
				words.Append( (char)Hex( _text, i + 2 ) );
				i += 4;
			}
			else words.Append( e );
			i += 2;
		}
		if ( i >= _text.Length )
		{
			Fail();
			return null;
		}
		_at = i + 1;
		return words.ToString();
	}

	static int Hex( string text, int at )
	{
		var value = 0;
		for ( int i = at; i < at + 4; i++ )
		{
			var c = text[i];
			var digit = c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : 0;
			value = value * 16 + digit;
		}
		return value;
	}

	bool Word( string word )
	{
		if ( _at + word.Length > _text.Length ) return false;
		for ( int i = 0; i < word.Length; i++ )
			if ( _text[_at + i] != word[i] ) return false;
		_at += word.Length;
		return true;
	}

	void Space()
	{
		while ( _at < _text.Length && (_text[_at] == ' ' || _text[_at] == '\n' || _text[_at] == '\r' || _text[_at] == '\t') ) _at++;
	}

	void Fail()
	{
		Failed = true;
		Done = true;
		Root = null;
	}
}
