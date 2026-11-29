/// <summary>
/// Other players' paint pictures made into textures, kept by content (the paint section's hash and the layer's key),
/// so players with the same paint share them and a player coming back into sight costs no decode. Each texture counts
/// the paint showing it (<see cref="Take"/> / <see cref="Release"/>); one no paint shows is kept for a while (at most
/// <see cref="MostUnused"/> of them; the one used longest ago goes first) and then disposed.
/// </summary>
public sealed class PicassoPaintPictures
{
	/// <summary>The most textures kept that no paint shows (each up to 512×512): players coming back into sight.</summary>
	public const int MostUnused = 8;

	Dictionary<string, Texture> _textures = new Dictionary<string, Texture>();
	Dictionary<string, float> _usedAt = new Dictionary<string, float>();
	Dictionary<string, int> _users = new Dictionary<string, int>();
	int _unused;

	public PicassoPaintPictures( PicassoPaintRetired retired )
	{
		Retired = retired;
	}

	/// <summary>Where textures and finish maps let go of are disposed, once nothing can draw them.</summary>
	public PicassoPaintRetired Retired { get; private set; }

	public int Count => _textures.Count;

	/// <summary>
	/// The texture of <paramref name="png"/>, kept under <paramref name="key"/>: made once, then shared; null when it
	/// can't be read. Counts one more user until <see cref="Release"/>.
	/// </summary>
	public Texture Take( string key, byte[] png )
	{
		if ( _textures.ContainsKey( key ) )
		{
			_usedAt[key] = RealTime.Now;
			if ( _users[key] == 0 ) _unused--;
			_users[key]++;
			return _textures[key];
		}

		var texture = Picture( png );
		if ( texture is null ) return null;
		_textures[key] = texture;
		_usedAt[key] = RealTime.Now;
		_users[key] = 1;
		return texture;
	}

	/// <summary>One user of <paramref name="key"/>'s texture less; with none left it is kept a while, then disposed.</summary>
	public void Release( string key )
	{
		if ( key is null || !_users.ContainsKey( key ) || _users[key] == 0 ) return;
		_users[key]--;
		_usedAt[key] = RealTime.Now;
		if ( _users[key] > 0 ) return;
		_unused++;
		while ( _unused > MostUnused ) Evict();
	}

	// Disposes the unused texture used longest ago
	void Evict()
	{
		var oldest = "";
		var at = float.MaxValue;
		foreach ( var key in _usedAt.Keys )
		{
			if ( _users[key] > 0 || _usedAt[key] >= at ) continue;
			at = _usedAt[key];
			oldest = key;
		}
		if ( oldest == "" )
		{
			_unused = 0;
			return;
		}
		Retired.Add( _textures[oldest] );
		_textures.Remove( oldest );
		_usedAt.Remove( oldest );
		_users.Remove( oldest );
		_unused--;
	}

	// A PNG as a texture, or null when it can't be read
	static Texture Picture( byte[] png )
	{
		if ( png is null || png.Length == 0 ) return null;
		try
		{
			var bitmap = Bitmap.CreateFromBytes( png );
			if ( bitmap is null || !bitmap.IsValid ) return null;
			var texture = bitmap.ToTexture( false );
			bitmap.Dispose();
			return texture;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso paint: another player's paint couldn't be read: {e.Message}" );
			return null;
		}
	}
}
