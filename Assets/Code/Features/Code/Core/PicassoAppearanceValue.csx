/// <summary>
/// One argument in appearance code, as <see cref="PicassoAppearanceReader"/> read it: a text (pieces joined with
/// <c>+</c>), a number, a finish (<c>Finish.Gold</c>), a colour (<c>"#e11103"</c> is a text;
/// <c>Color.Parse( "#e11103" )</c>, <c>new Color( r, g, b )</c> are colours), a list (<c>new[] { … }</c>), a brush
/// (<c>Brush.Spray</c>: its tool's name, lower case, in <see cref="Text"/>) or a flag (<c>true</c> / <c>false</c>: 1 or 0
/// in <see cref="Number"/>), with where it starts. A named argument (<c>layer: 2</c>) keeps its name in <see cref="Name"/>.
/// </summary>
public sealed class PicassoAppearanceValue
{
	public const int KindText = 0;
	public const int KindNumber = 1;
	public const int KindFinish = 2;
	public const int KindColour = 3;
	public const int KindList = 4;
	public const int KindBrush = 5;
	public const int KindFlag = 6;

	public int Kind { get; set; }
	public string Text { get; set; } = "";
	public double Number { get; set; }

	/// <summary>The argument's name when written <c>name: value</c>; "" for a plain one.</summary>
	public string Name { get; set; } = "";

	/// <summary>A colour's red, green and blue, 0 to 1.</summary>
	public double Red { get; set; }
	public double Green { get; set; }
	public double Blue { get; set; }

	public List<PicassoAppearanceValue> Items { get; set; } = new List<PicassoAppearanceValue>();

	public int Line { get; set; }
	public int Column { get; set; }
}
