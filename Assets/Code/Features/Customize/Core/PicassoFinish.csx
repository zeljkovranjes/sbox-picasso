/// <summary>
/// One material finish the head can be given, the same as the Player Model Selector's stock finishes: an engine
/// material (shipped with every install), coloured and made metal or not. The head keeps its own bumps under it.
/// </summary>
public sealed class PicassoFinish
{
	/// <summary>Its name, as offered: "Gold", "Clay", …</summary>
	public string Name { get; set; } = "";

	/// <summary>The engine material it is made from.</summary>
	public string Material { get; set; } = "";

	/// <summary>Its colour, 0 to 1 each, until you tint it.</summary>
	public float Red { get; set; } = 1f;
	public float Green { get; set; } = 1f;
	public float Blue { get; set; } = 1f;

	/// <summary>How metal it is, 0 to 1.</summary>
	public float Metalness { get; set; }
}
