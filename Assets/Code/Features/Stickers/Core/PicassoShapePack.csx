/// <summary>
/// Shapes and sticker designs packed small for the network and the workshop (a few hundred characters for a
/// typical sticker; numbers kept to four decimals). Shapes: <c>r w,h</c> rect, <c>o w,h,r</c> rounded, <c>c r</c>,
/// <c>e rx,ry</c>, <c>p sides,r</c>, <c>s tips,outer,inner</c>, <c>P"path"</c>, <c>l w"path"</c> line,
/// <c>t font"text"</c> (0 Sans, 1 Bold, 2 Thin), <c>k"name"</c> stock; <c>U(a;b)</c> union, <c>S(a;b)</c> subtract,
/// <c>I(a;b)</c> intersect, <c>G(a;b)</c> group, <c>O d(a)</c> outline, <c>K w(a)</c> stroke; then transforms
/// <c>[m x,y]</c> move, <c>[t deg]</c> turn, <c>[z x,y]</c> scale, <c>[x]</c> mirror, <c>[y]</c> flip (no spaces in the
/// packed text). Designs: items joined with <c>;</c>: <c>n"name"</c>, <c>m material</c>, <c>t rrggbb</c> tint,
/// <c>s</c> strength, <c>p</c> pattern, <c>f</c> flakes, <c>e</c> edge, <c>b width,rrggbb</c> border,
/// <c>L shape,rrggbb[F][B][o opacity]</c> layer, <c>R"event","key","action","value",border,seconds</c> reaction,
/// <c>A"effect",border,x,y</c> effect. <see cref="UnpackDesign"/> gives null for text that doesn't read; the result is
/// sanitized.
/// </summary>
public sealed class PicassoShapePack
{
	const string Fonts = "SansBoldThin";

	string _text;
	int _at;
	bool _bad;

	// ---- Shapes

	public string PackShape( PicassoShape shape )
	{
		var s = "";
		var n = shape.Numbers;
		int kind = shape.Kind;
		switch ( kind )
		{
			case 1: s = "r" + Ns( n, 2 ); break;
			case 2: s = "o" + Ns( n, 3 ); break;
			case 3: s = "c" + Ns( n, 1 ); break;
			case 4: s = "e" + Ns( n, 2 ); break;
			case 5: s = "p" + Ns( n, 2 ); break;
			case 6: s = "s" + Ns( n, 3 ); break;
			case 7: s = "P" + Q( shape.Text ); break;
			case 8: s = "l" + Ns( n, 1 ) + Q( shape.Text ); break;
			case 9: s = "t" + FontIndex( shape.Font ) + Q( shape.Text ); break;
			case 10: s = "k" + Q( shape.Text ); break;
			case 20: s = "U" + Children( shape ); break;
			case 21: s = "S" + Children( shape ); break;
			case 22: s = "I" + Children( shape ); break;
			case 23: s = "G" + Children( shape ); break;
			case 24: s = "O" + Ns( n, 1 ) + Children( shape ); break;
			case 25: s = "K" + Ns( n, 1 ) + Children( shape ); break;
			default: s = "r0,0"; break;
		}

		var t = shape.Transforms;
		for ( var i = 0; i + 2 < t.Count; i += 3 )
		{
			int op = (int)t[i];
			if ( op == PicassoShape.OpMove ) s += "[m" + Short( t[i + 1] ) + "," + Short( t[i + 2] ) + "]";
			else if ( op == PicassoShape.OpTurn ) s += "[t" + Short( t[i + 1] ) + "]";
			else if ( op == PicassoShape.OpScale ) s += "[z" + Short( t[i + 1] ) + "," + Short( t[i + 2] ) + "]";
			else if ( op == PicassoShape.OpMirror ) s += "[x]";
			else if ( op == PicassoShape.OpFlip ) s += "[y]";
		}

		return s;
	}

	string Children( PicassoShape shape )
	{
		var parts = new List<string>();
		foreach ( var child in shape.Children ) parts.Add( PackShape( child ) );
		return "(" + string.Join( ";", parts ) + ")";
	}

	public PicassoShape UnpackShape( string text )
	{
		_text = text ?? "";
		_at = 0;
		_bad = false;
		var shape = ShapeAt( 0 );
		if ( _bad || _at != _text.Length ) return null;
		return shape.Sanitized();
	}

