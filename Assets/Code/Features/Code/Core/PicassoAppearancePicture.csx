/// <summary>
/// One painted layer in appearance code (<see cref="PicassoPaintLayerSave"/>'s shape, each PNG kept as its base64
/// text): the material it lies over, its finished picture and surface, and, when its strokes are kept, its base paint,
/// the base's surface and the strokes (null when not kept: the picture is then all there is).
/// </summary>
public sealed class PicassoAppearancePicture
{
	public string Key { get; set; } = "";
	public string Png { get; set; } = "";
	public string Channels { get; set; }
	public string Base { get; set; }
	public string BaseChannels { get; set; }
	public List<PicassoItemPaintStroke> Strokes { get; set; }
}
