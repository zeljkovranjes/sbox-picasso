/// <summary>
/// One sticker as an overlay shows it: its box rows in the drawn model's space, its pictures, and the shader's values
/// (look: material, wear, seed, border width; tint and strength; pattern, flakes, edge, has a back; border colour;
/// what a reaction is doing now: flash, glow, border light, material + 1). Also what it is on (the renderer and the
/// placement, and for a first-person view model the bounds its place is mapped through), for effects worn on it.
/// </summary>
public sealed class PicassoStickerSlot
{
	public float[] Rows { get; set; } = new float[12];
	public PicassoStickerTexture Pictures { get; set; }
	public Vector4 Look { get; set; }
	public Vector4 Tint { get; set; } = new Vector4( 1f, 1f, 1f, 1f );
	public Vector4 Params { get; set; } = new Vector4( 1f, 0.5f, 0.3f, 0f );
	public Vector4 Border { get; set; } = new Vector4( 1f, 1f, 1f, 0f );
	public Vector4 Fx { get; set; }
	/// <summary>The placement it shows (its index in its list), for picking and reactions.</summary>
	public int Index { get; set; }
	public PicassoStickerPlacement Placement { get; set; }
	public ModelRenderer Renderer { get; set; }
	/// <summary>For a view model: the bounds of the model the placement was made on, and of this one (min x, y, z, max x, y, z); null otherwise.</summary>
	public float[] MapFrom { get; set; }
	public float[] MapTo { get; set; }
}
