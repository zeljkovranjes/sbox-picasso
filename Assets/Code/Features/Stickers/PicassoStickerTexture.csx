/// <summary>One design's pictures (see <see cref="PicassoStickerTextures"/>): null textures until <see cref="Ready"/>.</summary>
public sealed class PicassoStickerTexture
{
	public int Id { get; set; }
	public string Key { get; set; } = "";
	/// <summary>A picker's picture: the front print alone, no <see cref="Info"/> (see <see cref="PicassoStickerTextures.Thumb"/>).</summary>
	public bool Thumb { get; set; }
	/// <summary>Read from disk: the texture is the engine's, never disposed here.</summary>
	public bool Loaded { get; set; }
	public PicassoStickerDesign Design { get; set; }
	public bool HasBack { get; set; }
	public bool Ready { get; set; }
	public Texture Colour { get; set; }
	public Texture Info { get; set; }
	/// <summary>The border's outline (sticker units, x,y pairs), for effects run round it.</summary>
	public List<float> BorderPath { get; set; } = new List<float>();
	public List<string> Errors { get; set; } = new List<string>();
	/// <summary>How many show it now (see <see cref="PicassoStickerTextures.Use"/>): its textures are freed only at none.</summary>
	public int Users { get; set; }
	/// <summary>When it was last asked for, taken or let go (<see cref="RealTime.Now"/>).</summary>
	public float TouchedAt { get; set; }
}
