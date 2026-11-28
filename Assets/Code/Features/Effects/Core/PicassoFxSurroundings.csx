/// <summary>
/// What <c>World</c> reads about where the wearer is: <see cref="Light"/>, the light level at the effect's anchor (0
/// dark to 1 bright), measured a few times a second by whoever runs the effect and only once a script reads it
/// (<see cref="Wanted"/>).
/// </summary>
public sealed class PicassoFxSurroundings
{
	float _light = 0.5f;

	/// <summary>0 dark to 1 bright (non-finite reads 0.5).</summary>
	public float Light
	{
		get => _light;
		set => _light = float.IsFinite( value ) ? Math.Clamp( value, 0f, 1f ) : 0.5f;
	}

	/// <summary>Set when a script reads <see cref="Light"/>: whoever runs the effect measures it from then on.</summary>
	public bool Wanted { get; set; }
}
