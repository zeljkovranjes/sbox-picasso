/// <summary>One of your own sticker designs as kept: its name, its code (<see cref="PicassoStickerCode"/>) and when it was made.</summary>
public sealed class PicassoStickerSaved
{
	public string Name { get; set; } = "";
	public string Code { get; set; } = "";
	public long Created { get; set; }
}
