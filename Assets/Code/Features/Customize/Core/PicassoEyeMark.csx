/// <summary>
/// One thing drawn on the eye pad (<see cref="PicassoEyeDrawing"/>): a pen or eraser stroke (an open line of points,
/// <see cref="Width"/> wide), a shape (closed outlines, filled even-odd, or outlined <see cref="Width"/> wide) or a fill
/// (a flood from one point). Points are in iris radii (y up, +x the eye's outer corner) round the mark's own origin,
/// placed by <see cref="X"/>, <see cref="Y"/>, <see cref="Turn"/>, <see cref="Scale"/> and <see cref="Flip"/>, and
/// drawn <see cref="Copies"/> times round the iris's centre (and mirrored across the upright line through it when
/// <see cref="Mirror"/>). Written as one line of whole numbers (see <see cref="Write"/>). Engine-free.
/// </summary>
public sealed class PicassoEyeMark
{
	public const int Stroke = 0;
	public const int Shape = 1;
	public const int Fill = 2;
	/// <summary>Numbers are written in these parts of an iris radius (and of a degree, of a scale).</summary>
	public const float Unit = 10000f;
	public const int MostPoints = 2000;
	public const int MostContours = 16;

	public int Kind { get; set; }
	/// <summary>"#rrggbb".</summary>
	public string Colour { get; set; } = "#000000";
	/// <summary>A stroke's width, a shape's outline (0 filled), iris radii.</summary>
	public float Width { get; set; }
	/// <summary>An eraser stroke: paints the iris back.</summary>
	public bool Erase { get; set; }
	/// <summary>Copies round the centre, 1 to 12.</summary>
	public int Copies { get; set; } = 1;
	public bool Mirror { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	/// <summary>Degrees, counter-clockwise.</summary>
	public float Turn { get; set; }
	public float Scale { get; set; } = 1f;
	/// <summary>Mirrored left to right round its origin before it is turned.</summary>
	public bool Flip { get; set; }
	/// <summary>x, y pairs, contour after contour.</summary>
	public List<float> Points { get; set; } = new List<float>();
	/// <summary>Where each contour starts (a point's index); a stroke has one.</summary>
	public List<int> Starts { get; set; } = new List<int> { 0 };

	float _cos = 1f;
	float _sin;
	float _flip = 1f;

	public int PointCount => Points.Count / 2;
	public int End( int contour ) => contour + 1 < Starts.Count ? Starts[contour + 1] : PointCount;

	/// <summary>Works the placement out once before many <see cref="WorldX"/>/<see cref="WorldY"/> calls.</summary>
	public void Prepare()
	{
		var radians = Turn * MathF.PI / 180f;
		_cos = MathF.Cos( radians ) * Scale;
		_sin = MathF.Sin( radians ) * Scale;
		_flip = Flip ? -1f : 1f;
	}

	/// <summary>Point <paramref name="i"/> placed (the first copy), after <see cref="Prepare"/>.</summary>
	public float WorldX( int i ) => X + _cos * Points[i * 2] * _flip - _sin * Points[i * 2 + 1];
	public float WorldY( int i ) => Y + _sin * Points[i * 2] * _flip + _cos * Points[i * 2 + 1];

	/// <summary>Copies drawn, mirrored ones included.</summary>
	public int Drawn => Mirror ? Copies * 2 : Copies;

	/// <summary>Copy <paramref name="slot"/>'s turn round the centre (degrees): copy slot / 2 when mirrored.</summary>
	public float CopyTurn( int slot ) => (Mirror ? slot / 2 : slot) * 360f / Math.Max( Copies, 1 );
	public bool CopyMirrored( int slot ) => Mirror && slot % 2 == 1;

	/// <summary>
	/// Turns, scales and flips it round (<paramref name="cx"/>, <paramref name="cy"/>): every point p goes to
	/// c + turn(scale × flip(p - c)), flip mirroring left to right.
	/// </summary>
	public void Apply( float cx, float cy, float turn, float scale, bool flip )
	{
		var radians = turn * MathF.PI / 180f;
		var cos = MathF.Cos( radians ) * scale;
		var sin = MathF.Sin( radians ) * scale;
		var dx = (X - cx) * (flip ? -1f : 1f);
		var dy = Y - cy;
		X = cx + cos * dx - sin * dy;
		Y = cy + sin * dx + cos * dy;
		Turn = Wrap( flip ? turn - Turn : turn + Turn );
		Scale = Math.Clamp( Scale * scale, 0.02f, 50f );
		Flip = Flip != flip;
	}

	/// <summary>Moves it by (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
	public void Move( float dx, float dy )
	{
		X += dx;
		Y += dy;
	}

	/// <summary>The middle of its placed points (the first copy), into <paramref name="at"/>[0..1].</summary>
	public void Middle( float[] at )
	{
		Prepare();
		var n = PointCount;
		at[0] = 0f;
		at[1] = 0f;
		for ( int i = 0; i < n; i++ )
		{
			at[0] += WorldX( i );
			at[1] += WorldY( i );
		}
		if ( n == 0 ) return;
		at[0] /= n;
		at[1] /= n;
	}

	public PicassoEyeMark Clone()
	{
		var copy = new PicassoEyeMark();
		copy.Kind = Kind;
		copy.Colour = Colour;
		copy.Width = Width;
		copy.Erase = Erase;
		copy.Copies = Copies;
		copy.Mirror = Mirror;
		copy.X = X;
		copy.Y = Y;
		copy.Turn = Turn;
		copy.Scale = Scale;
		copy.Flip = Flip;
		copy.Points = new List<float>( Points );
		copy.Starts = new List<int>( Starts );
		return copy;
	}

	/// <summary>
	/// One line: kind|colour|width|copies|mirror|erase|x|y|turn|scale|flip|starts|points, numbers whole in
	/// <see cref="Unit"/> parts, lists comma separated.
	/// </summary>
	public void Write( System.Text.StringBuilder into )
	{
		into.Append( Kind ).Append( '|' ).Append( Colour ).Append( '|' ).Append( Whole( Width ) ).Append( '|' ).Append( Copies ).Append( '|' )
			.Append( Mirror ? 1 : 0 ).Append( '|' ).Append( Erase ? 1 : 0 ).Append( '|' ).Append( Whole( X ) ).Append( '|' ).Append( Whole( Y ) ).Append( '|' )
			.Append( Whole( Turn ) ).Append( '|' ).Append( Whole( Scale ) ).Append( '|' ).Append( Flip ? 1 : 0 ).Append( '|' );
		for ( int i = 0; i < Starts.Count; i++ )
		{
			if ( i > 0 ) into.Append( ',' );
			into.Append( Starts[i] );
		}
		into.Append( '|' );
		for ( int i = 0; i < Points.Count; i++ )
		{
			if ( i > 0 ) into.Append( ',' );
			into.Append( Whole( Points[i] ) );
		}
	}

	/// <summary>A mark from one <see cref="Write"/> line, or null when it doesn't read (anything out of range is kept in it).</summary>
	public static PicassoEyeMark Read( string line )
	{
		var parts = (line ?? "").Split( '|' );
		if ( parts.Length != 13 ) return null;
		var kind = Int( parts[0] );
		var copies = Int( parts[3] );
		if ( kind < Stroke || kind > Fill || copies < 1 || copies > 12 ) return null;
		if ( PicassoEyes.Rgb( parts[1] ) is null ) return null;
		var mark = new PicassoEyeMark();
		mark.Kind = kind;
		mark.Colour = parts[1].ToLowerInvariant();
		mark.Width = Math.Clamp( Int( parts[2] ) / Unit, 0f, 1f );
		mark.Copies = copies;
		mark.Mirror = parts[4] == "1";
		mark.Erase = parts[5] == "1";
		mark.X = Math.Clamp( Int( parts[6] ) / Unit, -4f, 4f );
		mark.Y = Math.Clamp( Int( parts[7] ) / Unit, -4f, 4f );
		mark.Turn = Wrap( Int( parts[8] ) / Unit );
		mark.Scale = Math.Clamp( Int( parts[9] ) / Unit, 0.02f, 50f );
		mark.Flip = parts[10] == "1";
		var points = parts[12].Split( ',' );
		if ( points.Length < 2 || points.Length % 2 != 0 || points.Length > MostPoints * 2 ) return null;
		foreach ( var word in points )
		{
			var value = Int( word );
			if ( value == int.MinValue ) return null;
			mark.Points.Add( Math.Clamp( value / Unit, -4f, 4f ) );
		}
		mark.Starts.Clear();
		foreach ( var word in parts[11].Split( ',' ) )
		{
			var start = Int( word );
			var last = mark.Starts.Count > 0 ? mark.Starts[mark.Starts.Count - 1] : -1;
			if ( start <= last || start >= mark.PointCount || mark.Starts.Count >= MostContours ) return null;
			mark.Starts.Add( start );
		}
		if ( mark.Starts.Count == 0 || mark.Starts[0] != 0 ) return null;
		return mark;
	}

	public static int Whole( float value ) => (int)MathF.Round( value * Unit );

	public static float Wrap( float degrees )
	{
		var d = degrees % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d <= -180f ) d += 360f;
		return d;
	}

	/// <summary>A whole number, int.MinValue when it doesn't read.</summary>
	public static int Int( string word )
	{
		if ( string.IsNullOrEmpty( word ) || word.Length > 10 ) return int.MinValue;
		var negative = word[0] == '-';
		var value = 0;
		for ( int i = negative ? 1 : 0; i < word.Length; i++ )
		{
			var c = word[i];
			if ( c < '0' || c > '9' ) return int.MinValue;
			value = value * 10 + (c - '0');
		}
		if ( negative && word.Length == 1 ) return int.MinValue;
		return negative ? -value : value;
	}
}
