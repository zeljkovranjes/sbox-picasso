/// <summary>
/// One request on its way to a cloud workshop (see <see cref="PicassoCloudLink"/>): the op and its query, the key that
/// signs it when it starts (null for none), what to do with the answer, the texture the engine is downloading, and,
/// while its answer is read over frames, the picture's pixels, the bytes copied from them and the text decoded so far.
/// A probe (<see cref="Probe"/>) is the one kind of request that still goes out while the link is offline.
/// </summary>
public sealed class PicassoCloudRequest
{
	public string Op { get; set; } = "";
	public string Query { get; set; } = "";
	public byte[] Key { get; set; }
	public System.Action<string> Done { get; set; }
	public bool Probe { get; set; }
	public Texture Texture { get; set; }
	public double Started { get; set; }
	public Color32[] Pixels { get; set; }
	public byte[] Data { get; set; }
	public int Copied { get; set; }
	public int Decoded { get; set; }
	public System.Text.StringBuilder Text { get; set; }
}
