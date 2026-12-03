/// <summary>
/// One body proportion you can change (height, head size, arm length …): what it is called, which callout part it
/// belongs to, which stretches of the skeleton it sizes and how, and how far. An amount of -1..1 makes the bones
/// <c>1 - Reach</c> to <c>1 + Reach</c> times their size (<see cref="Factor"/>).
/// </summary>
public sealed class PicassoBodyDial
{
	/// <summary>The saved name, lower case: "height", "head", "arm_length" …</summary>
	public string Name { get; set; } = "";

	/// <summary>What a player reads: "Character size", "Head size" …</summary>
	public string Label { get; set; } = "";

	/// <summary>The callout part whose panel holds it ("Head", "Torso" …); "Body" for the whole body.</summary>
	public string Part { get; set; } = "";

	public PicassoBodyDialKind Kind { get; set; }

	/// <summary>The stretches it sizes; none for the whole body (it sizes from the skeleton's roots).</summary>
	public List<PicassoBodySegment> Segments { get; set; } = new List<PicassoBodySegment>();

	/// <summary>How far a full amount changes the size: 0.2 is 80% to 120%.</summary>
	public float Reach { get; set; } = 0.2f;

	/// <summary>
	/// How far out from its bones the dial's handle on the body stands, in inches on a citizen-sized model (72 tall):
	/// about the part's half thickness. 0 for a dial dragged at its end (lengths).
	/// </summary>
	public float Out { get; set; }

	/// <summary>The size factor for <paramref name="amount"/> (clamped to -1..1).</summary>
	public float Factor( float amount ) => 1f + Math.Clamp( amount, -1f, 1f ) * Reach;

	/// <summary>Whether it sizes the whole body from the skeleton's roots.</summary>
	public bool IsWhole() => Segments.Count == 0;
}
