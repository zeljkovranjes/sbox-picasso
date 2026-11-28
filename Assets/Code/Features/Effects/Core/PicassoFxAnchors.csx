/// <summary>
/// Places on the wearer that aren't the body's joints but can be a layer's <c>Joint</c>: a chain's tip
/// (<c>tail.Tip</c>), and later a weapon's part, a worn cosmetic or the seat. Each is a joint value from
/// <see cref="First"/> on (past every body joint), so <c>layer.Joint = tail.Tip;</c> works as any joint does. The run
/// hands its anchors to the body each frame; the body asks <see cref="Locate"/> for these values. Only ever the
/// wearer's own things: no anchor refers to another player.
/// </summary>
public class PicassoFxAnchors
{
	/// <summary>The first anchor value (body joints are below it).</summary>
	public const int First = 64;
	/// <summary>Chain tips: this plus the chain's place in the effect (0 to 3).</summary>
	public const int ChainTip = 64;

	/// <summary>Where the anchor last <see cref="Locate"/>d is, and its turn.</summary>
	public Vector3 At { get; set; }
	public Rotation Turn { get; set; } = Rotation.Identity;

	/// <summary>Whether <paramref name="joint"/> is an anchor value.</summary>
	public static bool Is( int joint ) => joint >= First;

	/// <summary>Finds anchor <paramref name="joint"/> now (<see cref="At"/>, <see cref="Turn"/>); false when it isn't there (the layer then sits at the body's middle).</summary>
	public virtual bool Locate( int joint ) => false;
}
