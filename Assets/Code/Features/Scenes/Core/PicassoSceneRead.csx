/// <summary>A scene file as read: the file (null when it couldn't be), why not, and how many items were left out.</summary>
public sealed class PicassoSceneRead
{
	public PicassoSceneFile File { get; set; }
	public string Problem { get; set; } = "";
	public int Dropped { get; set; }
}
