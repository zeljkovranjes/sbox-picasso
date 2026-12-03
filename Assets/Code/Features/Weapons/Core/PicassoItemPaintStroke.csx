/// <summary>
/// One brush stroke, kept as what was done rather than as pixels, so a skin's paint is a few hundred characters of
/// code: the tool (see <see cref="PicassoPaintTools"/>), the colour ("#rrggbb"), the edge's softness (0 to 1), the seed
/// its spray dots came from, and its points packed as text (<see cref="PicassoItemPaintPoints"/>). A fill has no
/// points: it covers the whole part. Each stroke can be edited on its own afterwards: its finish (see
/// <see cref="PicassoPaintFinishes"/>, "" for plain paint), how opaque it is and how wide (its dabs' radii scaled).
/// Played back by <see cref="PicassoItemPaintPlayer"/> on a canvas (an item part's, or a body layer, where
/// <see cref="Part"/> names the body part it keeps to).
/// </summary>
public sealed class PicassoItemPaintStroke
{
	public string Tool { get; set; } = "brush";
	public string Colour { get; set; } = "#ffffff";
	public float Softness { get; set; } = 0.5f;
	public int Seed { get; set; }

	/// <summary>The points, packed (see <see cref="PicassoItemPaintPoints"/>); "" for a fill.</summary>
	public string Points { get; set; } = "";

	/// <summary>Its finish's name (<see cref="PicassoPaintFinishes"/>); "" is plain paint.</summary>
	public string Finish { get; set; } = "";

	/// <summary>How much it covers, 0 to 1 (1 as painted).</summary>
	public float Opacity { get; set; } = 1f;

	/// <summary>Its width: each dab's radius times this (1 as painted).</summary>
	public float Scale { get; set; } = 1f;

	/// <summary>The body part it keeps to on a body layer (<see cref="PicassoPaintParts"/>); 0 on an item's part.</summary>
	public int Part { get; set; }

	/// <summary>The body paint layer it lies on (Paint's layer id); 0 on items and for strokes painted before layers.</summary>
	public int Layer { get; set; }

	/// <summary>Whether it fills the whole part.</summary>
	public bool Fills => Tool == "fill";

	/// <summary>Whether its finish, opacity or size were changed after it was painted.</summary>
	public bool Edited => (Finish ?? "") != "" || Opacity != 1f || Scale != 1f;

	/// <summary>A copy.</summary>
	public PicassoItemPaintStroke Copy()
	{
		var copy = new PicassoItemPaintStroke();
		copy.Tool = Tool;
		copy.Colour = Colour;
		copy.Softness = Softness;
		copy.Seed = Seed;
		copy.Points = Points;
		copy.Finish = Finish;
		copy.Opacity = Opacity;
		copy.Scale = Scale;
		copy.Part = Part;
		copy.Layer = Layer;
		return copy;
	}
}
