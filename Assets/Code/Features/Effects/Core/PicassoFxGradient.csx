/// <summary>
/// A script's gradient (<c>Gradient( Color.Yellow, Color.Orange, Color.Red )</c>, or with places:
/// <c>Gradient( 0, Color.White, 0.2, Color.Yellow, 1, Color.Red )</c>): colours from 0 to 1, read anywhere between
/// with <see cref="At"/> (into <see cref="R"/>, <see cref="G"/>, <see cref="B"/>, <see cref="A"/>), each step eased.
/// A layer reads one over a sprite's life (<c>ColorOverLife</c>). Fixed arrays: reading allocates nothing.
/// </summary>
public sealed class PicassoFxGradient
{
	public const int MostStops = 16;

	public float[] Places { get; set; } = new float[MostStops];
	public float[] Rs { get; set; } = new float[MostStops];
	public float[] Gs { get; set; } = new float[MostStops];
	public float[] Bs { get; set; } = new float[MostStops];
	public float[] As { get; set; } = new float[MostStops];
	public int Count { get; private set; }
	public int Ease { get; set; }

	/// <summary>The colour the last <see cref="At"/> read.</summary>
	public float R { get; private set; }
	public float G { get; private set; }
	public float B { get; private set; }
	public float A { get; private set; }

	/// <summary>Adds a stop (channels held to 0..1, kept in order); false past <see cref="MostStops"/>.</summary>
	public bool Add( float place, float r, float g, float b, float a )
	{
		if ( Count >= MostStops ) return false;
		place = place != place ? 0f : Math.Clamp( place, 0f, 1f );
		var i = Count++;
		while ( i > 0 && Places[i - 1] > place )
		{
			Places[i] = Places[i - 1];
			Rs[i] = Rs[i - 1];
			Gs[i] = Gs[i - 1];
			Bs[i] = Bs[i - 1];
			As[i] = As[i - 1];
			i--;
		}
		Places[i] = place;
		Rs[i] = Channel( r );
		Gs[i] = Channel( g );
		Bs[i] = Channel( b );
		As[i] = Channel( a );
		return true;
	}

	/// <summary>Reads the colour at <paramref name="t"/> (0 to 1) into R, G, B, A.</summary>
	public void At( float t )
	{
		if ( Count == 0 )
		{
			R = 1f;
			G = 1f;
			B = 1f;
			A = 1f;
			return;
		}

		var last = Count - 1;
		if ( t != t || t <= Places[0] )
		{
			Take( 0, 0, 0f );
			return;
		}
		if ( t >= Places[last] )
		{
			Take( last, last, 0f );
			return;
		}

		var i = 1;
		while ( i < last && Places[i] < t ) i++;
		var from = Places[i - 1];
		var span = Places[i] - from;
		Take( i - 1, i, PicassoFxEase.Apply( Ease, span > 0f ? (t - from) / span : 1f ) );
	}

	void Take( int a, int b, float u )
	{
		R = Rs[a] + (Rs[b] - Rs[a]) * u;
		G = Gs[a] + (Gs[b] - Gs[a]) * u;
		B = Bs[a] + (Bs[b] - Bs[a]) * u;
		A = As[a] + (As[b] - As[a]) * u;
	}

	static float Channel( float v ) => v != v ? 0f : Math.Clamp( v, 0f, 1f );
}
