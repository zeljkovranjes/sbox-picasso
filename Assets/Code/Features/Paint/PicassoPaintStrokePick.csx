/// <summary>
/// A finished stroke picked to edit (right-click on its paint): where it lies (<see cref="Target"/>, a body part or an
/// item part; on the body also its <see cref="Layer"/>), its place in that canvas's stroke list (<see cref="Index"/>,
/// out of <see cref="Count"/>) and the stroke as it was when picked.
/// </summary>
public sealed class PicassoPaintStrokePick
{
	public PicassoPaintTarget Target { get; set; } = new PicassoPaintTarget();
	public string Layer { get; set; } = "";
	public int Index { get; set; } = -1;
	public int Count { get; set; }
	public PicassoItemPaintStroke Stroke { get; set; } = new PicassoItemPaintStroke();

	/// <summary>Whether it lies on the body (a layer), not an item.</summary>
	public bool OnBody => Target.Kind == PicassoPaintTarget.Body;

	/// <summary>The canvas's width in texels: a body layer's or an item part's.</summary>
	public int CanvasSize => OnBody ? PicassoPaintLayer.Size : PicassoItemPaintPoints.Size;

	/// <summary>How it reads in a menu heading: "BRUSH STROKE ON BODY, CHEST".</summary>
	public string Label()
	{
		var tool = Stroke.Tool ?? "brush";
		var name = tool == "" ? "Stroke" : char.ToUpperInvariant( tool[0] ) + tool.Substring( 1 );
		return (Stroke.Fills ? "Fill" : name + " stroke").ToUpperInvariant() + " ON " + Target.Label();
	}
}
