/// <summary>
/// Other players' paint pictures made into textures, kept by content (the paint section's hash and the layer's key),
/// so players with the same paint share them and a player coming back into sight costs no decode. At most
/// <see cref="Most"/> are kept; the one used longest ago goes first.
/// </summary>
public sealed class PicassoPaintPictures
{
	/// <summary>The most textures kept (each up to 512×512).</summary>
	public const int Most = 48;

	Dictionary<string, Texture> _textures = new Dictionary<string, Texture>();
	Dictionary<string, float> _usedAt = new Dictionary<string, float>();

	public int Count => _textures.Count;

	/// <summary>The texture of <paramref name="png"/>, kept under <paramref name="key"/>: made once, then shared; null when it can't be read.</summary>
	public Texture Of( string key, byte[] png )
	{
		if ( _textures.ContainsKey( key ) )
		{
			_usedAt[key] = RealTime.Now;
			return _textures[key];
		}

		var texture = Picture( png );
		if ( texture is null ) return null;
		if ( _textures.Count >= Most ) Evict();
		_textures[key] = texture;
		_usedAt[key] = RealTime.Now;
		return texture;
	}

	// Lets the texture used longest ago go (a material still showing it keeps it alive)
	void Evict()
	{
		var oldest = "";
		var at = float.MaxValue;
		foreach ( var key in _usedAt.Keys )
		{
			if ( _usedAt[key] >= at ) continue;
			at = _usedAt[key];
			oldest = key;
		}
		if ( oldest == "" ) return;
		_textures.Remove( oldest );
		_usedAt.Remove( oldest );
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
