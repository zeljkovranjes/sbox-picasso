/// <summary>
/// SHA-256 and HMAC-SHA256 (FIPS 180-4, RFC 2104) in script, engine-free: scripts have no
/// <c>System.Security.Cryptography</c>. The cloud workshop signs requests with them. 32-bit words are kept in
/// <c>long</c>s masked to 32 bits, so nothing relies on unsigned overflow. About 10,000 script instructions per
/// 64-byte block.
/// </summary>
public sealed class PicassoCloudHash
{
	const long Mask = 0xFFFFFFFFL;

	long[] _k = new long[]
	{
		0x428a2f98L, 0x71374491L, 0xb5c0fbcfL, 0xe9b5dba5L, 0x3956c25bL, 0x59f111f1L, 0x923f82a4L, 0xab1c5ed5L,
		0xd807aa98L, 0x12835b01L, 0x243185beL, 0x550c7dc3L, 0x72be5d74L, 0x80deb1feL, 0x9bdc06a7L, 0xc19bf174L,
		0xe49b69c1L, 0xefbe4786L, 0x0fc19dc6L, 0x240ca1ccL, 0x2de92c6fL, 0x4a7484aaL, 0x5cb0a9dcL, 0x76f988daL,
		0x983e5152L, 0xa831c66dL, 0xb00327c8L, 0xbf597fc7L, 0xc6e00bf3L, 0xd5a79147L, 0x06ca6351L, 0x14292967L,
		0x27b70a85L, 0x2e1b2138L, 0x4d2c6dfcL, 0x53380d13L, 0x650a7354L, 0x766a0abbL, 0x81c2c92eL, 0x92722c85L,
		0xa2bfe8a1L, 0xa81a664bL, 0xc24b8b70L, 0xc76c51a3L, 0xd192e819L, 0xd6990624L, 0xf40e3585L, 0x106aa070L,
		0x19a4c116L, 0x1e376c08L, 0x2748774cL, 0x34b0bcb5L, 0x391c0cb3L, 0x4ed8aa4aL, 0x5b9cca4fL, 0x682e6ff3L,
		0x748f82eeL, 0x78a5636fL, 0x84c87814L, 0x8cc70208L, 0x90befffaL, 0xa4506cebL, 0xbef9a3f7L, 0xc67178f2L
	};

	long[] _w = new long[64];

	/// <summary>The SHA-256 digest of <paramref name="data"/> (32 bytes).</summary>
	public byte[] Sha256( byte[] data )
	{
		long h0 = 0x6a09e667L, h1 = 0xbb67ae85L, h2 = 0x3c6ef372L, h3 = 0xa54ff53aL;
		long h4 = 0x510e527fL, h5 = 0x9b05688cL, h6 = 0x1f83d9abL, h7 = 0x5be0cd19L;

		// The message, 0x80, zeros, and its length in bits: a whole number of 64-byte blocks
		var length = data.Length;
		var total = ((length + 8) / 64 + 1) * 64;
		var w = _w;
		for ( int block = 0; block < total; block += 64 )
		{
			for ( int t = 0; t < 16; t++ )
			{
				long word = 0;
				for ( int b = 0; b < 4; b++ )
				{
					var at = block + t * 4 + b;
					long value = at < length ? data[at] : at == length ? 0x80 : 0;
					if ( at >= total - 8 ) value = ((long)length * 8 >> ((total - 1 - at) * 8)) & 0xFF;
					word = (word << 8) | value;
				}
				w[t] = word;
			}
			for ( int t = 16; t < 64; t++ )
			{
				var x = w[t - 15];
				var y = w[t - 2];
				var s0 = Rotate( x, 7 ) ^ Rotate( x, 18 ) ^ (x >> 3);
				var s1 = Rotate( y, 17 ) ^ Rotate( y, 19 ) ^ (y >> 10);
				w[t] = (w[t - 16] + s0 + w[t - 7] + s1) & Mask;
			}

			long a = h0, b2 = h1, c = h2, d = h3, e = h4, f = h5, g = h6, h = h7;
			for ( int t = 0; t < 64; t++ )
			{
				var s1 = Rotate( e, 6 ) ^ Rotate( e, 11 ) ^ Rotate( e, 25 );
				var choose = (e & f) ^ (~e & Mask & g);
				var t1 = (h + s1 + choose + _k[t] + w[t]) & Mask;
				var s0 = Rotate( a, 2 ) ^ Rotate( a, 13 ) ^ Rotate( a, 22 );
				var majority = (a & b2) ^ (a & c) ^ (b2 & c);
				var t2 = (s0 + majority) & Mask;
				h = g;
				g = f;
				f = e;
				e = (d + t1) & Mask;
				d = c;
				c = b2;
				b2 = a;
				a = (t1 + t2) & Mask;
			}
			h0 = (h0 + a) & Mask;
			h1 = (h1 + b2) & Mask;
			h2 = (h2 + c) & Mask;
			h3 = (h3 + d) & Mask;
			h4 = (h4 + e) & Mask;
			h5 = (h5 + f) & Mask;
			h6 = (h6 + g) & Mask;
			h7 = (h7 + h) & Mask;
		}

		var digest = new byte[32];
		Put( digest, 0, h0 );
		Put( digest, 4, h1 );
		Put( digest, 8, h2 );
		Put( digest, 12, h3 );
		Put( digest, 16, h4 );
		Put( digest, 20, h5 );
		Put( digest, 24, h6 );
		Put( digest, 28, h7 );
		return digest;
	}

	/// <summary>HMAC-SHA256 of <paramref name="message"/> with <paramref name="key"/> (32 bytes).</summary>
	public byte[] Hmac( byte[] key, byte[] message )
	{
		if ( key.Length > 64 ) key = Sha256( key );
		var inner = new byte[64 + message.Length];
		var outer = new byte[64 + 32];
		for ( int i = 0; i < 64; i++ )
		{
			int k = i < key.Length ? key[i] : 0;
			inner[i] = (byte)(k ^ 0x36);
			outer[i] = (byte)(k ^ 0x5c);
		}
		for ( int i = 0; i < message.Length; i++ ) inner[64 + i] = message[i];
		var innerDigest = Sha256( inner );
		for ( int i = 0; i < 32; i++ ) outer[64 + i] = innerDigest[i];
		return Sha256( outer );
	}

	static long Rotate( long x, int n ) => ((x >> n) | (x << (32 - n))) & 0xFFFFFFFFL;

	static void Put( byte[] digest, int at, long word )
	{
		digest[at] = (byte)((word >> 24) & 0xFF);
		digest[at + 1] = (byte)((word >> 16) & 0xFF);
		digest[at + 2] = (byte)((word >> 8) & 0xFF);
		digest[at + 3] = (byte)(word & 0xFF);
	}
}
