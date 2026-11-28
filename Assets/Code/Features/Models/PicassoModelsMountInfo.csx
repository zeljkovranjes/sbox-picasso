/// <summary>A game the Sandbox game can mount, as its own list describes it (read through JSON: scripts can't reach the engine's type).</summary>
public sealed class PicassoModelsMountInfo
{
	public string Ident { get; set; } = "";
	public string Title { get; set; } = "";
	public bool Available { get; set; }
	public bool Mounted { get; set; }
}
