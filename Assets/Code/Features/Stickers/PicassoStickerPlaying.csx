/// <summary>A reaction playing on one sticker of one player: what, with what (a material or colour), for how long, and how long is left.</summary>
public sealed class PicassoStickerPlaying
{
	public string Player { get; set; } = "";
	public int Index { get; set; }
	public string Action { get; set; } = "";
	public string Value { get; set; } = "";
	public float Seconds { get; set; } = 1f;
	public float Left { get; set; }
}
