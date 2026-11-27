/// <summary>
/// A shot as <c>OnShoot( Shot shot )</c> gets it: the weapon's name (<c>shot.Weapon</c>, also <c>shot.Name</c>), its
/// muzzle (<c>From</c>), where it ended (<c>To</c>: what it hit, or as far as it went), its <c>Direction</c>, whether it
/// <c>Hit</c> something and which body <c>Part</c> ("" for anything else). One is reused for every shot of a run.
/// </summary>
public sealed class PicassoFxShot
{
	public string Weapon { get; set; } = "";
	public Vector3 From { get; set; }
	public Vector3 To { get; set; }
	public bool Hit { get; set; }
	public string Part { get; set; } = "";

	/// <summary>Takes the shot from <paramref name="e"/>.</summary>
	public void Take( PicassoFxEvent e )
	{
		Weapon = e.Text ?? "";
		From = e.From;
		To = e.To;
		Hit = e.Struck;
		Part = e.Part ?? "";
	}
}
