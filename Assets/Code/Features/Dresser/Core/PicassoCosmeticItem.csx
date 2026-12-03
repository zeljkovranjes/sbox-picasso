/// <summary>
/// One item the Dresser offers: a stock clothing resource, what it is called, which shelf it sits on, its picture and
/// model, and whether it is pinned to one joint (and which) or follows the whole body.
/// </summary>
public sealed class PicassoCosmeticItem
{
	/// <summary>The clothing resource's path, what a worn cosmetic keeps.</summary>
	public string Path { get; set; } = "";
	public string Title { get; set; } = "";

	/// <summary>The Dresser shelf: "Head", "Face", "Torso", "Arms", "Hands", "Legs", "Feet" or "Accessories".</summary>
	public string Shelf { get; set; } = "";

	/// <summary>Its picture (a texture path), and its model.</summary>
	public string Icon { get; set; } = "";
	public string Model { get; set; } = "";

	/// <summary>The model's material group it is shown in ("" for the default): colour variants share one model.</summary>
	public string MaterialGroup { get; set; } = "";

	/// <summary>Whether its picture drew (<see cref="PicassoCosmeticPicture"/>: unknown, drawn, failed), found once.</summary>
	public int Picture { get; set; }

	/// <summary>The joint it is pinned to ("head", "neck", "hand"), or "" when it follows the whole body.</summary>

	/// <summary>
	/// Its versions made for the human citizen body, male and female, where they ship ("" where they don't): worn on
	/// that body, they fit as they were made.
	/// </summary>
	public string HumanModel { get; set; } = "";
	public string HumanFemaleModel { get; set; } = "";
	public string Joint { get; set; } = "";

	public bool Pinned => Joint != "";
}
