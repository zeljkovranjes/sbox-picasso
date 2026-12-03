/// <summary>Another player in the editor, as their cursor last arrived: who, their colour, where their mouse meets the world, what they have picked.</summary>
public sealed class PicassoScenesPeer
{
	public string Steam { get; set; } = "";
	public string Name { get; set; } = "";
	public Color Colour { get; set; } = Color.White;
	public Vector3 At { get; set; }
	public bool Hit { get; set; }
	public string Picked { get; set; } = "";
	public float HeardAt { get; set; }
	public string Outlined { get; set; } = "";
	public List<HighlightOutline> Outlines { get; set; } = new List<HighlightOutline>();
}
