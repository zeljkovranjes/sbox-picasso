/// <summary>
/// One control of the Effects workspace's no-code editor (<see cref="PicassoEffectControls"/>): which field of a layer
/// (or of the effect) it writes, how it shows (a colour, a slider, a choice, a switch, a joint, a place), its range,
/// its default (how the language leaves the field when the script doesn't set it) and whether it waits under Advanced.
/// </summary>
public sealed class PicassoEffectControl
{
	public const string Colour = "colour";
	public const string Number = "number";
	public const string Choice = "choice";
	public const string Toggle = "toggle";
	/// <summary>A joint of the body, picked on the body in the 3D view or from a list.</summary>
	public const string Joint = "joint";
	/// <summary>Where it sits from its joint (forward, left, up inches), moved with the gizmo.</summary>
	public const string Offset = "offset";
	/// <summary>A drawn layer's shape (the argument of <c>Draw( … )</c>).</summary>
	public const string Shape = "shape";
	/// <summary>A sound by name (<c>layer.Sound = "zap";</c>): None or one of <see cref="PicassoFxSounds"/>.</summary>
	public const string Sound = "sound";

	/// <summary>The field in the script ("Color", "Size").</summary>
	public string Field { get; set; } = "";
	/// <summary>Its name on the page.</summary>
	public string Label { get; set; } = "";
	/// <summary>One of the kinds above.</summary>
	public string Kind { get; set; } = Number;
	/// <summary>What it does, in a sentence (its tooltip).</summary>
	public string Tip { get; set; } = "";
	/// <summary>Folded under Advanced.</summary>
	public bool Advanced { get; set; }

	// Numbers: the slider's range, its default, its step (0: free), the decimals shown and the unit
	public float Min { get; set; }
	public float Max { get; set; } = 1f;
	public float Default { get; set; }
	public float Step { get; set; }
	public int Decimals { get; set; } = 1;
	public string Unit { get; set; } = "";

	/// <summary>A colour's, choice's or switch's default as the page shows it ("#ffffff", "Point", "true").</summary>
	public string DefaultText { get; set; } = "";
	/// <summary>The default follows this other field while this one isn't set ("Size" for SizeEnd, "Color" for ColorEnd).</summary>
	public string DefaultFrom { get; set; } = "";

	/// <summary>A choice's namespace in the script ("ComesFrom": <c>ComesFrom.Ring</c>).</summary>
	public string Space { get; set; } = "";
	/// <summary>A choice's names as written in the script, and as the page shows them.</summary>
	public List<string> Choices { get; set; } = new List<string>();
	public List<string> ChoiceWords { get; set; } = new List<string>();
}