	PicassoShape ShapeAt( int depth )
	{
		var shape = new PicassoShape();
		if ( depth > 32 || _at >= _text.Length )
		{
			_bad = true;
			return shape;
		}

		var c = _text[_at++];
		switch ( c )
		{
			case 'r': shape.Kind = 1; Numbers( shape, 2 ); break;
			case 'o': shape.Kind = 2; Numbers( shape, 3 ); break;
			case 'c': shape.Kind = 3; Numbers( shape, 1 ); break;
			case 'e': shape.Kind = 4; Numbers( shape, 2 ); break;
			case 'p': shape.Kind = 5; Numbers( shape, 2 ); break;
			case 's': shape.Kind = 6; Numbers( shape, 3 ); break;
			case 'P': shape.Kind = 7; shape.Text = Str(); break;
			case 'l': shape.Kind = 8; Numbers( shape, 1 ); shape.Text = Str(); break;
			case 't':
			{
				shape.Kind = 9;
				var f = _at < _text.Length ? _text[_at++] - '0' : 0;
				shape.Font = f == 1 ? "Bold" : f == 2 ? "Thin" : "Sans";
				shape.Text = Str();
				break;
			}
			case 'k': shape.Kind = 10; shape.Text = Str(); break;
			case 'U': shape.Kind = 20; ChildrenAt( shape, depth ); break;
			case 'S': shape.Kind = 21; ChildrenAt( shape, depth ); break;
			case 'I': shape.Kind = 22; ChildrenAt( shape, depth ); break;
			case 'G': shape.Kind = 23; ChildrenAt( shape, depth ); break;
			case 'O': shape.Kind = 24; Numbers( shape, 1 ); ChildrenAt( shape, depth ); break;
			case 'K': shape.Kind = 25; Numbers( shape, 1 ); ChildrenAt( shape, depth ); break;
			default: _bad = true; return shape;
		}

		while ( !_bad && _at < _text.Length && _text[_at] == '[' )
		{
			_at++;
			var op = _at < _text.Length ? _text[_at++] : ' ';
			if ( op == 'm' ) Transform( shape, PicassoShape.OpMove, 2 );
			else if ( op == 't' ) Transform( shape, PicassoShape.OpTurn, 1 );
			else if ( op == 'z' ) Transform( shape, PicassoShape.OpScale, 2 );
			else if ( op == 'x' ) Transform( shape, PicassoShape.OpMirror, 0 );
			else if ( op == 'y' ) Transform( shape, PicassoShape.OpFlip, 0 );
			else _bad = true;
			Expect( ']' );
		}

		return shape;
	}

	void Transform( PicassoShape shape, int op, int count )
	{
		shape.Transforms.Add( op );
		var a = count > 0 ? Num() : 0f;
		if ( count > 1 ) Expect( ',' );
		var b = count > 1 ? Num() : 0f;
		shape.Transforms.Add( a );
		shape.Transforms.Add( b );
	}

	void ChildrenAt( PicassoShape shape, int depth )
	{
		Expect( '(' );
		while ( !_bad )
		{
			shape.Children.Add( ShapeAt( depth + 1 ) );
			if ( _at < _text.Length && _text[_at] == ';' )
			{
				_at++;
				continue;
			}

			Expect( ')' );
			break;
		}
	}

	void Numbers( PicassoShape shape, int count )
	{
		for ( var i = 0; i < count; i++ )
		{
			if ( i > 0 ) Expect( ',' );
			shape.Numbers.Add( Num() );
		}
	}

	// ---- Designs

	public string PackDesign( PicassoStickerDesign design )
	{
		var items = new List<string>();
		items.Add( "n" + Q( design.Name ) );
		if ( design.Material != 0 ) items.Add( "m" + design.Material );
		if ( design.Tint != "#ffffff" ) items.Add( "t" + Hex( design.Tint ) );
		if ( design.Strength != 1f ) items.Add( "s" + Short( design.Strength ) );
		if ( design.Pattern != 1f ) items.Add( "p" + Short( design.Pattern ) );
		if ( design.Flakes != 0.5f ) items.Add( "f" + Short( design.Flakes ) );
		if ( design.Edge != 0.3f ) items.Add( "e" + Short( design.Edge ) );
		if ( design.Border != 0f || design.BorderColour != "#ffffff" ) items.Add( "b" + Short( design.Border ) + "," + Hex( design.BorderColour ) );
		foreach ( var layer in design.Layers )
		{
			var s = "L" + PackShape( layer.Shape ) + "," + Hex( layer.Colour );
			if ( layer.Foil ) s += "F";
			if ( layer.Back ) s += "B";
			if ( layer.Opacity != 1f ) s += "o" + Short( layer.Opacity );
			items.Add( s );
		}

		foreach ( var r in design.Reactions )
			items.Add( "R" + Q( r.Event ) + "," + Q( r.Key ) + "," + Q( r.Action ) + "," + Q( r.Value ) + "," + ( r.Border ? "1" : "0" ) + "," + Short( r.Seconds ) );
		foreach ( var a in design.Effects )
			items.Add( "A" + Q( a.Effect ) + "," + ( a.Border ? "1" : "0" ) + "," + Short( a.X ) + "," + Short( a.Y ) );
		return string.Join( ";", items );
	}

