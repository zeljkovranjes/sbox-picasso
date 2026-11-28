/// <summary>
/// A script's curve (<c>Curve( 1, 2, 0 )</c> or <c>Curve.Keys( 0, 1, 0.3, 2, 1, 0 )</c>): numbers at places from 0 to
/// 1, read anywhere between with <see cref="At"/>, each step eased (<see cref="Ease"/>). Layers read one over a
/// sprite's life (<c>SizeOverLife</c>, <c>AlphaOverLife</c>, <c>SpeedOverLife</c>). Fixed arrays: reading allocates
/// nothing.
/// </summary>
public sealed class PicassoFxCurve
{
	public const int MostKeys = 16;

	public float[] Places { get; set; } = new float[MostKeys];
	public float[] Values { get; set; } = new float[MostKeys];
	public int Count { get; private set; }
	/// <summary>How each step between keys goes (<see cref="PicassoFxEase"/>).</summary>
	public int Ease { get; set; }

	/// <summary>Adds a key at <paramref name="place"/> (held to 0..1, kept in order); false past <see cref="MostKeys"/>.</summary>
	public bool Add( float place, float value )
	{
		if ( Count >= MostKeys ) return false;
		place = place != place ? 0f : Math.Clamp( place, 0f, 1f );
		if ( value != value ) value = 0f;
		var i = Count++;
		while ( i > 0 && Places[i - 1] > place )
		{
			Places[i] = Places[i - 1];
			Values[i] = Values[i - 1];
			i--;
		}
		Places[i] = place;
		Values[i] = value;
		return true;
	}

	/// <summary>The curve's value at <paramref name="t"/> (0 to 1; outside it the first or last key's).</summary>
	public float At( float t )
	{
		if ( Count == 0 ) return 0f;
		if ( t != t || t <= Places[0] ) return Values[0];
		var last = Count - 1;
		if ( t >= Places[last] ) return Values[last];
		var i = 1;
		while ( i < last && Places[i] < t ) i++;
		var from = Places[i - 1];
		var span = Places[i] - from;
		var u = span > 0f ? (t - from) / span : 1f;
		var a = Values[i - 1];
		return a + (Values[i] - a) * PicassoFxEase.Apply( Ease, u );
	}
}
