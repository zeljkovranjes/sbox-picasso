/// <summary>
/// A shot as <c>OnShoot( Shot shot )</c> gets it: the weapon's name (<c>shot.Weapon</c>, also <c>shot.Name</c>), its
/// muzzle (<c>From</c>), where it ended (<c>To</c>: what it hit, or as far as it went), its <c>Direction</c>, whether it
/// <c>Hit</c> something and which body <c>Part</c> ("" for anything else); what it hit (<see cref="HitKind"/>) and the
/// surface's way out there (<see cref="Normal"/>) when it was traced here. One is reused for every shot of a run.
/// </summary>
public sealed class PicassoFxShot
{
	/// <summary>What a shot hit (<c>HitKind.*</c>): nothing (or not known), the world, a prop, a player.</summary>
	public const int HitNone = 0;
	public const int HitWorld = 1;
	public const int HitProp = 2;
	public const int HitPlayer = 3;

	public string Weapon { get; set; } = "";
	public Vector3 From { get; set; }
	public Vector3 To { get; set; }
	public bool Hit { get; set; }
	public string Part { get; set; } = "";
	public Vector3 Normal { get; set; }
	public int HitKind { get; set; }

	/// <summary>Takes the shot from <paramref name="e"/>.</summary>
	public void Take( PicassoFxEvent e )
	{
		Weapon = e.Text ?? "";
		From = e.From;
		To = e.To;
		Hit = e.Struck;
		Part = e.Part ?? "";
		Normal = e.Normal;
		HitKind = e.HitKind;
	}
}
