/// <summary>
/// Where a ray met the body: the layer (skin material) and part painted there, the texture coordinate under it, the
/// point and its facing in the world, and how many texture units one inch of the body takes there (to size a dab).
/// </summary>
public sealed class PicassoPaintHit
{
	public string Layer { get; set; } = "";
	public int Part { get; set; }
	public Vector2 Uv { get; set; }
	public Vector3 Position { get; set; }
	public Vector3 Normal { get; set; }
	public float UvPerInch { get; set; }
	public float Distance { get; set; }
}
