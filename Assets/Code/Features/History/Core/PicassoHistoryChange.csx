/// <summary>
/// One thing Picasso changed on your character compared with your original one, as History lists it: the part it
/// belongs to (<see cref="PicassoHistoryWords"/>'s part keys), what kind of change it is, a key that finds it again
/// when it is reset (an item's path, an effect's id, a body group), and its name and what it is, for people.
/// </summary>
public sealed class PicassoHistoryChange
{
	/// <summary>The part whose state a reset changes ("model", "look", "paint", "cosmetics", "effects", "weapons", "viewmodel", "stickers").</summary>
	public string Part { get; set; } = "";

	/// <summary>What kind of change it is within its part ("face", "worn", "removed", "skin" …).</summary>
	public string Kind { get; set; } = "";

	/// <summary>What finds it again when it is reset ("" when the kind is enough).</summary>
	public string Key { get; set; } = "";

	/// <summary>Its name in game terms ("Gas mask", "Face shape").</summary>
	public string Name { get; set; } = "";

	/// <summary>What it is, one short line ("Cosmetic", "Skin: Gold rush").</summary>
	public string Detail { get; set; } = "";
}
