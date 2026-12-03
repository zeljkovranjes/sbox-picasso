/// <summary>
/// One layer a script makes at its top (<c>var sparks = Sprite();</c>, <c>var ring = Draw( Shapes.Circle );</c>) and
/// the plain lines that set it up, as the Effects workspace reads them (<see cref="PicassoEffectRecipe"/>).
/// </summary>
public sealed class PicassoEffectRecipeLayer
{
	/// <summary>Its name in the script.</summary>
	public string Name { get; set; } = "";

	/// <summary>What makes it: "Sprite", "Light", "Trail", "Draw", "Beam" or "Ghost" (Afterimage() reads as Ghost).</summary>
	public string Kind { get; set; } = "Sprite";

	/// <summary>A drawn layer's shape as written between <c>Draw(</c> and <c>)</c> ("Shapes.Heart", "ring").</summary>
	public string ShapeCode { get; set; } = "";

	/// <summary>Where the shape is written in the script (Draw layers), -1 for none.</summary>
	public int ShapeStart { get; set; } = -1;
	public int ShapeEnd { get; set; } = -1;

	/// <summary>Its declaration: where it starts and just past its <c>;</c>.</summary>
	public int Start { get; set; } = -1;
	public int End { get; set; } = -1;

	/// <summary>Its plain top-level settings, in the order written.</summary>
	public List<PicassoEffectRecipeField> Fields { get; set; } = new List<PicassoEffectRecipeField>();

	/// <summary>Whether code other than its plain lines names it (a function, a particle function, a sum): it can't be removed from the controls.</summary>
	public bool UsedInCode { get; set; }

	/// <summary>Its setting <paramref name="field"/>, or null when the script leaves it as it comes.</summary>
	public PicassoEffectRecipeField Field( string field )
	{
		foreach ( var f in Fields ) if ( f.Field == field ) return f;
		return null;
	}
}
