/// <summary>
/// Where sprites of <c>ComesFrom.Body</c>, <c>ComesFrom.Cosmetics</c> and <c>ComesFrom.Weapon</c> come from: a point
/// on the wearer's own skin, worn cosmetics or held weapon as they are posed now, and the surface's way out there.
/// The engine's sampler overrides <see cref="Pick"/>; on its own (tests, the editor's checks) nothing is picked and
/// sprites come from the layer's place.
/// </summary>
public class PicassoFxSurfacePort
{
	public const int Body = 0;
	public const int Cosmetics = 1;
	public const int Weapon = 2;

	/// <summary>The point last picked (world) and the surface's normal there.</summary>
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float NX { get; set; }
	public float NY { get; set; }
	public float NZ { get; set; } = 1f;

	/// <summary>Picks a point on surface <paramref name="which"/> (<see cref="Body"/>, ...) by <paramref name="u"/> and <paramref name="v"/> (0 to 1); false when there is none to pick from.</summary>
	public virtual bool Pick( int which, float u, float v ) => false;
}
