/// <summary>
/// One printed layer of a sticker: a shape in one colour, over the layers before it. <see cref="Foil"/> prints it in the
/// sticker's material (the holo, glitter, foil or gold shows through it; a sticker with no such layer shows its material
/// through its light ink), <see cref="Back"/> puts it on a lenticular sticker's second image.
/// </summary>
public sealed class PicassoStickerLayer
{
	public PicassoShape Shape { get; set; } = new PicassoShape();
	/// <summary>Its colour as <c>#rrggbb</c>.</summary>
	public string Colour { get; set; } = "#ffffff";
	/// <summary>0 to 1.</summary>
	public float Opacity { get; set; } = 1f;
	public bool Foil { get; set; }
	public bool Back { get; set; }

	public PicassoStickerLayer Copy()
	{
		var layer = new PicassoStickerLayer();
		layer.Shape = Shape.Copy();
		layer.Colour = Colour;
		layer.Opacity = Opacity;
		layer.Foil = Foil;
		layer.Back = Back;
		return layer;
	}
}
