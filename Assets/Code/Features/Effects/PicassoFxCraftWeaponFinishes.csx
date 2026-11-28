/// <summary>
/// Finds a finish's tint for the weapon skin palette as the weapon's owner's items resolve it here: yours from your
/// catalog (stock, preset, your own, a try-on), another player's from what they sent
/// (<see cref="PicassoWeaponSystem.RemoteFinish"/>, their own only while the server shows them). Set by
/// <see cref="PicassoFxWorldSystem"/> before each gather.
/// </summary>
public sealed class PicassoFxCraftWeaponFinishes : PicassoFxCraftFinishes
{
	public PicassoWeaponSystem Weapons { get; set; }

	/// <summary>The other player whose finishes these are; null for yours.</summary>
	public GameObject Player { get; set; }

	public override string ColourOf( string name )
	{
		if ( Weapons is null || string.IsNullOrEmpty( name ) ) return "";
		var finish = Player is null ? Weapons.FindFinish( name ) : Weapons.RemoteFinish( Player, name );
		return finish is null ? "" : finish.Colour ?? "";
	}
}
