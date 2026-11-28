/// <summary>
/// A sprite's moment as a layer's <c>OnDie</c>, <c>OnHit</c> or <c>OnSpawn</c> function reads it (<c>p</c>): where it
/// was, how it moved, its colour, seed, life and generation, and for a hit the surface's normal. Copied from the
/// swarm's moments (<see cref="PicassoFxSwarmExtras"/>); one is reused for every call.
/// </summary>
public sealed class PicassoFxSpark
{
	public PicassoFxLayer Layer { get; set; }
	public int Moment { get; set; }
	public Vector3 Position { get; set; }
	public Vector3 Velocity { get; set; }
	public Vector3 Normal { get; set; }
	public Color Colour { get; set; }
	public float Seed { get; set; }
	public float Life { get; set; }
	public float Age { get; set; }
	public int Depth { get; set; }
}