	public PicassoStickerDesign UnpackDesign( string text )
	{
		_text = text ?? "";
		_at = 0;
		_bad = false;
		var d = new PicassoStickerDesign();
		while ( !_bad && _at < _text.Length )
		{
			var c = _text[_at++];
			switch ( c )
			{
				case 'n': d.Name = Str(); break;
				case 'm': d.Material = (int)Num(); break;
				case 't': d.Tint = HexAt(); break;
				case 's': d.Strength = Num(); break;
				case 'p': d.Pattern = Num(); break;
				case 'f': d.Flakes = Num(); break;
				case 'e': d.Edge = Num(); break;
				case 'b': d.Border = Num(); Expect( ',' ); d.BorderColour = HexAt(); break;
				case 'L':
				{
					var layer = new PicassoStickerLayer();
					layer.Shape = ShapeAt( 0 );
					Expect( ',' );
					layer.Colour = HexAt();
					while ( !_bad && _at < _text.Length && _text[_at] != ';' )
					{
						var flag = _text[_at++];
						if ( flag == 'F' ) layer.Foil = true;
						else if ( flag == 'B' ) layer.Back = true;
						else if ( flag == 'o' ) layer.Opacity = Num();
						else _bad = true;
					}

					d.Layers.Add( layer );
					break;
				}
				case 'R':
				{
					var r = new PicassoStickerReaction();
					r.Event = Str(); Expect( ',' );
					r.Key = Str(); Expect( ',' );
					r.Action = Str(); Expect( ',' );
					r.Value = Str(); Expect( ',' );
					r.Border = Num() > 0.5f; Expect( ',' );
					r.Seconds = Num();
					d.Reactions.Add( r );
					break;
				}
				case 'A':
				{
					var a = new PicassoStickerAttach();
					a.Effect = Str(); Expect( ',' );
					a.Border = Num() > 0.5f; Expect( ',' );
					a.X = Num(); Expect( ',' );
					a.Y = Num();
					d.Effects.Add( a );
					break;
				}
				default:
					_bad = true;
					break;
			}

			if ( _bad ) break;
			if ( _at < _text.Length ) Expect( ';' );
		}

		return _bad ? null : d.Sanitized();
	}

	// ---- Pieces

	static int FontIndex( string font ) => font == "Bold" ? 1 : font == "Thin" ? 2 : 0;

	static string Hex( string colour ) => PicassoStickerMaterials.IsColour( colour ) ? colour.Substring( 1 ).ToLowerInvariant() : "ffffff";

	string HexAt()
	{
		if ( _at + 6 > _text.Length )
		{
			_bad = true;
			return "#ffffff";
		}

		var colour = "#" + _text.Substring( _at, 6 );
		_at += 6;
		if ( !PicassoStickerMaterials.IsColour( colour ) ) _bad = true;
		return colour.ToLowerInvariant();
	}

	string Ns( List<float> n, int count )
	{
		var parts = new List<string>();
		for ( var i = 0; i < count; i++ ) parts.Add( Short( i < n.Count ? n[i] : 0f ) );
		return string.Join( ",", parts );
	}

	/// <summary>A number with at most four decimals and no leading zero (".25", "-1.5", "3").</summary>
	public static string Short( float value )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return "0";
		long scaled = (long)Math.Round( (double)value * 10000.0 );
		if ( scaled == 0 ) return "0";
		var negative = scaled < 0;
		if ( negative ) scaled = -scaled;
		var whole = scaled / 10000;
		var fraction = ( scaled % 10000 ).ToString();
		while ( fraction.Length < 4 ) fraction = "0" + fraction;
		fraction = fraction.TrimEnd( '0' );
		var s = whole == 0 ? "" : whole.ToString();
		if ( fraction != "" ) s += "." + fraction;
		return negative ? "-" + s : s;
	}

	float Num()
	{
		var start = _at;
		var negative = false;
		if ( _at < _text.Length && _text[_at] == '-' )
		{
			negative = true;
			_at++;
		}

		double value = 0.0;
		var digits = 0;
		while ( _at < _text.Length && _text[_at] >= '0' && _text[_at] <= '9' && digits < 9 )
		{
			value = value * 10.0 + ( _text[_at] - '0' );
			_at++;
			digits++;
		}

		if ( _at < _text.Length && _text[_at] == '.' )
		{
			_at++;
			var scale = 0.1;
			while ( _at < _text.Length && _text[_at] >= '0' && _text[_at] <= '9' )
			{
				value += ( _text[_at] - '0' ) * scale;
				scale *= 0.1;
				_at++;
				digits++;
			}
		}

		if ( digits == 0 )
		{
			_at = start;
			_bad = true;
			return 0f;
		}

		return (float)( negative ? -value : value );
	}

	static string Q( string text ) => "\"" + ( text ?? "" ).Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";

	string Str()
	{
		if ( _at >= _text.Length || _text[_at] != '"' )
		{
			_bad = true;
			return "";
		}

		_at++;
		var s = "";
		var start = _at;
		while ( _at < _text.Length )
		{
			var c = _text[_at];
			if ( c == '\\' && _at + 1 < _text.Length )
			{
				s += _text.Substring( start, _at - start ) + _text[_at + 1].ToString();
				_at += 2;
				start = _at;
				continue;
			}

			if ( c == '"' )
			{
				s += _text.Substring( start, _at - start );
				_at++;
				return s;
			}

			_at++;
		}

		_bad = true;
		return s;
	}

	void Expect( char c )
	{
		if ( _at < _text.Length && _text[_at] == c ) _at++;
		else _bad = true;
	}
}
