/// <summary>
/// One pose the Dresser can hold your character in: a still sequence of the citizen's (its idle, sitting, crouching
/// poses; its bind pose is the A-pose), and whether the upper arms are raised level from it (the T-pose).
/// </summary>
public sealed class PicassoPose
{
	public string Name { get; set; } = "";

	/// <summary>The model's sequence to hold, e.g. "IdlePose_Default".</summary>
	public string Sequence { get; set; } = "";

	/// <summary>Whether the upper arms are raised to point straight out to the sides.</summary>
	public bool ArmsLevel { get; set; }
}
