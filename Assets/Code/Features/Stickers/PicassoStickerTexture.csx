/// <summary>One design's pictures (see <see cref="PicassoStickerTextures"/>): null textures until <see cref="Ready"/>.</summary>
public sealed class PicassoStickerTexture
{
	public int Id { get; set; }
	public string Key { get; set; } = "";
	public PicassoStickerDesign Design { get; set; }
	public bool HasBack { get; set; }
	public bool Ready { get; set; }
	public Texture Colour { get; set; }
	public Texture Info { get; set; }
	/// <summary>The border's outline (sticker units, x,y pairs), for effects run round it.</summary>
	public List<float> BorderPath { get; set; } = new List<float>();
	public List<string> Errors { get; set; } = new List<string>();
}
