/// <summary>How a player moved last frame (on the ground, crouched, running, alive), so stickers hear the edges.</summary>
public sealed class PicassoStickerMover
{
	public bool Known { get; set; }
	public bool Grounded { get; set; }
	public bool Ducking { get; set; }
	public bool Sprinting { get; set; }
	public bool Alive { get; set; } = true;
}
