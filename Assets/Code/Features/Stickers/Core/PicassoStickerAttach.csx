/// <summary>
/// An effect from your library worn on a sticker while it is on: at a point on it (<see cref="X"/>, <see cref="Y"/> in
/// the sticker's units, -1 to 1, y up), or along its border (<see cref="Border"/>: its sprites come from the border's
/// path, so sparks can run round the edge).
/// </summary>
public sealed class PicassoStickerAttach
{
	public string Effect { get; set; } = "";
	public bool Border { get; set; }
	public float X { get; set; }
	public float Y { get; set; }

	public PicassoStickerAttach Copy()
	{
		var a = new PicassoStickerAttach();
		a.Effect = Effect;
		a.Border = Border;
		a.X = X;
		a.Y = Y;
		return a;
	}
}
