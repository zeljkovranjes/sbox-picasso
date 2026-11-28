/// <summary>
/// One step back (or forward again): what one target looked like before a stroke, fill, clear or stroke edit.
/// - The body: a layer's strokes (<see cref="Strokes"/>) and base paint (<see cref="Base"/>, <see cref="BaseChannels"/>).
/// - An item: the painted part's strokes (<see cref="Strokes"/>, in the weapon's skin <see cref="Skin"/> or on the
///   worn cosmetic <see cref="Target"/> names), or, for a step over the whole item (every part's paint cleared), the
///   whole skin's code or cosmetic's paint code (<see cref="Source"/>, not null then).
/// </summary>
public sealed class PicassoPaintUndo
{
	public PicassoPaintTarget Target { get; set; } = new PicassoPaintTarget();
	public string Layer { get; set; } = "";
	public int Skin { get; set; } = -1;
	public List<PicassoItemPaintStroke> Strokes { get; set; }
	public Color[] Base { get; set; }
	public Color[] BaseChannels { get; set; }
	public string Source { get; set; }
}
