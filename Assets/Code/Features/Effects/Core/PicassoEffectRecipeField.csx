/// <summary>
/// One setting the Effects workspace's controls read from a script (<see cref="PicassoEffectRecipe"/>): a top-level
/// line <c>owner.Field = value;</c> (owner a layer's name, or <c>Effect</c>), with where its value sits in the script.
/// </summary>
public sealed class PicassoEffectRecipeField
{
	/// <summary>The layer's name in the script, or <see cref="PicassoEffectRecipe.EffectOwner"/>.</summary>
	public string Owner { get; set; } = "";

	/// <summary>The field's name ("Color", "Size").</summary>
	public string Field { get; set; } = "";

	/// <summary>The value as written ("Color.Parse( \"#ffcc33\" )", "2.5", "Joint.Head").</summary>
	public string Code { get; set; } = "";

	/// <summary>
	/// Whether the controls may change it: one top-level line whose value is written out plainly (a number, a colour,
	/// a choice …). False when it is set twice at the top or from a sum or a name: then the code decides.
	/// </summary>
	public bool Plain { get; set; } = true;

	/// <summary>Whether the script also changes it while it plays (in a function or a particle function).</summary>
	public bool InCode { get; set; }

	/// <summary>The top-level line: where it starts, and just past its <c>;</c>.</summary>
	public int Start { get; set; } = -1;
	public int End { get; set; } = -1;

	/// <summary>Where its value starts, and where the <c>;</c> after it is.</summary>
	public int ValueStart { get; set; } = -1;
	public int ValueEnd { get; set; } = -1;
}
