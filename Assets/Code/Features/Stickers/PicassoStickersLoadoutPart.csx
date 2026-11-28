/// <summary>The stickers you wear (body, cosmetics and weapons, your designs packed in); body stickers skip another character.</summary>
public sealed class PicassoStickersLoadoutPart : PicassoLoadoutPart
{
	public override string Key() => "stickers";
	public override string Title() => "Stickers";
	public override string Icon() => "/ui/actions/sticker.svg";
	public override int Order() => 30;
	public override bool ForCharacter() => false;

	public override string Export( Scene scene )
	{
		var stickers = scene.GetSystem<PicassoStickerSystem>();
		return stickers is null ? "" : stickers.Export();
	}

	public override string Apply( Scene scene, string text )
	{
		var stickers = scene.GetSystem<PicassoStickerSystem>();
		return stickers is null ? "" : stickers.Import( text ?? "" );
	}

	public override string Describe( string text )
	{
		var set = PicassoStickerSystem.Read( text );
		var count = set is null ? 0 : set.Placements.Count;
		return count == 0 ? "No stickers" : count == 1 ? "1 sticker" : $"{count} stickers";
	}
}
