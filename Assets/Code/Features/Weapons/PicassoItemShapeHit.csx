/// <summary>
/// Where a ray met an item's shape (<see cref="PicassoItemShape.HitAt"/>), all in the model's own space: the part (an
/// index into the shape's parts), the triangle, how far along the ray, the point, and the texture coordinate there.
/// </summary>
public sealed class PicassoItemShapeHit
{
	public int Part { get; set; } = -1;
	public int Triangle { get; set; } = -1;
	public float Distance { get; set; }
	public Vector3 Point { get; set; }
	public Vector2 Uv { get; set; }
}
