/// <summary>
/// Being hurt, as <c>OnHurt( Hurt h )</c> gets it: how much (<c>h.Amount</c>), the way the hit came from its source
/// (<c>h.Direction</c>, 1 long; zero when the source isn't known) and the body part hit (<c>h.Part</c>; "" when not
/// known). Made from the game's damage event, which every machine hears, so other players' effects get it too. One is
/// reused for every hurt.
/// </summary>
public sealed class PicassoFxHurt
{
	public float Amount { get; set; }
	public Vector3 Direction { get; set; }
	public string Part { get; set; } = "";
}
