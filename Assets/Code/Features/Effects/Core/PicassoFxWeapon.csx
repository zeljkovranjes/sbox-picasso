/// <summary>
/// The weapon a player holds, as scripts read it (<c>Weapon</c>): its name ("" for none), where its muzzle is and the
/// way it aims (world), its clip (-1 when it has none) and whether it reloads. Kept up each frame by whoever watches
/// the player. <see cref="Matches"/> is <c>Weapon.Is( "physgun" )</c>.
/// </summary>
public sealed class PicassoFxWeapon
{
	public string Name { get; set; } = "";
	public Vector3 Muzzle { get; set; }
	public Vector3 Aim { get; set; }
	public int Ammo { get; set; } = -1;
	public bool Reloading { get; set; }

	/// <summary>Whether weapon <paramref name="name"/> is <paramref name="asked"/>: any case, a part of the name will do ("m4" is "m4a1"); nothing is never.</summary>
	public static bool Matches( string name, string asked )
	{
		if ( string.IsNullOrEmpty( name ) || string.IsNullOrEmpty( asked ) ) return false;
		return name.ToLowerInvariant().Contains( asked.Trim().ToLowerInvariant() );
	}
}
