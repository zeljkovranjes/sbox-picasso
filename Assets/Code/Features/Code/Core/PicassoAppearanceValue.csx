/// <summary>
/// One argument in appearance code, as <see cref="PicassoAppearanceReader"/> read it: a text (pieces joined with
/// <c>+</c>), a number, a finish (<c>Finish.Gold</c>), a colour (<c>"#e11103"</c> is a text;
/// <c>Color.Parse( "#e11103" )</c>, <c>new Color( r, g, b )</c> are colours), a list (<c>new[] { … }</c>) or a brush
/// (<c>Brush.Spray</c>: its tool's name, lower case, in <see cref="Text"/>), with where it starts.
/// </summary>
public sealed class PicassoAppearanceValue
{
	public const int KindText = 0;
	public const int KindNumber = 1;
	public const int KindFinish = 2;
	public const int KindColour = 3;
	public const int KindList = 4;
	public const int KindBrush = 5;

	public int Kind { get; set; }
	public string Text { get; set; } = "";
	public double Number { get; set; }

	/// <summary>A colour's red, green and blue, 0 to 1.</summary>
	public double Red { get; set; }
	public double Green { get; set; }
	public double Blue { get; set; }

	public List<PicassoAppearanceValue> Items { get; set; } = new List<PicassoAppearanceValue>();

	public int Line { get; set; }
	public int Column { get; set; }
}
