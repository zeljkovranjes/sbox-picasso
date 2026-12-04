/// <summary>
/// The eye pad's shapes: the built-in ones (outlines made here, stamped in the pen's colour) and "My shapes", the
/// selections you saved by name (at most <see cref="Most"/>, removed again with Undo), plus the pad's in-game clipboard
/// and the drawing you left unfinished. Kept as JSON in your local data (picasso/eye-shapes.json, see
/// <see cref="PicassoEyeShapeStore"/>); <see cref="Clean"/> makes whatever was read safe to use. Engine-free.
/// </summary>
public sealed class PicassoEyeShapeLibrary
{
	public const int Most = 48;
	public const int MostName = 32;
	/// <summary>The most marks text a saved shape, the clipboard or the draft keeps (characters).</summary>
	public const int MostText = 200000;

	public List<PicassoEyeShapeEntry> Shapes { get; set; } = new List<PicassoEyeShapeEntry>();
	/// <summary>Marks copied on the pad (Ctrl+C), pasted with Ctrl+V.</summary>
	public string Clipboard { get; set; } = "";
	/// <summary>The drawing as you left the pad (<see cref="PicassoEyeDrawing.Text"/>).</summary>
	public string Draft { get; set; } = "";

	int _changes;

	/// <summary>Bumped on every change to the shapes (a list rebuilds when it moves).</summary>
	public int Changes() => _changes;

	/// <summary>
	/// Keeps <paramref name="marks"/> under <paramref name="name"/> (trimmed; "Shape N" when blank; " 2", " 3" … added
	/// when taken); null when the list is full or the marks don't read.
	/// </summary>
	public PicassoEyeShapeEntry Add( string name, string marks )
	{
		if ( Shapes.Count >= Most || !Readable( marks ) ) return null;
		var entry = new PicassoEyeShapeEntry();
		entry.Name = FreeName( name );
		entry.Marks = marks;
		Shapes.Add( entry );
		_changes++;
		return entry;
	}

	/// <summary>Removes the shape called <paramref name="name"/>; returns where it was (-1 when it wasn't).</summary>
	public int Remove( string name )
	{
		for ( int i = 0; i < Shapes.Count; i++ )
		{
			if ( Shapes[i].Name != name ) continue;
			Shapes.RemoveAt( i );
			_changes++;
			return i;
		}
		return -1;
	}

	/// <summary>Puts <paramref name="entry"/> back at <paramref name="index"/> (an undone removal).</summary>
	public void Insert( int index, PicassoEyeShapeEntry entry )
	{
		if ( entry is null || Shapes.Count >= Most ) return;
		Shapes.Insert( Math.Clamp( index, 0, Shapes.Count ), entry );
		_changes++;
	}

	public PicassoEyeShapeEntry Find( string name )
	{
		foreach ( var entry in Shapes )
			if ( (entry.Name ?? "").ToLowerInvariant() == (name ?? "").ToLowerInvariant() ) return entry;
		return null;
	}

	/// <summary>After reading: unreadable or doubled shapes dropped, names made plain and unique, texts within limits.</summary>
	public void Clean()
	{
		var read = Shapes ?? new List<PicassoEyeShapeEntry>();
		Shapes = new List<PicassoEyeShapeEntry>();
		foreach ( var entry in read )
		{
			if ( entry is null || Shapes.Count >= Most || !Readable( entry.Marks ) ) continue;
			var clean = new PicassoEyeShapeEntry();
			clean.Name = FreeName( entry.Name );
			clean.Marks = entry.Marks;
			Shapes.Add( clean );
		}
		if ( (Clipboard ?? "").Length > MostText ) Clipboard = "";
		if ( (Draft ?? "").Length > MostText ) Draft = "";
		Clipboard = Clipboard ?? "";
		Draft = Draft ?? "";
		_changes++;
	}

	static bool Readable( string marks )
	{
		if ( string.IsNullOrEmpty( marks ) || marks.Length > MostText ) return false;
		foreach ( var line in marks.Split( '\n' ) )
			if ( PicassoEyeMark.Read( line.Trim() ) is null ) return false;
		return true;
	}

	string FreeName( string name )
	{
		var plain = new System.Text.StringBuilder();
		foreach ( var c in (name ?? "").Trim() )
			if ( c >= ' ' && plain.Length < MostName ) plain.Append( c );
		var basis = plain.ToString().Trim();
		if ( basis == "" )
		{
			var number = 1;
			while ( !(Find( "Shape " + number ) is null) ) number++;
			return "Shape " + number;
		}
		if ( Find( basis ) is null ) return basis;
		var n = 2;
		while ( !(Find( basis + " " + n ) is null) ) n++;
		return basis + " " + n;
	}

	// Built-in shapes

	public static int BuiltinCount() => 9;

	public static string BuiltinName( int index )
	{
		switch ( index )
		{
			case 0: return "Tomoe";
			case 1: return "Petal";
			case 2: return "Crescent";
			case 3: return "Star";
			case 4: return "Heart";
			case 5: return "Diamond";
			case 6: return "Triangle";
			case 7: return "Teardrop";
			case 8: return "Ring";
		}
		return "";
	}

