/// <summary>One face slider: a label, the region it sits under, and the morphs it moves together.</summary>
public sealed class PicassoFaceSlider
{
	/// <summary>The face region it is listed under, e.g. "Mouth".</summary>
	public string Region { get; set; } = "";

	/// <summary>What it is called, e.g. "Smile".</summary>
	public string Label { get; set; } = "";

	/// <summary>The shape it moves, e.g. "mouthSmile" (without the _L/_R of its morphs).</summary>
	public string Shape { get; set; } = "";

	/// <summary>The shape on its other side, e.g. "jawRight" for "jawLeft"; "" when it has none.</summary>
	public string Mirror { get; set; } = "";

	/// <summary>The morphs it sets, both sides of a left/right pair.</summary>
	public List<string> Morphs { get; set; } = new List<string>();
}
