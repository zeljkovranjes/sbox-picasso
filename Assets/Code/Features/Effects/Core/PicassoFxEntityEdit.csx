/// <summary>
/// What a player changed on one of an entity's own effects (<see cref="PicassoFxEntityDesign"/>): which effect (its
/// group, in the order they are found on the entity), its colour ("#rrggbb", "" as made), whether it shows, and the
/// Picasso effect script that replaces it ("" for none). Engine-free.
/// </summary>
public sealed class PicassoFxEntityEdit
{
	public int Group { get; set; }
	public string Colour { get; set; } = "";
	public bool On { get; set; } = true;
	public string Swap { get; set; } = "";

	/// <summary>Whether it changes nothing (the effect as made).</summary>
	public bool AsMade => Colour == "" && On && Swap == "";
}
