/// <summary>
/// One step back (or forward again): what one target looked like before a stroke, fill, clear or stroke edit.
/// - The body: a layer's strokes (<see cref="Strokes"/>) and base paint (<see cref="Base"/>, <see cref="BaseChannels"/>);
///   a step over your paint layers (add, remove, move, merge…) also keeps the layers list (<see cref="Sheets"/>, with
///   the one painted on) and every canvas it changed (<see cref="Also"/>); its <see cref="Layer"/> is "" when it
///   changed no canvas of its own.
/// - An item: the painted part's strokes (<see cref="Strokes"/>, in the weapon's skin <see cref="Skin"/> or on the
///   worn cosmetic <see cref="Target"/> names), or, for a step over the whole item (every part's paint cleared), the
///   whole skin's code or cosmetic's paint code (<see cref="Source"/>, not null then).
/// <see cref="Label"/> is how the History list names it ("Brush on chest", "Add layer").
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
	public List<PicassoPaintSheet> Sheets { get; set; }
	public int ActiveSheet { get; set; }
	public List<PicassoPaintUndo> Also { get; set; }
	public string Label { get; set; } = "";
}
