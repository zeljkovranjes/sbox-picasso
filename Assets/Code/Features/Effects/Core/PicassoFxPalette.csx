/// <summary>
/// The wearer's outfit colours as <c>Look.Palette( i )</c> and <c>Look.PaletteCount</c> read them: the colours added
/// in order (the look's part paints, then worn cosmetics' paints, then body paint's main colours), each kept once
/// (a colour close to one already kept is skipped), at most <see cref="PicassoFxCaps.PaletteMost"/>. Non-finite
/// channels read 0 and every channel is held to 0..1. Made by whoever runs the effect from what it already has.
/// </summary>
public sealed class PicassoFxPalette
{
	public const int Most = PicassoFxCaps.PaletteMost;
	// Colours nearer than this (the largest channel difference, 0 to 1) count as the same
	public const float Same = 0.06f;

	float[] _r = new float[Most];
	float[] _g = new float[Most];
	float[] _b = new float[Most];

	public int Count { get; private set; }

	public float R( int i ) => _r[Index( i )];
	public float G( int i ) => _g[Index( i )];
	public float B( int i ) => _b[Index( i )];

	// Past the end wraps round, so Look.Palette( i ) always gives a colour when there is one
	int Index( int i ) => Count <= 0 ? 0 : ((i % Count) + Count) % Count;

	public void Clear() => Count = 0;

	/// <summary>Adds a colour; false when it is (near) one already kept, or the palette is full.</summary>
	public bool Add( float r, float g, float b )
	{
		r = Clean( r );
		g = Clean( g );
		b = Clean( b );
		for ( int i = 0; i < Count; i++ )
		{
			if ( MathF.Abs( _r[i] - r ) < Same && MathF.Abs( _g[i] - g ) < Same && MathF.Abs( _b[i] - b ) < Same ) return false;
		}
		if ( Count >= Most ) return false;
		_r[Count] = r;
		_g[Count] = g;
		_b[Count] = b;
		Count++;
		return true;
	}

	/// <summary>Takes <paramref name="other"/>'s colours (a run reads the wearer's shared palette).</summary>
	public void CopyFrom( PicassoFxPalette other )
	{
		Count = other.Count;
		for ( int i = 0; i < Count; i++ )
		{
			_r[i] = other._r[i];
			_g[i] = other._g[i];
			_b[i] = other._b[i];
		}
	}

	static float Clean( float v ) => float.IsFinite( v ) ? Math.Clamp( v, 0f, 1f ) : 0f;
}
