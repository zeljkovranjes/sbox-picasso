/// <summary>
/// What you paint with: the tool, the colour (any colour: red, green and blue, 0 to 1, as picked in the colour picker)
/// and the second colour (swapped with X; a shape's fill when it is drawn with both), the size (a dab's radius on the
/// body, in inches), the softness of its edge (0 hard, 1 soft all the way in), how opaque each stroke is, and the finish
/// it lays (<see cref="PicassoPaintFinishes"/>, "" for plain paint). While a shape is picked (<see cref="ShapeKind"/>,
/// see <see cref="PicassoPaintShapes"/>) also how it is drawn (outline, filled, or both) and its corners (a polygon's
/// sides, a star's points). Also the shape of one dab: its hard core, eased out to the rim.
/// </summary>
public sealed class PicassoPaintBrush
{
	public const float MinSize = 0.15f;
	public const float MaxSize = 4f;
	public const float MinOpacity = 0.05f;
	/// <summary>How a shape is drawn: its outline, filled, or filled in the second colour and outlined in the first.</summary>
	public const string OutlineMode = "outline";
	public const string FillMode = "fill";
	public const string BothMode = "both";

	public PicassoPaintTool Tool { get; set; }
	public float Red { get; set; } = 1f;
	public float Green { get; set; } = 1f;
	public float Blue { get; set; } = 1f;
	public float SecondRed { get; set; }
	public float SecondGreen { get; set; }
	public float SecondBlue { get; set; }
	public float Size { get; set; } = 0.8f;
	public float Softness { get; set; } = 0.5f;
	public float Opacity { get; set; } = 1f;
	public string Finish { get; set; } = "";

	/// <summary>The shape picked ("" for none: the tool paints freehand).</summary>
	public string ShapeKind { get; set; } = "";
	public string ShapeMode { get; set; } = OutlineMode;
	public int Sides { get; set; } = 5;

	/// <summary>The colour laid.</summary>
	public Color Colour() => new Color( Red, Green, Blue );

	/// <summary>The second colour.</summary>
	public Color Second() => new Color( SecondRed, SecondGreen, SecondBlue );

	/// <summary>Paints with <paramref name="colour"/> from now on.</summary>
	public void SetColour( Color colour )
	{
		Red = colour.r.Clamp( 0f, 1f );
		Green = colour.g.Clamp( 0f, 1f );
		Blue = colour.b.Clamp( 0f, 1f );
	}

	/// <summary>Sets the second colour.</summary>
	public void SetSecond( Color colour )
	{
		SecondRed = colour.r.Clamp( 0f, 1f );
		SecondGreen = colour.g.Clamp( 0f, 1f );
		SecondBlue = colour.b.Clamp( 0f, 1f );
	}

	/// <summary>The colour and the second colour change places.</summary>
	public void Swap()
	{
		var first = Colour();
		SetColour( Second() );
		SetSecond( first );
	}

	/// <summary>The glow's bright core: the colour most of the way to white.</summary>
	public Color GlowCore() => new Color( Red + (1f - Red) * 0.7f, Green + (1f - Green) * 0.7f, Blue + (1f - Blue) * 0.7f );

	/// <summary>A dab's radius on the body, in inches, for the tool picked.</summary>
	public float Radius() => Size * (Tool is null ? 1f : Tool.SizeScale);

	/// <summary>
	/// The hard core of a dab of <paramref name="radius"/>: fully covered inside it, easing out (smoothstep) to nothing
	/// at the rim. A hard tool's core is nearly the whole dab (a thin eased rim keeps its edge from looking jagged).
	/// </summary>
	public float Core( float radius )
	{
		var softness = Tool is null ? 0.08f : Tool.Soft ? Softness : MathF.Max( 0.08f, Tool.Feather );
		return radius * (1f - softness);
	}
}
