/// <summary>
/// One call of an effect script on its wearer's stickers (<c>Stickers.Flash( 0.4 )</c>, <c>Stickers.Material( "Gold", 2 )</c>):
/// what to do (<see cref="Action"/>: Flash, Glow, BorderRun, Material, Colour or Effect), with what (a material's
/// name, a colour as #rrggbb, an effect's name), for how long and on which sticker (-1 every one). A call from a weapon
/// effect (<see cref="Weapon"/>: one the held weapon's skin carries, or the skin's own script) reaches that skin's
/// stickers when it has any, its sticker numbers counted from the skin's first. The stickers feature takes the calls
/// each frame; at most <see cref="MaxPerFrame"/> wait.
/// </summary>
public sealed class PicassoFxStickerCall
{
	public const int MaxPerFrame = 16;

	public string Action { get; set; } = "";
	public string Value { get; set; } = "";
	public bool Border { get; set; }
	public float Seconds { get; set; }
	public int Index { get; set; } = -1;
	/// <summary>Made by a weapon effect (the effects system sets it when it hands the call over).</summary>
	public bool Weapon { get; set; }
}
