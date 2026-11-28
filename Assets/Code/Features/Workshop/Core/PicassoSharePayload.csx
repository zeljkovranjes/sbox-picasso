/// <summary>
/// What the host reads out of a published effect, weapon effect, skin or finish (the owning system's own JSON,
/// <c>{"Name","Weapon","Source","Params"}</c>, where a skin's <c>Weapon</c> is the key of what it was made on, a weapon's
/// or a cosmetic's, as the skin API has it; effects and finishes have none; <c>Params</c> is an effect's wearer knobs):
/// the script its fingerprint is taken from, a skin's key and an effect's knobs. Plain data; anything else in the JSON
/// is ignored.
/// </summary>
public sealed class PicassoSharePayload
{
	public string Name { get; set; } = "";
	public string Weapon { get; set; } = "";
	public string Source { get; set; } = "";
	public string Params { get; set; } = "";
}
