/// <summary>The effects worn on a character you aren't on now (see <see cref="PicassoEffectLibrary.WornOn"/>).</summary>
public sealed class PicassoEffectsWornOn
{
	/// <summary>The character, as <see cref="PicassoEffectLibrary.KeyOf"/> names it.</summary>
	public string Character { get; set; } = "";
	/// <summary>The ids of the effects worn on it, in the order put on.</summary>
	public List<string> Worn { get; set; } = new List<string>();
}
