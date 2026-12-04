/// <summary>
/// A traced eye path (<see cref="PicassoEyeLayer.Points"/>, drawn by <c>Look.EyePath</c>): one or more closed contours
/// in iris radii (y up, 0,0 the iris centre, +x the eye's outer corner, as the first copy at angle 0), written
/// "x,y x,y ..." with " | " between contours, filled even-odd. Reads, checks and writes the text; the shader draws it
/// from a signed-distance texture (<see cref="PicassoEyePathRaster"/>). Engine-free.
/// </summary>
public static class PicassoEyePath
{
	public const int LeastPoints = 3;
	public const int MostPoints = 96;
	public const int MostContours = 8;
	public const int MostTotal = 256;
	/// <summary>EyePath lines per eye: one channel each of the eye's path texture (red, green, blue).</summary>
	public const int MostPaths = 3;
	/// <summary>The widest outline a path takes (the texture's distances reach a little past it).</summary>
	public const float MostThickness = 0.12f;
	/// <summary>The longest a path's text is (256 points at 3 decimals take about 3600).</summary>
	public const int MostText = 4000;

	/// <summary>The first mistake in <paramref name="text"/> ("" when it reads).</summary>
	public static string Mistake( string text )
	{
		if ( (text ?? "").Length > MostText ) return $"A path's text is at most {MostText} characters";
		var contours = Contours( text );
		if ( contours is null ) return "A path is points \"x,y x,y ...\" (numbers from -1 to 1), contours split by \" | \"";
		if ( contours.Count == 0 ) return "A path needs at least one contour of 3 points or more";
		if ( contours.Count > MostContours ) return $"A path has at most {MostContours} contours";
		var total = 0;
		foreach ( var contour in contours )
		{
			var points = contour.Length / 2;
			if ( points < LeastPoints || points > MostPoints ) return $"A path's contour has {LeastPoints} to {MostPoints} points";
			total += points;
		}
		if ( total > MostTotal ) return $"A path has at most {MostTotal} points in all";
		return "";
	}

	/// <summary>The text written plainly (3 decimals, single spaces), or "" when it doesn't read.</summary>
	public static string Clean( string text )
	{
		if ( Mistake( text ) != "" ) return "";
		var contours = Contours( text );
		var clean = new System.Text.StringBuilder();
		for ( int c = 0; c < contours.Count; c++ )
		{
			if ( c > 0 ) clean.Append( " | " );
			var contour = contours[c];
			for ( int i = 0; i < contour.Length; i += 2 )
			{
				if ( i > 0 ) clean.Append( ' ' );
				clean.Append( Number( contour[i] ) ).Append( ',' ).Append( Number( contour[i + 1] ) );
			}
		}
		return clean.ToString();
	}

	/// <summary>
	/// The contours as flat x,y arrays, or null when a number doesn't read or lies outside -1 to 1. Empty pieces between
	/// bars are skipped.
	/// </summary>
	public static List<float[]> Contours( string text )
	{
		var contours = new List<float[]>();
		if ( string.IsNullOrWhiteSpace( text ) ) return contours;
		foreach ( var piece in text.Split( '|' ) )
		{
			var words = piece.Split( new char[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries );
			if ( words.Length == 0 ) continue;
			var values = new float[words.Length * 2];
			for ( int i = 0; i < words.Length; i++ )
			{
				var comma = words[i].IndexOf( ',' );
				if ( comma <= 0 || comma >= words[i].Length - 1 ) return null;
				var x = Read( words[i].Substring( 0, comma ) );
				var y = Read( words[i].Substring( comma + 1 ) );
				if ( x != x || y != y || x < -1f || x > 1f || y < -1f || y > 1f ) return null;
				values[i * 2] = x;
				values[i * 2 + 1] = y;
			}
			contours.Add( values );
		}
		return contours;
	}

	// A number in invariant form (scripts have no CultureInfo: '.' only), NaN when it doesn't read
	static float Read( string word )
	{
		var negative = word.StartsWith( "-" );
		var text = negative ? word.Substring( 1 ) : word;
		if ( text == "" ) return float.NaN;
		var value = 0f;
		var scale = 0f;
		foreach ( var c in text )
		{
			if ( c == '.' )
			{
				if ( scale != 0f ) return float.NaN;
				scale = 1f;
				continue;
			}
			if ( c < '0' || c > '9' ) return float.NaN;
			if ( scale == 0f ) value = value * 10f + (c - '0');
			else
			{
				scale *= 0.1f;
				value += (c - '0') * scale;
			}
		}
		return negative ? -value : value;
	}

	static string Number( float value )
	{
		var rounded = MathF.Round( value * 1000f ) / 1000f;
		if ( rounded == 0f ) return "0";
		var negative = rounded < 0f;
		var thousandths = (int)MathF.Round( MathF.Abs( rounded ) * 1000f );
		var text = (thousandths / 1000).ToString();
		var rest = thousandths % 1000;
		if ( rest != 0 ) text += "." + rest.ToString().PadLeft( 3, '0' ).TrimEnd( '0' );
		return negative ? "-" + text : text;
	}
}
