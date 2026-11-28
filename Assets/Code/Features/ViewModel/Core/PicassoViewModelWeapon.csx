/// <summary>One weapon's own view model settings ("Only for this weapon"), in place of the look's.</summary>
public sealed class PicassoViewModelWeapon
{
	/// <summary>The weapon, as the Weapons page keys it (its world model's path).</summary>
	public string Key { get; set; } = "";
	public PicassoViewModelSettings Settings { get; set; } = new PicassoViewModelSettings();
}
