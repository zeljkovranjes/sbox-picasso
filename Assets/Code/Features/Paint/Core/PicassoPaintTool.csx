/// <summary>
/// One painting tool and how its dabs land on the skin: how big a dab is against the size you set, how soft its edge,
/// how much paint one dab lays (flow), how close dabs follow each other along a stroke, and whether it scatters dots,
/// glows, rubs paint out, fills the whole part at once, has a grain (crayon, pencil), a flat nib (calligraphy), or
/// draws a shape's points (an outline joined corner to corner, or a solid shape filled when its points close).
/// Plain data; see <see cref="PicassoPaintTools"/> for the set.
/// </summary>
public sealed class PicassoPaintTool
{
	/// <summary>Its name, lower case; its icon is <c>/ui/actions/&lt;name&gt;.svg</c>.</summary>
	public string Name { get; set; } = "";

	/// <summary>Shown on hover.</summary>
	public string Title { get; set; } = "";

	/// <summary>A dab's radius against the size you set (1: the size itself).</summary>
	public float SizeScale { get; set; } = 1f;

	/// <summary>Whether the edge's softness follows the softness you set; false for a fixed edge (see <see cref="Feather"/>).</summary>
	public bool Soft { get; set; }

	/// <summary>A fixed edge's softness, 0 (hard) to 1 (soft all the way in), when the tool isn't <see cref="Soft"/>.</summary>
	public float Feather { get; set; }

	/// <summary>How much paint one dab lays, 0 to 1.</summary>
	public float Flow { get; set; } = 1f;

	/// <summary>The gap between dabs along a stroke, against the dab's radius.</summary>
	public float Spacing { get; set; } = 0.3f;

	/// <summary>Scatters fine dots over the dab instead of covering it (the spray can).</summary>
	public bool Scatters { get; set; }

	/// <summary>Takes paint away instead of laying it.</summary>
	public bool Erases { get; set; }

	/// <summary>Fills the whole part with one click.</summary>
	public bool Fills { get; set; }

	/// <summary>Lays a bright core in a soft halo of the colour (neon).</summary>
	public bool Glows { get; set; }

	/// <summary>
	/// How much of the paper's grain shows through, 0 (none) to 1 (only the grain's tops take paint): a fixed pattern
	/// of the canvas's texels, so a stroke played back lands the same.
	/// </summary>
	public float Grain { get; set; }

	/// <summary>The nib's thickness across against its width (1: round; calligraphy is flat, at 45 degrees).</summary>
	public float Flat { get; set; } = 1f;

	/// <summary>Draws a shape's outline: every point joined to the last, however far (no island break).</summary>
	public bool Outlines { get; set; }

	/// <summary>Fills a shape: its points are the corners, filled once the last one closes on the first.</summary>
	public bool Solid { get; set; }
}
