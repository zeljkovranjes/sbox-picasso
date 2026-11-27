/// <summary>
/// A colour written in a script (found by <see cref="PicassoFxColourLiterals"/>): where it is, what colour it is, and how
/// it is written, so the editor can show a swatch beside it and write a picked colour back in the same form.
/// </summary>
public sealed class PicassoFxColourLiteral
{
	/// <summary>A hex text: <c>"#ffcc00"</c> (in <c>Color.Parse</c> or anywhere).</summary>
	public const int FormHex = 0;
	/// <summary>Numbers: <c>Color( 1, 0.5, 0 )</c> or <c>new Color( 1, 0.5, 0, 1 )</c>.</summary>
	public const int FormNumbers = 1;
	/// <summary>A name: <c>Color.Red</c>.</summary>
	public const int FormNamed = 2;
	/// <summary>A hue: <c>Color.FromHsv( 30, 1, 1 )</c>.</summary>
	public const int FormHsv = 3;

	/// <summary>What is replaced when a colour is picked: from Start, Length characters.</summary>
	public int Start { get; set; }
	public int Length { get; set; }
	public int Form { get; set; }
	public double R { get; set; }
	public double G { get; set; }
	public double B { get; set; }
	public double A { get; set; } = 1;
	/// <summary>How the literal began (<c>new Color</c> or <c>Color</c>), kept when numbers are written back.</summary>
	public string Prefix { get; set; } = "";
	/// <summary>Whether its alpha was written (a fourth number, or eight hex digits).</summary>
	public bool HasAlpha { get; set; }
}
