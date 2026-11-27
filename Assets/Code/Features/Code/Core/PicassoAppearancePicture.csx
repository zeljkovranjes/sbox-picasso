/// <summary>One painted layer in appearance code: the material it lies over (<see cref="PicassoPaintLayerSave.Key"/>) and its picture, a PNG as base64.</summary>
public sealed class PicassoAppearancePicture
{
	public string Key { get; set; } = "";
	public string Png { get; set; } = "";
}
