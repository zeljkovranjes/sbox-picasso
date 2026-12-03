/// <summary>
/// One player using a share (Wear, Use, Keep a copy: the Steam Workshop's subscribe), a row of the host's use table:
/// which share, who (Steam id, as text), when (UTC ticks, host clock). Plain data.
/// </summary>
public sealed class PicassoShareUse
{
	public string Share { get; set; } = "";
	public string User { get; set; } = "";
	public long At { get; set; }
}
