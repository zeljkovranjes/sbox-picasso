/// <summary>
/// Reads a path text into polylines: <c>M x y</c> (move), <c>L x y</c> (line), <c>H x</c>, <c>V y</c>, <c>Q cx cy x y</c>
/// (quadratic curve), <c>C c1x c1y c2x c2y x y</c> (cubic curve), <c>Z</c> (close); lower case letters are relative to
/// the current point, and numbers after a command repeat it (after M, as lines). Commas or spaces separate numbers.
/// Curves are cut into straight pieces. Each polyline is a flat x,y list; <see cref="Closed"/> says which were closed
/// with Z. A mistake stops the reading; <see cref="Error"/> says what and where (characters from the start).
/// </summary>
public sealed class PicassoShapePath
{
	/// <summary>Straight pieces a curve is cut into.</summary>
	public const int CurvePieces = 16;
	/// <summary>The most points a path gives.</summary>
	public const int MostPoints = 4096;

	public List<float[]> Lines { get; private set; } = new List<float[]>();
	public List<bool> Closed { get; private set; } = new List<bool>();
	public string Error { get; private set; } = "";

	string _text;
	int _at;
	List<float> _current;
	float _x;
	float _y;
	float _startX;
	float _startY;
	int _points;

	/// <summary>Reads <paramref name="text"/>; false (and <see cref="Error"/>) on a mistake, keeping what was read before it.</summary>
	public bool Read( string text )
	{
		Lines = new List<float[]>();
		Closed = new List<bool>();
		Error = "";
		_text = text ?? "";
		_at = 0;
		_current = null;
		_x = 0f;
		_y = 0f;
		_startX = 0f;
		_startY = 0f;
		_points = 0;
		char command = ' ';
		while ( true )
		{
			SkipSpaces();
			if ( _at >= _text.Length ) break;
			var c = _text[_at];
			if ( IsCommand( c ) )
			{
				command = c;
				_at++;
				if ( c == 'Z' || c == 'z' )
				{
					Finish( true );
					_x = _startX;
					_y = _startY;
					continue;
				}
			}
			else if ( command == ' ' || command == 'Z' || command == 'z' )
			{
				return Fail( "A path starts with M (move): \"M 0 1 L 1 -1 Z\"" );
			}

			if ( !Segment( command ) ) return false;
			// After a move, further pairs are lines
			if ( command == 'M' ) command = 'L';
			else if ( command == 'm' ) command = 'l';
			if ( _points > MostPoints ) return Fail( $"A path has at most {MostPoints} points" );
		}

		Finish( false );
		return true;
	}

	bool Segment( char command )
	{
		var relative = command >= 'a' && command <= 'z';
		var ox = relative ? _x : 0f;
		var oy = relative ? _y : 0f;
		var upper = relative ? (char)( command - 32 ) : command;
		var n = new float[6];
		var count = upper == 'H' || upper == 'V' ? 1 : upper == 'Q' ? 4 : upper == 'C' ? 6 : 2;
		for ( var i = 0; i < count; i++ )
		{
			if ( !Number( n, i ) ) return false;
		}

		switch ( upper )
		{
			case 'M':
				Finish( false );
				_x = ox + n[0];
				_y = oy + n[1];
				_startX = _x;
				_startY = _y;
				Point( _x, _y );
				return true;
			case 'L':
				_x = ox + n[0];
				_y = oy + n[1];
				Point( _x, _y );
				return true;
			case 'H':
				_x = ox + n[0];
				Point( _x, _y );
				return true;
			case 'V':
				_y = oy + n[0];
				Point( _x, _y );
				return true;
			case 'Q':
			{
				var x0 = _x;
				var y0 = _y;
				var cx = ox + n[0];
				var cy = oy + n[1];
				var x1 = ox + n[2];
				var y1 = oy + n[3];
				for ( var s = 1; s <= CurvePieces; s++ )
				{
					var t = s / (float)CurvePieces;
					var u = 1f - t;
					Point( u * u * x0 + 2f * u * t * cx + t * t * x1, u * u * y0 + 2f * u * t * cy + t * t * y1 );
				}

				_x = x1;
				_y = y1;
				return true;
			}
			case 'C':
			{
				var x0 = _x;
				var y0 = _y;
				var ax = ox + n[0];
				var ay = oy + n[1];
				var bx = ox + n[2];
				var by = oy + n[3];
				var x1 = ox + n[4];
				var y1 = oy + n[5];
				for ( var s = 1; s <= CurvePieces; s++ )
				{
					var t = s / (float)CurvePieces;
					var u = 1f - t;
					var w0 = u * u * u;
					var w1 = 3f * u * u * t;
					var w2 = 3f * u * t * t;
					var w3 = t * t * t;
					Point( w0 * x0 + w1 * ax + w2 * bx + w3 * x1, w0 * y0 + w1 * ay + w2 * by + w3 * y1 );
				}

				_x = x1;
				_y = y1;
				return true;
			}
		}

		return Fail( $"'{command}' isn't a path command: use M L H V Q C Z" );
	}

	void Point( float x, float y )
	{
		if ( _current is null )
		{
			_current = new List<float>();
			_current.Add( _x );
			_current.Add( _y );
			if ( _current[0] == x && _current[1] == y ) return;
		}

		_current.Add( x );
		_current.Add( y );
		_points++;
	}

	void Finish( bool closed )
	{
		if ( _current is not null && _current.Count >= 4 )
		{
			Lines.Add( _current.ToArray() );
			Closed.Add( closed );
		}

		_current = null;
	}

	bool Number( float[] into, int index )
	{
		SkipSpaces();
		var start = _at;
		if ( _at < _text.Length && ( _text[_at] == '-' || _text[_at] == '+' ) ) _at++;
		var digits = 0;
		var whole = 0.0;
		while ( _at < _text.Length && _text[_at] >= '0' && _text[_at] <= '9' )
		{
			whole = whole * 10.0 + ( _text[_at] - '0' );
			_at++;
			digits++;
		}

		if ( _at < _text.Length && _text[_at] == '.' )
		{
			_at++;
			var scale = 0.1;
			while ( _at < _text.Length && _text[_at] >= '0' && _text[_at] <= '9' )
			{
				whole += ( _text[_at] - '0' ) * scale;
				scale *= 0.1;
				_at++;
				digits++;
			}
		}

		if ( digits == 0 ) return Fail( "Expected a number in the path" ) ;
		if ( _text[start] == '-' ) whole = -whole;
		into[index] = (float)whole;
		return true;
	}

	void SkipSpaces()
	{
		while ( _at < _text.Length && ( _text[_at] == ' ' || _text[_at] == ',' || _text[_at] == '\n' || _text[_at] == '\t' || _text[_at] == '\r' ) ) _at++;
	}

	static bool IsCommand( char c ) => "MLHVQCZmlhvqcz".IndexOf( c ) >= 0;

	bool Fail( string message )
	{
		Error = $"{message} (at character {_at + 1})";
		Finish( false );
		return false;
	}
}
