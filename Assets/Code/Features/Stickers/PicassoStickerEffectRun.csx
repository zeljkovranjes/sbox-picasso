/// <summary>
/// One effect script running on a sticker (<see cref="PicassoStickerEffects"/>): whose (player id) and which sticker
/// (placement index), the effect's name and script, where on the sticker (a point, or round its border), until when
/// (-1 while worn), the run and the pinned body it is placed by.
/// </summary>
public sealed class PicassoStickerEffectRun
{
	public string Player { get; set; } = "";
	public int Index { get; set; }
	public string Effect { get; set; } = "";
	public string Source { get; set; } = "";
	public bool Border { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	/// <summary>When it stops (game time); -1 while the sticker wears it.</summary>
	public float Until { get; set; } = -1f;
	/// <summary>Whether a sticker wears it (as opposed to a reaction playing it once).</summary>
	public bool Worn { get; set; }
	public PicassoEffectRun Run { get; set; }
	public PicassoFxBody Body { get; set; } = new PicassoFxBody();
	public PicassoFxActor Actor { get; set; }
	public PicassoStickerSlot Slot { get; set; }
	/// <summary>Where round the border it is (0 to 1), for border runs.</summary>
	public float Around { get; set; }
	/// <summary>Still wanted after the last look at what is worn.</summary>
	public bool Wanted { get; set; }
}
