/// <summary>
/// One body model as <see cref="PicassoBodyShape"/> measured it: its parts' volumes, its joints' skins by body groups
/// shown (null where it has no measured part), those still being built, and when a rack last used it (the shape lets
/// go of bodies no one wears any more).
/// </summary>
public sealed class PicassoBodyMeasure
{
	public string Path { get; set; } = "";
	public List<PicassoBodyVolume> Volumes { get; set; } = new List<PicassoBodyVolume>();
	public Dictionary<string, PicassoBodySurface> Surfaces { get; set; } = new Dictionary<string, PicassoBodySurface>();
	public Dictionary<string, PicassoBodySurface> Building { get; set; } = new Dictionary<string, PicassoBodySurface>();
	public float Used { get; set; }
}
