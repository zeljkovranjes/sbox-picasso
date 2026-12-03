/// <summary>Another member's cursor as it last arrived: who, their colour, where it meets the character, the part under it.</summary>
public sealed class PicassoCoEditPeer
{
	public string Steam { get; set; } = "";
	public string Name { get; set; } = "";
	public Color Colour { get; set; } = Color.White;
	public Vector3 At { get; set; }
	public string Part { get; set; } = "";
	public float HeardAt { get; set; }
}
