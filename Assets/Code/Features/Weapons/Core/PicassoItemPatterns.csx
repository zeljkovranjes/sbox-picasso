/// <summary>
/// The patterns a skin can lay over an item: each a tile of <see cref="Size"/>² texels saying, 0 to 1, how much of
/// the pattern's colour shows over the base colour. Tiles wrap at their edges (the item's texture coordinates repeat
/// them <see cref="RepeatsOf"/> times). Each tile is worked out once and kept.
/// Stripes, Checker, Dots, Camo, Tiger, Carbon (woven), Gradient (one colour into the other and back), Wood (rings and
/// grain), Marble (thin veins), Brushed (fine streaks one way).
/// </summary>
public sealed class PicassoItemPatterns
{
	public const int Size = 128;
	/// <summary>How many times most tiles repeat across the item's texture.</summary>
	public const float Repeats = 3f;

	List<string> _names = new List<string> { "Stripes", "Checker", "Dots", "Camo", "Tiger", "Carbon", "Gradient", "Wood", "Marble", "Brushed" };
	Dictionary<string, float[]> _tiles = new Dictionary<string, float[]>();
	// Tiles asked for and not made yet, the one being made, and its next row
	List<string> _waiting = new List<string>();
	float[] _making;
	int _row;
	// Rows worked out per step: a frame's share of the instruction budget
	const int RowsPerStep = 4;

	/// <summary>Goes up each time a tile is finished (whatever waited for one shows it now).</summary>
	public int Version { get; private set; }

	/// <summary>How many times <paramref name="name"/>'s tile repeats across the item's texture.</summary>
	public float RepeatsOf( string name ) => name == "Gradient" ? 1f : name == "Marble" || name == "Wood" ? 2f : Repeats;

	/// <summary>The patterns' names, in the order offered.</summary>
	public List<string> Names => _names;

	public bool Has( string name ) => _names.Contains( name );

	/// <summary>
	/// The tile of <paramref name="name"/>: <see cref="Size"/>² values, row by row, 1 where the pattern's colour shows.
	/// Null for an unknown pattern, and while it is being worked out (asking starts it; <see cref="Step"/> works it out a
	/// few rows a frame, then <see cref="Version"/> goes up).
	/// </summary>
	public float[] Tile( string name )
	{
		if ( !Has( name ) ) return null;
		if ( _tiles.ContainsKey( name ) ) return _tiles[name];
		if ( !_waiting.Contains( name ) ) _waiting.Add( name );
		return null;
	}

	/// <summary>Whether <paramref name="name"/>'s tile is ready.</summary>
	public bool Ready( string name ) => _tiles.ContainsKey( name );

	/// <summary>Works the first waiting tile on by a few rows.</summary>
	public void Step()
	{
		if ( _waiting.Count == 0 ) return;
		var name = _waiting[0];
		if ( _making is null )
		{
			_making = new float[Size * Size];
			_row = 0;
		}

		var end = Math.Min( _row + RowsPerStep, Size );
		for ( int y = _row; y < end; y++ )
		{
			for ( int x = 0; x < Size; x++ )
				_making[y * Size + x] = Ink( name, (x + 0.5f) / Size, (y + 0.5f) / Size );
		}
		_row = end;
		if ( _row < Size ) return;

		_tiles[name] = _making;
		_making = null;
		_waiting.RemoveAt( 0 );
		Version++;
	}

	// How much pattern shows at u, v (0 to 1 across the tile)
	float Ink( string name, float u, float v )
	{
		if ( name == "Stripes" ) return Frac( (u + v) * 4f ) < 0.5f ? 1f : 0f;
		if ( name == "Checker" ) return ((int)(u * 8f) + (int)(v * 8f)) % 2 == 0 ? 1f : 0f;
		if ( name == "Dots" )
		{
			var du = Frac( u * 8f ) - 0.5f;
			var dv = Frac( v * 8f ) - 0.5f;
			return du * du + dv * dv < 0.09f ? 1f : 0f;
		}
		if ( name == "Camo" ) return Smooth( Noise( u, v, 6 ) * 0.65f + Noise( u, v, 12 ) * 0.35f, 0.5f );
		if ( name == "Tiger" ) return Frac( u * 6f + Noise( u, v, 4 ) * 1.6f ) < 0.3f ? 1f : 0f;
		if ( name == "Carbon" )
		{
			var cell = ((int)(u * 16f) + (int)(v * 16f)) % 2 == 0;
			var along = cell ? Frac( u * 16f ) : Frac( v * 16f );
			return 0.25f + 0.5f * MathF.Sin( along * MathF.PI );
		}
		if ( name == "Gradient" ) return 1f - MathF.Abs( 2f * u - 1f );
		if ( name == "Wood" )
		{
			var ring = MathF.Sin( (v * 7f + Noise( u, v, 4 ) * 1.4f) * MathF.PI * 2f ) * 0.5f + 0.5f;
			var grain = NoiseXY( u, v, 2, 48 ) * 0.25f;
			return Math.Clamp( ring * ring * 0.8f + grain, 0f, 1f );
		}
		if ( name == "Marble" )
		{
			var vein = MathF.Abs( MathF.Sin( (u * 2f + v + Noise( u, v, 4 ) * 1.2f + Noise( u, v, 8 ) * 0.6f) * MathF.PI * 2f ) );
			return 1f - Smooth( vein, 0.12f );
		}
		if ( name == "Brushed" ) return NoiseXY( u, v, 2, 96 ) * 0.7f + NoiseXY( u, v, 4, 48 ) * 0.3f;
		return 0f;
	}

	// A hard edge at edge, eased over a little
	static float Smooth( float value, float edge )
	{
		var t = Math.Clamp( (value - edge + 0.03f) / 0.06f, 0f, 1f );
		return t * t * (3f - 2f * t);
	}

	static float Frac( float value ) => value - MathF.Floor( value );

	// Value noise over a lattice of period cells, wrapping, 0 to 1
	static float Noise( float u, float v, int period ) => NoiseXY( u, v, period, period );

	// Value noise over a lattice of periodU × periodV cells, wrapping, 0 to 1
	static float NoiseXY( float u, float v, int periodU, int periodV )
	{
		var x = u * periodU;
		var y = v * periodV;
		var x0 = (int)MathF.Floor( x );
		var y0 = (int)MathF.Floor( y );
		var fx = x - x0;
		var fy = y - y0;
		fx = fx * fx * (3f - 2f * fx);
		fy = fy * fy * (3f - 2f * fy);
		var a = Lattice( x0, y0, periodU, periodV );
		var b = Lattice( x0 + 1, y0, periodU, periodV );
		var c = Lattice( x0, y0 + 1, periodU, periodV );
		var d = Lattice( x0 + 1, y0 + 1, periodU, periodV );
		var top = a + (b - a) * fx;
		var bottom = c + (d - c) * fx;
		return top + (bottom - top) * fy;
	}

	static float Lattice( int x, int y, int periodU, int periodV )
	{
		var wx = ((x % periodU) + periodU) % periodU;
		var wy = ((y % periodV) + periodV) % periodV;
		var h = (uint)(wx * 374761393 + wy * 668265263 + periodU * 2147483647 + periodV * 1013904223);
		h = (h ^ (h >> 13)) * 1274126177u;
		h ^= h >> 16;
		return (h & 0xffff) / 65535f;
	}
}
