/// <summary>
/// One built-in preset in the shared preset library (<see cref="PicassoItemPresets"/>): a finish or a skin, as code, with
/// what makes it different from every other preset and the gallery category it shows under.
/// </summary>
public sealed class PicassoItemPreset
{
	public const string FinishKind = "finish";
	public const string SkinKind = "skin";

	/// <summary>Finishes: materials (finish code).</summary>
	public const string FinishCategory = "finish";
	/// <summary>Skins with a pattern and no motion or script.</summary>
	public const string PatternCategory = "pattern";
	/// <summary>Skins with a motion (colours running along the item) and no script.</summary>
	public const string MotionCategory = "motion";
	/// <summary>Skins with a script: code that runs while the item is held.</summary>
	public const string ScriptCategory = "script";

	public string Name { get; set; } = "";

	/// <summary><see cref="FinishKind"/> (finish code) or <see cref="SkinKind"/> (skin code).</summary>
	public string Kind { get; set; } = "";

	/// <summary><see cref="FinishCategory"/>, <see cref="PatternCategory"/>, <see cref="MotionCategory"/> or <see cref="ScriptCategory"/>.</summary>
	public string Category { get; set; } = "";

	public string Source { get; set; } = "";

	/// <summary>What makes it unlike the others, in a few words (shown in the gallery).</summary>
	public string About { get; set; } = "";

	/// <summary>Whether its look moves: a motion, a scrolling pattern or a script.</summary>
	public bool Animated { get; set; }

	/// <summary>A category's title as the gallery shows it: "Finishes", "Patterns", "Motion" or "Scripted"; "" for none of them.</summary>
	public static string CategoryTitle( string category )
	{
		if ( category == FinishCategory ) return "Finishes";
		if ( category == PatternCategory ) return "Patterns";
		if ( category == MotionCategory ) return "Motion";
		if ( category == ScriptCategory ) return "Scripted";
		return "";
	}
}
