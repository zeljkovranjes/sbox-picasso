/// <summary>The children (sub-emitters, and sprites made inside a sprite's moment function) one effect may still make this frame: <see cref="PicassoFxCaps.ChildrenPerFrame"/>, refilled by whoever runs it.</summary>
public sealed class PicassoFxSpawnBudget
{
	public int Left { get; set; } = PicassoFxCaps.ChildrenPerFrame;

	/// <summary>A new frame.</summary>
	public void Refill() => Left = PicassoFxCaps.ChildrenPerFrame;

	/// <summary>Takes up to <paramref name="count"/>; returns how many it gave.</summary>
	public int Take( int count )
	{
		var given = Math.Clamp( count, 0, Left );
		Left -= given;
		return given;
	}
}
