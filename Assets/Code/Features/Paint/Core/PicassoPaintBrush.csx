/// <summary>
/// What you paint with: the tool, the colour (any colour: red, green and blue, 0 to 1, as picked in the colour picker),
/// the size (a dab's radius on the body, in inches) and the softness of its edge (0 hard, 1 soft all the way in).
/// Also the shape of one dab: its hard core, eased out to the rim.
/// </summary>
public sealed class PicassoPaintBrush
{
	public const float MinSize = 0.15f;
	public const float MaxSize = 4f;

	public PicassoPaintTool Tool { get; set; }
	public float Red { get; set; } = 0.98f;
	public float Green { get; set; } = 0.69f;
	public float Blue { get; set; } = 0.01f;
	public float Size { get; set; } = 0.8f;
	public float Softness { get; set; } = 0.5f;

	/// <summary>The colour laid.</summary>
	public Color Colour() => new Color( Red, Green, Blue );

	/// <summary>Paints with <paramref name="colour"/> from now on.</summary>
	public void SetColour( Color colour )
	{
		Red = colour.r.Clamp( 0f, 1f );
		Green = colour.g.Clamp( 0f, 1f );
		Blue = colour.b.Clamp( 0f, 1f );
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
