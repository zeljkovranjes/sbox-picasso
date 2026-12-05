/// <summary>
/// Where a ray met something paintable: what it is (<see cref="Kind"/>: the body, a worn cosmetic or the held weapon,
/// see <see cref="PicassoPaintTarget"/>), the layer (the body's skin material) or the item and its part, the texture
/// coordinate under it, the point and its facing in the world, the triangle, and how many texture units one inch of
/// the surface takes there (to size a dab).
/// </summary>
public sealed class PicassoPaintHit
{
	/// <summary>The body (<see cref="PicassoPaintTarget.Body"/>), a cosmetic or the weapon.</summary>
	public int Kind { get; set; } = PicassoPaintTarget.Body;

	/// <summary>The body's paint layer hit (its skin material's key); "" for an item, or a body part that takes no paint.</summary>
	public string Layer { get; set; } = "";

	/// <summary>
	/// Where the surface hit is body skin, the material target that shows the body's paint on it ("skin" or "face"), else
	/// "": a worn garment's bare skin (a shirt's arms) takes the body's paint, not the garment's.
	/// </summary>
	public string SkinTarget { get; set; } = "";

	/// <summary>The body part (<see cref="PicassoPaintParts"/>), or the item's part (an index into its shape's parts).</summary>
	public int Part { get; set; }

	/// <summary>An item's key (a cosmetic's clothing path, the weapon's world model path), its worn index (cosmetics), its title and the part's name.</summary>
	public string Item { get; set; } = "";
	public int Index { get; set; } = -1;
	public string Title { get; set; } = "";
	public string PartName { get; set; } = "";

	/// <summary>The triangle hit (in its model's most detailed level), -1 when unknown.</summary>
	public int Triangle { get; set; } = -1;

	public Vector2 Uv { get; set; }
	public Vector3 Position { get; set; }
	public Vector3 Normal { get; set; }
	public float UvPerInch { get; set; }
	public float Distance { get; set; }
}
