/// <summary>A small fast random source (xorshift), seeded, allocation-free: sprites' spread, and <c>Math.Random</c>.</summary>
public sealed class PicassoFxRandom
{
	uint _state = 2463534242;

	public void Seed( int seed ) => _state = (uint)seed * 2654435761u + 1013904223u;

	/// <summary>The next number from 0 up to 1.</summary>
	public float Next()
	{
		var x = _state;
		x ^= x << 13;
		x ^= x >> 17;
		x ^= x << 5;
		_state = x == 0 ? 1u : x;
		return (_state & 0xFFFFFF) / 16777216f;
	}

	/// <summary>A number from 0 up to 1 that is always the same for <paramref name="seed"/>.</summary>
	public static float Hash( double seed )
	{
		var n = (uint)(long)Math.Floor( seed * 1000.0 );
		n = (n ^ 61u) ^ (n >> 16);
		n *= 9u;
		n ^= n >> 4;
		n *= 0x27d4eb2du;
		n ^= n >> 15;
		return (n & 0xFFFFFF) / 16777216f;
	}
}
