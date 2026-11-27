/// <summary>
/// One handle on the face (a brow, a mouth corner, the chin, …): where it sits, and which morphs dragging it moves.
/// Dragged up it sets the Up morphs, down the Down ones; out (away from the face's middle; for a handle down the
/// middle, toward the character's left) the Out ones, in the In ones. A handle on one side has a mirror on the other
/// that moves with it.
/// </summary>
public sealed class PicassoFaceHandle
{
	/// <summary>What it is, shown on hover, e.g. "Mouth corner".</summary>
	public string Name { get; set; } = "";

	/// <summary>Which piece of the drawn head it is: "brow", "eye", "upper-lip", …</summary>
	public string Art { get; set; } = "";

	/// <summary>
	/// Where it sits, from the "eyes" attachment, in inches on a citizen-sized model: up, forward, and across toward
	/// its side (the character's left for "L", its right for "R"; 0 for a handle down the middle).
	/// </summary>
	public float Up { get; set; }
	public float Forward { get; set; }
	public float Across { get; set; }

	/// <summary>Its side, as the morphs name it: "L" (the character's left), "R", or "" down the middle.</summary>
	public string Side { get; set; } = "";

	/// <summary>The morphs each way moves, already picked for its side; empty for a way it doesn't move.</summary>
	public List<string> UpMorphs { get; set; } = new List<string>();
	public List<string> DownMorphs { get; set; } = new List<string>();
	public List<string> OutMorphs { get; set; } = new List<string>();
	public List<string> InMorphs { get; set; } = new List<string>();

	/// <summary>Its mirror on the other side, as an index into the same list; -1 for none.</summary>
	public int Mirror { get; set; } = -1;

	/// <summary>Whether any way moves anything.</summary>
	public bool Moves => UpMorphs.Count > 0 || DownMorphs.Count > 0 || OutMorphs.Count > 0 || InMorphs.Count > 0;
}
