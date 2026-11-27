/// <summary>
/// One built-in preset in the shared preset library (<see cref="PicassoItemPresets"/>): a finish or a skin, as code, with
/// what makes it different from every other preset.
/// </summary>
public sealed class PicassoItemPreset
{
	public const string FinishKind = "finish";
	public const string SkinKind = "skin";

	public string Name { get; set; } = "";

	/// <summary><see cref="FinishKind"/> (finish code) or <see cref="SkinKind"/> (skin code).</summary>
	public string Kind { get; set; } = "";

	public string Source { get; set; } = "";

	/// <summary>What makes it unlike the others, in a few words (shown in the gallery).</summary>
	public string About { get; set; } = "";

	/// <summary>Whether its colour moves (a skin with a motion).</summary>
	public bool Animated { get; set; }
}
