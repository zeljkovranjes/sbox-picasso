/// <summary>
/// The scene's light patterns (<c>light.Pattern</c>), by key: one slot per different pattern (a shape's content, a
/// pixel picture's <see cref="PicassoFxPixels.Key"/>), at most <see cref="PicassoFxCaps.PatternsKept"/>, the least used
/// given to a new one. New patterns are made at most <see cref="PicassoFxCaps.PatternsMadePerFrame"/> a frame for the
/// scene and <see cref="PicassoFxCaps.PatternsMadePerSecond"/> a second for each player. Engine-free: whoever draws
/// keeps each slot's texture beside it.
/// </summary>
public sealed class PicassoFxCraftPatternBook
{
	public const int Most = PicassoFxCaps.PatternsKept;

	string[] _keys = new string[Most];
	float[] _usedAt = new float[Most];
	int _madeLeft = PicassoFxCaps.PatternsMadePerFrame;
	Dictionary<string, float> _madeBy = new Dictionary<string, float>();

	/// <summary>Patterns made so far (each different pattern once while it is kept).</summary>
	public int Made { get; private set; }

	/// <summary>The slot holding <paramref name="key"/> (and it counts as used at <paramref name="now"/>), or -1.</summary>
	public int Find( string key, float now )
	{
		if ( string.IsNullOrEmpty( key ) ) return -1;
		for ( int i = 0; i < Most; i++ )
		{
			if ( _keys[i] != key ) continue;
			_usedAt[i] = now;
			return i;
		}
		return -1;
	}

	/// <summary>A new frame: the scene may make <see cref="PicassoFxCaps.PatternsMadePerFrame"/> again.</summary>
	public void NewFrame() => _madeLeft = PicassoFxCaps.PatternsMadePerFrame;

	/// <summary>
	/// A slot for <paramref name="key"/>, made now for <paramref name="owner"/> (the caller makes its texture into it):
	/// an empty one, else the least used. -1 when the scene made its share this frame or the player theirs this second.
	/// </summary>
	public int Add( string key, string owner, float now )
	{
		if ( string.IsNullOrEmpty( key ) || _madeLeft <= 0 ) return -1;
		owner = owner ?? "";
		if ( _madeBy.ContainsKey( owner ) && now - _madeBy[owner] < 1f / PicassoFxCaps.PatternsMadePerSecond && now >= _madeBy[owner] ) return -1;
		var known = Find( key, now );
		if ( known >= 0 ) return known;
		var slot = 0;
		for ( int i = 0; i < Most; i++ )
		{
			if ( _keys[i] is null )
			{
				slot = i;
				break;
			}
			if ( _usedAt[i] < _usedAt[slot] ) slot = i;
		}
		_madeLeft--;
		if ( _madeBy.Count > 128 ) _madeBy.Clear();
		_madeBy[owner] = now;
		_keys[slot] = key;
		_usedAt[slot] = now;
		Made++;
		return slot;
	}

	/// <summary>What a shape is as a pattern: the same for the same strokes (to a hundredth), whatever object holds them.</summary>
	public static string KeyOf( PicassoFxShape shape )
	{
		if ( shape is null ) return "";
		uint a = 2166136261u;
		uint b = 374761393u;
		var count = shape.PointCount;
		for ( int s = 0; s < shape.StrokeCount; s++ )
		{
			a = Mix( a, shape.StrokeStarts[s] );
			b = Mix( b, shape.StrokeKinds[s] + 7 );
		}
		for ( int i = 0; i < count; i++ )
		{
			var x = (int)MathF.Round( PicassoFxCaps.Clean( shape.Xs[i] ) * 100f );
			var y = (int)MathF.Round( PicassoFxCaps.Clean( shape.Ys[i] ) * 100f );
			a = Mix( Mix( a, x ), y );
			b = Mix( Mix( b, y ), x );
		}
		return "S" + count + "." + shape.StrokeCount + "." + a + "." + b;
	}

	static uint Mix( uint h, int value )
	{
		// Its bits as a uint, without an unchecked cast
		h ^= (uint)(value & 0x7fffffff) + (value < 0 ? 2147483648u : 0u);
		h *= 16777619u;
		h ^= h >> 13;
		return h;
	}
}
