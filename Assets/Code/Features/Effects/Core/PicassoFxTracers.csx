/// <summary>
/// An effect's tracers (<c>Tracer( from, to[, color[, width]] )</c>): short-lived streaks of light in the world, each
/// flying from its start to its end at <see cref="Speed"/> and fading, at most <see cref="Most"/> at once (the oldest
/// gives way). Kept in fixed arrays; the engine draws them (see <see cref="Head"/>, <see cref="Tail"/>).
/// </summary>
public sealed class PicassoFxTracers
{
	public const int Most = 8;
	/// <summary>How fast a streak flies, inches a second.</summary>
	public const float Speed = 9000f;
	// Its tail leaves the start this long after its head, and it fades over this long once the head arrives
	const float TailDelay = 0.035f;
	const float Fade = 0.06f;
	// The longest a shot flies (inches)
	const float MaxLength = 20000f;
	public const float MaxWidth = 8f;

	public int Count { get; private set; }
	public Vector3[] From { get; set; } = new Vector3[Most];
	public Vector3[] To { get; set; } = new Vector3[Most];
	public Color[] Colour { get; set; } = new Color[Most];
	public float[] Width { get; set; } = new float[Most];
	public float[] Age { get; set; } = new float[Most];
	public float[] Flight { get; set; } = new float[Most];

	/// <summary>Where the wearer's body is this frame (set by whoever runs the effect): streaks start near it and end within reach of it.</summary>
	public Vector3 Anchor { get; set; }

	/// <summary>The held weapon's muzzle this frame: a streak may start near it too.</summary>
	public Vector3 Muzzle { get; set; }

	/// <summary>
	/// Starts a streak from <paramref name="from"/> to <paramref name="to"/>. Refused when either isn't a finite point,
	/// the start is further than <see cref="PicassoFxCaps.MostFromBody"/> from the body (<see cref="Anchor"/>) and the
	/// muzzle, or the end further than <see cref="PicassoFxCaps.MostReach"/> beyond that (a shot's whole reach from a
	/// muzzle by the body): no streaks across the map.
	/// </summary>
	public void Add( Vector3 from, Vector3 to, Color colour, float width )
	{
		if ( !PicassoFxCaps.Finite( from ) || !PicassoFxCaps.Finite( to ) || !float.IsFinite( width ) ) return;
		if ( !PicassoFxCaps.Within( from, Anchor, PicassoFxCaps.MostFromBody ) && !PicassoFxCaps.Within( from, Muzzle, PicassoFxCaps.MostFromBody ) ) return;
		if ( !PicassoFxCaps.Within( to, Anchor, PicassoFxCaps.MostReach + PicassoFxCaps.MostFromBody ) ) return;
		var length = (to - from).Length;
		if ( length < 0.5f ) return;
		if ( length > MaxLength ) to = from + (to - from) * (MaxLength / length);

		if ( Count == Most ) Drop( 0 );
		var i = Count++;
		From[i] = from;
		To[i] = to;
		Colour[i] = new Color( PicassoFxCaps.Clean( colour.r ), PicassoFxCaps.Clean( colour.g ), PicassoFxCaps.Clean( colour.b ), PicassoFxCaps.Clean( colour.a ) );
		Width[i] = Math.Clamp( width, 0.1f, MaxWidth );
		Age[i] = 0f;
		Flight[i] = MathF.Min( length, MaxLength ) / Speed;
	}

	/// <summary>Ages every streak by <paramref name="dt"/>, dropping the ones gone.</summary>
	public void Step( float dt )
	{
		for ( int i = 0; i < Count; i++ )
		{
			Age[i] += dt;
			if ( Age[i] < Flight[i] + TailDelay + Fade ) continue;
			Drop( i );
			i--;
		}
	}

	/// <summary>How far along streak <paramref name="i"/> its head (0 to 1) and its tail are.</summary>
	public float Head( int i ) => Flight[i] <= 0f ? 1f : Math.Clamp( Age[i] / Flight[i], 0f, 1f );
	public float Tail( int i ) => Flight[i] <= 0f ? 1f : Math.Clamp( (Age[i] - TailDelay) / Flight[i], 0f, 1f );

	/// <summary>How bright streak <paramref name="i"/> is, fading out after it lands.</summary>
	public float Alpha( int i )
	{
		var after = Age[i] - Flight[i];
		return after <= 0f ? 1f : Math.Clamp( 1f - after / (TailDelay + Fade), 0f, 1f );
	}

	public void Clear() => Count = 0;

	void Drop( int i )
	{
		Count--;
		for ( int k = i; k < Count; k++ )
		{
			From[k] = From[k + 1];
			To[k] = To[k + 1];
			Colour[k] = Colour[k + 1];
			Width[k] = Width[k + 1];
			Age[k] = Age[k + 1];
			Flight[k] = Flight[k + 1];
		}
	}
}
