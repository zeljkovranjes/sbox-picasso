/// <summary>
/// A sticker design carried with a skin (exported, published, sent to other players): its name, as the skin's
/// <c>Sticker( "name" )</c> statements give it, and its sticker code (<see cref="PicassoStickerCode"/>). Only your own
/// designs travel: stock ones are known everywhere.
/// </summary>
public sealed class PicassoItemStickerDesign
{
	public string Name { get; set; } = "";
	public string Code { get; set; } = "";
}
