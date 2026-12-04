/// <summary>
/// The Body section other players get: the model your body shows (<see cref="Choice"/>, whichever selector put it
/// there) and, while that isn't the default citizen, your citizen's own look and cosmetics sections
/// (<see cref="CitizenLook"/>, <see cref="CitizenCosmetics"/>, the same texts the Look and Cosmetics sections carry,
/// made for <see cref="Citizen"/>), so a player who can't show your model (a mount they don't have, a download that
/// failed) shows the citizen as you dressed it. Engine-free; the network checks <see cref="Fits"/> on the host and on
/// every receiver.
/// </summary>
public sealed class PicassoModelsBodySection
{
	/// <summary>The most characters the section may be (a model, plus the citizen's look and cosmetics at their own caps).</summary>
	public const int Cap = 106000;
	/// <summary>The citizen's look: as the network's look section (PicassoAppearanceSystem.LookCap), eye designs included.</summary>
	public const int MostLook = 48000;
	public const int MostCosmetics = 56000;

	public PicassoModelChoice Choice { get; set; } = PicassoModelChoice.Original();

	/// <summary>The citizen model the fallback sections are for ("" when <see cref="Choice"/> is the default).</summary>
	public string Citizen { get; set; } = "";

	/// <summary>The citizen's look section text ("" for none).</summary>
	public string CitizenLook { get; set; } = "";

	/// <summary>The citizen's cosmetics section text ("" for none).</summary>
	public string CitizenCosmetics { get; set; } = "";

	/// <summary>Whether <paramref name="section"/> may be taken: a valid choice, a citizen path when there are fallbacks, texts within their caps.</summary>
	public static bool Fits( PicassoModelsBodySection section )
	{
		if ( section is null || !PicassoModelChoice.Valid( section.Choice ) ) return false;
		var look = section.CitizenLook ?? "";
		var cosmetics = section.CitizenCosmetics ?? "";
		if ( look.Length > MostLook || cosmetics.Length > MostCosmetics ) return false;
		var citizen = section.Citizen ?? "";
		if ( citizen == "" ) return look == "" && cosmetics == "";
		return PicassoModelChoice.IsGamePath( citizen );
	}
}
