/// <summary>
/// A landing, as <c>OnLand( Land l )</c> gets it: how hard (<c>l.Force</c>, the fall speed in inches a second), what it
/// landed on (<c>l.Surface</c>, "" when not known), where (<c>l.Place</c>, under the body) and whether in water
/// (<c>l.InWater</c>). One is reused for every landing.
/// </summary>
public sealed class PicassoFxLand
{
	public float Force { get; set; }
	public string Surface { get; set; } = "";
	public Vector3 Place { get; set; }
	public bool InWater { get; set; }
}
