/// <summary>
/// One device linked to your cloud workshop account, as the server lists it (`devices do=list`): the start of its key
/// (what you read and type), whether it is linked ("active") or waits for approval ("pending"), whether it carries your
/// staff role, when it was added (.NET ticks), and whether it is the one you are using. Plain data.
/// </summary>
public sealed class PicassoCloudDevice
{
	public string Key { get; set; } = "";
	public string Status { get; set; } = "";
	public bool Enrolled { get; set; }
	public long At { get; set; }
	public bool This { get; set; }
}
