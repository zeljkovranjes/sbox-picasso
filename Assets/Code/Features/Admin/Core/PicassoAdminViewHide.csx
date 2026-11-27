/// <summary>One player whose effects or skins you hid on your own screen (see <see cref="PicassoAdminView"/>).</summary>
public sealed class PicassoAdminViewHide
{
	/// <summary>Their Steam id, as text.</summary>
	public string Player { get; set; } = "";

	public string PlayerName { get; set; } = "";

	/// <summary>Their effects (weapon effects included) are hidden for you.</summary>
	public bool Effects { get; set; }

	/// <summary>Their weapon skins, finishes and cosmetic colours are hidden for you.</summary>
	public bool Skins { get; set; }
}
