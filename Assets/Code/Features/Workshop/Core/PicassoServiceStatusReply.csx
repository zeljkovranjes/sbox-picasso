/// <summary>
/// The cloud workshop's <c>status</c> answer, as its JSON reads: <c>{"Ok":true,"Services":[…]}</c>, or
/// <c>{"Error":"…"}</c>. Plain data.
/// </summary>
public sealed class PicassoServiceStatusReply
{
	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	public List<PicassoServiceState> Services { get; set; } = new List<PicassoServiceState>();
}
