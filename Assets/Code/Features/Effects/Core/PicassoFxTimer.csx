/// <summary>A pending timer as a script holds it (<c>var t = After( 2, Fade );</c>): <c>t.Cancel()</c> stops it, <c>t.Running</c> says whether it is still pending. See <see cref="PicassoFxTimers"/>.</summary>
public sealed class PicassoFxTimer
{
	public PicassoFxTimers Owner { get; set; }
	public int Slot { get; set; } = -1;
	public int Serial { get; set; }
}
