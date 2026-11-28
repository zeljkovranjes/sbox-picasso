/// <summary>
/// <c>Random.Range</c>, <c>Random.Next</c>, <c>Random.Seed</c>: numbers every machine running the same wearer's effect
/// draws alike, with no traffic. The stream is seeded from the wearer, the effect's script and the event: each call
/// of one of the script's functions (an event, a timer) starts it again from those and how many times that function
/// ran, so the third shot draws the same numbers everywhere. <c>Random.Seed( n )</c> starts it from n instead (still
/// the wearer's and the effect's own). Engine-free (xorshift over 32 bits).
/// </summary>
public sealed class PicassoFxSyncedRandom
{
	uint _state = 0x9E3779B9u;

	/// <summary>The wearer's and the effect's part of every seed (set when the run starts).</summary>
	public uint Wearer { get; set; }
	public uint Effect { get; set; }

	/// <summary>A stable hash of <paramref name="text"/> (FNV-1a), the same on every machine.</summary>
	public static uint Hash( string text )
	{
		uint h = 2166136261u;
		if ( text is null ) return h;
		for ( int i = 0; i < text.Length; i++ )
		{
			uint c = text[i];
			h ^= c;
			h *= 16777619u;
		}
		return h;
	}

	static uint Mix( uint h )
	{
		h ^= h >> 16;
		h *= 0x7FEB352Du;
		h ^= h >> 15;
		h *= 0x846CA68Bu;
		h ^= h >> 16;
		return h == 0u ? 0x9E3779B9u : h;
	}

	/// <summary>Starts the stream for the <paramref name="count"/>th call of function <paramref name="function"/>.</summary>
	public void ForCall( int function, int count ) => _state = Mix( Wearer ^ Mix( Effect ^ Mix( (uint)function * 0x9E3779B1u ^ (uint)count ) ) );

	/// <summary>Starts the stream from the script's own number <paramref name="seed"/>.</summary>
	public void Seed( double seed )
	{
		uint n = 0u;
		if ( double.IsFinite( seed ) ) n = (uint)(long)Math.Clamp( Math.Floor( seed ), -2147483648.0, 2147483647.0 );
		_state = Mix( Wearer ^ Mix( Effect ^ Mix( n + 0x632BE5ABu ) ) );
	}

	/// <summary>The next number, 0 up to (not including) 1.</summary>
	public float Next()
	{
		uint x = _state;
		x ^= x << 13;
		x ^= x >> 17;
		x ^= x << 5;
		_state = x;
		return (x >> 8) * (1f / 16777216f);
	}

	/// <summary>A number from <paramref name="from"/> up to <paramref name="to"/>.</summary>
	public float Range( float from, float to ) => from + (to - from) * Next();
}
