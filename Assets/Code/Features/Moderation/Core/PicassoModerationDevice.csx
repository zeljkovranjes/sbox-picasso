/// <summary>A device key bound to a Steam id (its first 12 hex), "active" or "pending" approval. Plain data.</summary>
public sealed class PicassoModerationDevice
{
	public string Key { get; set; } = "";
	public string Status { get; set; } = "";
	/// <summary>When the server first saw it (ms since 1970).</summary>
	public long At { get; set; }
	/// <summary>Let in without a code (device linking off): it can't change content made before it until staff trust it.</summary>
	public bool Auto { get; set; }
}
