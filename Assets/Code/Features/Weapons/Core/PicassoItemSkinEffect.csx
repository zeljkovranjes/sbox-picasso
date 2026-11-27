/// <summary>
/// An effect a shared skin carries along (<see cref="PicassoItemSkinShare.Effects"/>): its name as the skin's code
/// writes it (<c>Effects.Add( "name" );</c>) and its script, so whoever imports the skin gets the effect too. The same
/// shape as a published effect (<c>{"Name","Source"}</c>).
/// </summary>
public sealed class PicassoItemSkinEffect
{
	public string Name { get; set; } = "";
	public string Source { get; set; } = "";
}
