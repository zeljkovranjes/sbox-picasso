/// <summary>
/// An outfit: everything you made a character look like, as one thing to keep, wear again and publish. Your look from
/// Customize (body groups, skin, face, paints), the cosmetics from the Dresser, the effects you wear, and the paint
/// painted on, for the character (player model) it was made on. Plain data, saved as JSON.
/// </summary>
public sealed class PicassoOutfit
{
	public string Name { get; set; } = "";

	/// <summary>The player model it was made on.</summary>
	public string Model { get; set; } = "";

	public PicassoLook Look { get; set; } = new PicassoLook();
	public List<PicassoCosmetic> Cosmetics { get; set; } = new List<PicassoCosmetic>();

	/// <summary>The effects worn (the Effects system's own JSON); empty for none.</summary>
	public string Effects { get; set; } = "";

	/// <summary>The paint painted on (the Paint system's own JSON); empty for none.</summary>
	public string Paint { get; set; } = "";

	/// <summary>When it was kept, in UTC ticks.</summary>
	public long Created { get; set; }
}
