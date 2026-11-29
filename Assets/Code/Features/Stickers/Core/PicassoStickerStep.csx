/// <summary>
/// One step undo takes back: your whole sticker set as it was before it (<see cref="Set"/>), or the stickers a weapon
/// skin carried before it (<see cref="Stickers"/> of skin <see cref="Skin"/> on item <see cref="Key"/>, the item's world
/// model path).
/// </summary>
public sealed class PicassoStickerStep
{
	public PicassoStickerSet Set { get; set; }
	public string Key { get; set; } = "";
	public int Skin { get; set; } = -1;
	public List<PicassoStickerPlacement> Stickers { get; set; }

	/// <summary>Whether it is a step on a weapon skin's stickers (else on your set).</summary>
	public bool OnSkin => Stickers is not null;

	/// <summary>A step on your set: a copy of <paramref name="set"/>.</summary>
	public static PicassoStickerStep OfSet( PicassoStickerSet set )
	{
		var step = new PicassoStickerStep();
		step.Set = set.Copy();
		return step;
	}

	/// <summary>A step on skin <paramref name="skin"/> of <paramref name="key"/>: a copy of <paramref name="stickers"/>.</summary>
	public static PicassoStickerStep OfSkin( string key, int skin, List<PicassoStickerPlacement> stickers )
	{
		var step = new PicassoStickerStep();
		step.Key = key ?? "";
		step.Skin = skin;
		step.Stickers = new List<PicassoStickerPlacement>();
		if ( stickers is null ) return step;
		foreach ( var p in stickers )
		{
			if ( p is not null ) step.Stickers.Add( p.Copy() );
		}

		return step;
	}
}
