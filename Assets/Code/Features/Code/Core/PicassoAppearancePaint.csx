/// <summary>
/// The paint JSON an outfit carries (<see cref="PicassoPaintSave"/>'s shape) with each picture kept as its base64
/// text, so appearance code can carry it without decoding: the JSON is read into this and written back from it.
/// </summary>
public sealed class PicassoAppearancePaint
{
	public int Version { get; set; }
	public string Model { get; set; } = "";
	public List<PicassoAppearancePicture> Layers { get; set; } = new List<PicassoAppearancePicture>();

	/// <summary>Your layers, bottom first (null in paint made before layers).</summary>
	public List<PicassoPaintSheet> Sheets { get; set; }

	/// <summary>The layer you were painting on.</summary>
	public int ActiveSheet { get; set; }
}
