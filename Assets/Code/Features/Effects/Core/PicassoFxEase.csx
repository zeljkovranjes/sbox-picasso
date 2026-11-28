/// <summary>
/// The easings a script picks for a curve or a gradient (<c>Ease.Linear</c>, <c>Ease.In</c>, ...): how each step from
/// one key to the next goes. <see cref="Apply"/> bends a step's share (0 to 1).
/// </summary>
public sealed class PicassoFxEase
{
	public const int Linear = 0;
	public const int In = 1;
	public const int Out = 2;
	public const int InOut = 3;
	public const int Smooth = 4;
	public const int Step = 5;

	/// <summary>The choice names, in value order.</summary>
	public static List<string> Names() => new List<string> { "Linear", "In", "Out", "InOut", "Smooth", "Step" };

	/// <summary><paramref name="u"/> (0 to 1 through a step) bent by easing <paramref name="ease"/>.</summary>
	public static float Apply( int ease, float u )
	{
		if ( u <= 0f ) return 0f;
		if ( u >= 1f ) return 1f;
		switch ( ease )
		{
			case In: return u * u;
			case Out: return 1f - (1f - u) * (1f - u);
			case InOut: return u < 0.5f ? 2f * u * u : 1f - 2f * (1f - u) * (1f - u);
			case Smooth: return u * u * (3f - 2f * u);
			case Step: return 0f;
		}
		return u;
	}
}
