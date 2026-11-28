/// <summary>
/// How the weapon skin palette (<see cref="PicassoFxCraftSkinColours"/>) finds a finish's tint by name, as the weapon's
/// owner's items resolve it here: the engine side overrides <see cref="ColourOf"/> (stock, preset and the owner's own
/// finishes); tests use a fake. This base knows none. (Its members name only plain types: Breen can't load a script
/// class whose script base names script types.)
/// </summary>
public class PicassoFxCraftFinishes
{
	/// <summary>The colour ("#rrggbb") of the finish called <paramref name="name"/>, "" when there is none.</summary>
	public virtual string ColourOf( string name ) => "";
}
