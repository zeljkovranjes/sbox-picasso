/// <summary>
/// One callout on your character: its name, which screen column its label stands in, and where its anchor goes.
/// Player models differ, so a part lists the points it can use, most specific first; each name is looked up as an
/// attachment, then as a bone, and a model with none of them shows no callout for the part. A paired part (hands,
/// feet, …) also lists its other side and anchors whichever side faces its column.
/// </summary>
public sealed class PicassoCalloutPart
{
	/// <summary>The label, e.g. "Hands".</summary>
	public string Name { get; set; } = "";

	/// <summary>The label column: -1 left of the body on screen, 1 right of it.</summary>
	public int Column { get; set; } = 1;

	/// <summary>Attachment or bone names to anchor on, most specific first.</summary>
	public List<string> Points { get; set; } = new List<string>();

	/// <summary>The same for the other side of a paired part; empty for one down the middle.</summary>
	public List<string> MirrorPoints { get; set; } = new List<string>();

	/// <summary>
	/// From the point to the anchor in the character's own space, e.g. out to the skin's surface. In inches on a
	/// citizen-sized model (72 tall); scaled to the model's height.
	/// </summary>
	public float AnchorForward { get; set; }
	public float AnchorUp { get; set; }

	/// <summary>
	/// Whether the part is a surface with a front, as the face and the chest are: it shows only while its front faces
	/// the camera. The front is the attachment's own facing (the eyes look where the face points), or the body's.
	/// </summary>
	public bool FrontOnly { get; set; }

	/// <summary>
	/// Body groups the part edits, by name (any case): a model's group of that name with two or more real choices
	/// gets a dropdown in the part's panel, e.g. the citizen's Head, another model's gloves or shoes.
	/// </summary>
	public List<string> BodyGroups { get; set; } = new List<string>();

	/// <summary>
	/// Whether the part's panel also takes the model's body groups no part names, so nothing a model offers is out
	/// of reach. One part does: Torso.
	/// </summary>
	public bool TakesOtherGroups { get; set; }

	/// <summary>Whether the part's panel holds the skin tone (it colours the whole body).</summary>
	public bool EditsSkin { get; set; }

	/// <summary>Whether the part's panel holds the eyes (iris, white, glow, sizes, pattern; see <see cref="PicassoEyes"/>).</summary>
	public bool EditsEyes { get; set; }

	/// <summary>
	/// Whether the label stays in its own <see cref="Column"/> however the body turns: for a part on the body's middle
	/// line (torso, eyes), which has no side of its own, so its label doesn't jump across the body.
	/// </summary>
	public bool KeepsColumn { get; set; }

	/// <summary>Whether the part's panel holds the face shapes (the model's morphs).</summary>
	public bool EditsFace { get; set; }

	/// <summary>How far the camera comes to the part when it opens, in inches on a citizen-sized model.</summary>
	public float FocusDistance { get; set; } = 50f;

	/// <summary>
	/// Whether the camera looks straight at the part when it opens (at its <see cref="FocusPoints"/>, or between a pair's
	/// two sides), from <see cref="FocusDown"/> degrees above, rather than coming at its anchor from the side.
	/// </summary>
	public bool LooksStraight { get; set; }

	/// <summary>
	/// The piece its paint goes over: "face" (the Head), "chest" (the Torso and Arms), "legs", "hands", "feet", or ""
	/// for a part without paint. Parts naming the same piece share one paint.
	/// </summary>
	public string Paint { get; set; } = "";

	/// <summary>How far the camera looks down when it looks straight at the part, in degrees (the feet from above).</summary>
	public float FocusDown { get; set; }

	/// <summary>
	/// Attachment or bone names the camera looks at when the part opens, most specific first (looked up as the anchor
	/// points are); empty looks at the anchor. The Head looks at the eyes, the middle of the face, not the crown.
	/// </summary>
	public List<string> FocusPoints { get; set; } = new List<string>();

	/// <summary>
	/// Whether the part opens as the face itself to shape, with a drawn head beside it, instead of a panel: the camera
	/// looks straight at it (the Face). A model without its features opens the panel after all.
	/// </summary>
	public bool Sculpts { get; set; }
}
