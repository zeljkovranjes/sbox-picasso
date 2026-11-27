/// <summary>One step back: a layer's pixels as they were before a stroke, a fill or a clear.</summary>
public sealed class PicassoPaintUndo
{
	public string Layer { get; set; } = "";
	public Color[] Pixels { get; set; }
}
