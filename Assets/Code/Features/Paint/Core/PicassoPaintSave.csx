/// <summary>
/// Your paint on one body model, saved as JSON: each painted layer (one per skin material the body paints on, e.g.
/// the citizen's body skin and each head's) as a PNG picture over that material's texture layout. The PNG's bytes go
/// into the JSON as base64.
/// </summary>
public sealed class PicassoPaintSave
{
	/// <summary>The body model's path, to tell which model the layers belong to.</summary>
	public string Model { get; set; } = "";

	public List<PicassoPaintLayerSave> Layers { get; set; } = new List<PicassoPaintLayerSave>();
}

/// <summary>One painted layer: the material it lies over (its file name, lower case), and the picture.</summary>
public sealed class PicassoPaintLayerSave
{
	public string Key { get; set; } = "";
	public byte[] Png { get; set; }
}
