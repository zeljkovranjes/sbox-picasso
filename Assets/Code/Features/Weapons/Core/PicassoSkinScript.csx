/// <summary>
/// A player's own skin motion, run in place of a stock one (see <see cref="PicassoSkinAnimator.Run"/>): given a frame's
/// inputs (time, band, how far along, palette), it sets the outputs (colour and cover, glow, sheen, shade) and returns
/// true; false leaves the stock motion to run. The base runs nothing. The script VM drives skins by overriding
/// <see cref="Run"/> (a plain base class, as Breen has no interfaces), within its own instruction budget.
/// </summary>
public class PicassoSkinScript
{
	public virtual bool Run( PicassoSkinFrame frame ) => false;
}
