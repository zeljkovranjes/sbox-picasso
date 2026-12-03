/// <summary>
/// Your paint on one body model, saved as JSON: each painted layer (one per skin material the body paints on, e.g.
/// the citizen's body skin and each head's). The PNGs' bytes go into the JSON as base64.
/// - <see cref="Version"/> 0 or 1 (saved before strokes were kept): each layer is only its picture
///   (<see cref="PicassoPaintLayerSave.Png"/>), which becomes the layer's base paint when loaded, nothing lost.
/// - <see cref="Version"/> 2: each layer's base paint (<see cref="PicassoPaintLayerSave.Base"/>, may be none), its
///   strokes, and, for whoever only shows it (other players), the finished picture and surface.
/// </summary>
public sealed class PicassoPaintSave
{
	/// <summary>The format: 2 keeps strokes.</summary>
	public const int StrokesVersion = 2;

	public int Version { get; set; }

	/// <summary>The body model's path, to tell which model the layers belong to.</summary>
	public string Model { get; set; } = "";

	public List<PicassoPaintLayerSave> Layers { get; set; } = new List<PicassoPaintLayerSave>();

	/// <summary>Your layers as the Layers list shows them, bottom first (null in saves made before layers: one layer).</summary>
	public List<PicassoPaintSheet> Sheets { get; set; }

	/// <summary>The layer you were painting on.</summary>
	public int ActiveSheet { get; set; }
}

/// <summary>
/// One painted layer: the material it lies over (its file name, lower case); the finished picture (base and strokes
/// together) and its surface (red roughness, green metalness, blue glow; null when all matte); then what it is made
/// of: the base paint and its surface (null for none) and the strokes over them.
/// </summary>
public sealed class PicassoPaintLayerSave
{
	public string Key { get; set; } = "";
	public byte[] Png { get; set; }
	public byte[] Channels { get; set; }
	public byte[] Base { get; set; }
	public byte[] BaseChannels { get; set; }
	public List<PicassoItemPaintStroke> Strokes { get; set; }

	/// <summary>Whether it was saved with its strokes (<paramref name="version"/> is its record's).</summary>
	public bool KeepsStrokes( int version ) => version >= PicassoPaintSave.StrokesVersion && Strokes is not null;
}
