/// <summary>
/// What the host reads out of a published effect, weapon effect, skin or finish (the owning system's own JSON,
/// <c>{"Name","Weapon","Source"}</c>, where a skin's <c>Weapon</c> is the key of what it was made on, a weapon's or a
/// cosmetic's, as the skin API has it; effects and finishes have none): the script its fingerprint is taken from, and
/// a skin's key. Plain data; anything else in the JSON is ignored.
/// </summary>
public sealed class PicassoSharePayload
{
	public string Name { get; set; } = "";
	public string Weapon { get; set; } = "";
	public string Source { get; set; } = "";
}