	/// <summary>Built-in shape <paramref name="index"/> as marks text: one filled shape about 0.3 radii across, centred.</summary>
	public static string BuiltinMarks( int index )
	{
		var mark = new PicassoEyeMark();
		mark.Kind = PicassoEyeMark.Shape;
		var p = mark.Points;
		var steps = 40;
		if ( index == 0 )
		{
			// A head and a tail curling clockwise round a circle beside it, tapering to a point (as the eye's tomoe)
			var head = 0.08f;
			var bend = 0.13f;
			for ( int i = 0; i <= steps; i++ )
			{
				var t = i / (float)steps;
				var a = -t * 2.1f;
				var w = head * MathF.Pow( 1f - t, 1.3f );
				p.Add( -bend + MathF.Cos( a ) * (bend + w ) );
				p.Add( MathF.Sin( a ) * (bend + w) );
			}
			for ( int i = steps - 1; i >= 0; i-- )
			{
				var t = i / (float)steps;
				var a = -t * 2.1f;
				var w = head * MathF.Pow( 1f - t, 1.3f );
				p.Add( -bend + MathF.Cos( a ) * (bend - w) );
				p.Add( MathF.Sin( a ) * (bend - w) );
			}
			for ( int i = 1; i < 20; i++ )
			{
				var a = MathF.PI - i * MathF.PI / 20f;
				p.Add( MathF.Cos( a ) * head );
				p.Add( MathF.Sin( a ) * head );
			}
		}
		else if ( index == 1 || index == 7 )
		{
			// A leaf along x; a teardrop is one pointed at the top
			for ( int i = 0; i < steps; i++ )
			{
				var t = i * MathF.PI * 2f / steps;
				if ( index == 1 )
				{
					p.Add( MathF.Cos( t ) * 0.16f );
					p.Add( MathF.Sin( t ) * MathF.Abs( MathF.Sin( t ) ) * 0.07f );
				}
				else
				{
					p.Add( MathF.Sin( t ) * MathF.Pow( MathF.Abs( MathF.Sin( t * 0.5f ) ), 1.5f ) * 0.11f );
					p.Add( MathF.Cos( t ) * 0.15f );
				}
			}
		}
		else if ( index == 2 )
		{
			// A disc with a disc bitten out of its side: the outer arc, then the bite's arc back
			var bite = 0.62f;
			for ( int i = 0; i <= 24; i++ )
			{
				var a = bite + i * (MathF.PI * 2f - 2f * bite) / 24f;
				p.Add( MathF.Cos( a ) * 0.15f );
				p.Add( MathF.Sin( a ) * 0.15f );
			}
			var ex = MathF.Cos( bite ) * 0.15f;
			var ey = MathF.Sin( bite ) * 0.15f;
			var cx = 0.09f;
			var r = MathF.Sqrt( (ex - cx) * (ex - cx) + ey * ey );
			var from = MathF.Atan2( -ey, ex - cx );
			var to = MathF.Atan2( ey, ex - cx ) - MathF.PI * 2f;
			for ( int i = 1; i < 16; i++ )
			{
				var a = from + (to - from) * i / 16f;
				p.Add( cx + MathF.Cos( a ) * r );
				p.Add( MathF.Sin( a ) * r );
			}
		}
		else if ( index == 3 || index == 5 || index == 6 )
		{
			// Star (5 points), diamond (4), triangle (3), a point upward
			var corners = index == 3 ? 10 : index == 5 ? 4 : 3;
			for ( int i = 0; i < corners; i++ )
			{
				var a = MathF.PI * 0.5f + i * MathF.PI * 2f / corners;
				var r = index == 3 ? (i % 2 == 0 ? 0.16f : 0.065f) : index == 5 ? (i % 2 == 0 ? 0.16f : 0.1f) : 0.16f;
				p.Add( MathF.Cos( a ) * r );
				p.Add( MathF.Sin( a ) * r );
			}
		}
		else if ( index == 4 )
		{
			for ( int i = 0; i < steps; i++ )
			{
				var t = i * MathF.PI * 2f / steps;
				var s = MathF.Sin( t );
				p.Add( 16f * s * s * s * 0.0095f );
				p.Add( (13f * MathF.Cos( t ) - 5f * MathF.Cos( 2f * t ) - 2f * MathF.Cos( 3f * t ) - MathF.Cos( 4f * t )) * 0.0095f + 0.02f );
			}
		}
		else if ( index == 8 )
		{
			// Two circles: even-odd leaves the band between them
			for ( int ring = 0; ring < 2; ring++ )
			{
				if ( ring == 1 ) mark.Starts.Add( mark.PointCount );
				var r = ring == 0 ? 0.16f : 0.11f;
				for ( int i = 0; i < steps; i++ )
				{
					var a = i * MathF.PI * 2f / steps;
					p.Add( MathF.Cos( a ) * r );
					p.Add( MathF.Sin( a ) * r );
				}
			}
		}
		else return "";
		var text = new System.Text.StringBuilder();
		mark.Write( text );
		return text.ToString();
	}
}
