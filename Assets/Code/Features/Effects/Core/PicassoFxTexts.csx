/// <summary>
/// The texts a run popped (<c>Text( "x3", place )</c>): at most <see cref="PicassoFxCaps.TextMostAlive"/>, the oldest
/// replaced by a new one, each <see cref="PicassoFxCaps.TextMostLength"/> characters at most, at a finite place, for
/// at most <see cref="PicassoFxCaps.TextMostSeconds"/>. They rise a little and fade over their last third. Whether a
/// text may be shown at all is <see cref="PicassoFxTextGate"/>'s; how many draw a frame is the player's share.
/// </summary>
public sealed class PicassoFxTexts
{
	const int Most = PicassoFxCaps.TextMostAlive;
	/// <summary>How fast a popped text rises (inches a second).</summary>
	public const float Rise = 6f;

	public string[] Words { get; set; } = new string[Most];
	public float[] X { get; set; } = new float[Most];
	public float[] Y { get; set; } = new float[Most];
	public float[] Z { get; set; } = new float[Most];
	public Color[] Colours { get; set; } = new Color[Most];
	public float[] Sizes { get; set; } = new float[Most];
	public float[] Ages { get; set; } = new float[Most];
	public float[] Lives { get; set; } = new float[Most];
	public int Count { get; private set; }

	/// <summary>Pops <paramref name="text"/> (already cleaned) at <paramref name="at"/>; false when it is empty or the place isn't finite.</summary>
	public bool Pop( string text, Vector3 at, Color colour, float size, float seconds )
	{
		if ( string.IsNullOrEmpty( text ) || !PicassoFxCaps.Finite( at ) ) return false;
		var i = Count;
		if ( Count == Most )
		{
			// The oldest goes
			i = 0;
			for ( int k = 1; k < Count; k++ ) if ( Ages[k] / Lives[k] > Ages[i] / Lives[i] ) i = k;
		}
		else Count++;
		Words[i] = text;
		X[i] = at.x;
		Y[i] = at.y;
		Z[i] = at.z;
		Colours[i] = PicassoFxLayer.CleanColour( colour );
		Sizes[i] = Math.Clamp( PicassoFxCaps.Clean( size ), 0.5f, PicassoFxCaps.TextMostSize );
		Ages[i] = 0f;
		Lives[i] = Math.Clamp( PicassoFxCaps.Clean( seconds ), 0.1f, PicassoFxCaps.TextMostSeconds );
		return true;
	}

	/// <summary>Ages them by <paramref name="dt"/>; those done go.</summary>
	public void Step( float dt )
	{
		if ( !float.IsFinite( dt ) || dt < 0f ) dt = 0f;
		for ( int i = 0; i < Count; i++ )
		{
			Ages[i] += dt;
			Z[i] += Rise * dt;
			if ( Ages[i] < Lives[i] ) continue;
			Count--;
			Move( Count, i );
			i--;
		}
	}

	/// <summary>How visible text <paramref name="i"/> is now (fades over its last third).</summary>
	public float Alpha( int i )
	{
		var left = (Lives[i] - Ages[i]) / (Lives[i] / 3f);
		return Math.Clamp( left, 0f, 1f ) * Colours[i].a;
	}

	public void Clear() => Count = 0;

	void Move( int from, int to )
	{
		if ( from == to ) return;
		Words[to] = Words[from];
		X[to] = X[from];
		Y[to] = Y[from];
		Z[to] = Z[from];
		Colours[to] = Colours[from];
		Sizes[to] = Sizes[from];
		Ages[to] = Ages[from];
		Lives[to] = Lives[from];
	}
}
