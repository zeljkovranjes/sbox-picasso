/// <summary>
/// Paint textures let go of, freed a moment later: a copy wearing a material that shows one is destroyed at the end of
/// the frame, and the renderer may still draw it once, so a texture is disposed only <see cref="DelaySeconds"/> after
/// it was handed in (<see cref="Tick"/>, every frame).
/// </summary>
public sealed class PicassoPaintRetired
{
	/// <summary>How long a texture waits before it is disposed, in seconds.</summary>
	public const float DelaySeconds = 1f;

	List<Texture> _textures = new List<Texture>();
	List<float> _at = new List<float>();

	/// <summary>How many textures wait to be disposed (for checks).</summary>
	public int Count => _textures.Count;

	/// <summary>Disposes <paramref name="texture"/> once nothing can draw it any more (null: nothing).</summary>
	public void Add( Texture texture )
	{
		if ( texture is null || _textures.Contains( texture ) ) return;
		_textures.Add( texture );
		_at.Add( RealTime.Now );
	}

	/// <summary>Disposes the textures handed in long enough ago.</summary>
	public void Tick()
	{
		if ( _textures.Count == 0 ) return;
		var now = RealTime.Now;
		for ( int i = _textures.Count - 1; i >= 0; i-- )
		{
			if ( now - _at[i] < DelaySeconds ) continue;
			_textures[i].Dispose();
			_textures.RemoveAt( i );
			_at.RemoveAt( i );
		}
	}
}
