/// <summary>
/// One shape layer drawn on an eye (<see cref="PicassoEyeLook.Layers"/>), in iris radii (the iris edge is 1): a shape
/// repeated <see cref="Count"/> times round the centre at <see cref="Radius"/>, each copy turned by <see cref="Turn"/>,
/// filled or (with a <see cref="Thickness"/>) outlined, in its colour; it may spin, pulse, cycle its colour and morph
/// into another shape. Plain data saved with the look; the getters keep anyone's values within limits. Engine-free.
/// </summary>
public sealed class PicassoEyeLayer
{
	public const int MostCount = 12;
	public const float MostRadius = 1.6f;
	public const float LeastSize = 0.02f;
	public const float MostSize = 1.6f;
	public const float MostThickness = 0.5f;
	public const float MostAngle = 36000f;
	public const float MostSpin = 720f;
	public const float MostPulseRate = 8f;
	public const float MostHue = 2f;

	/// <summary>The shape's name (see <see cref="PicassoEyeShapes"/>: circle, dot, ring, arc, petal, blade, triangle, star, tomoe … dotring).</summary>
	public string Shape { get; set; } = "circle";

	/// <summary>How many copies, evenly round the centre (3 tomoe: one tomoe, 3 copies), 1 to 12.</summary>
	public int Count { get; set; } = 1;

	/// <summary>How far each copy's middle is from the eye's centre, 0 to 1.6 (past 1 is on the white).</summary>
	public float Radius { get; set; }

	/// <summary>Where the first copy sits round the centre, degrees (counter-clockwise from the eye's right).</summary>
	public float Angle { get; set; }

	/// <summary>Each copy's size (a circle's radius, other shapes' length), 0.02 to 1.6.</summary>
	public float Size { get; set; } = 0.2f;

	/// <summary>0 filled; more, an outline that wide (a ring's, arc's or spiral's line width; 0 there is 0.04), to 0.5.</summary>
	public float Thickness { get; set; }

	/// <summary>Each copy's own turn, degrees (0 points outward from the centre).</summary>
	public float Turn { get; set; }

	/// <summary>Curvature, -1 to 1: a blade's or tomoe tail's curl, a petal's fullness, a bar's or triangle's bulge.</summary>
	public float Bend { get; set; }

	/// <summary>
	/// Per shape: an arc's span (10 to 360 degrees), a star's or rounded star's points (3 to 12), a spiral's turns (0.5
	/// to 6), a petal's or almond's width (0.1 to 1), a tomoe's tail (0 to 1), a hook's length, a polygon's sides, a
	/// flower's petals, a gear's teeth, how many rings in a ring or ripple, rays, zigzag waves or dots in a dot ring;
	/// unused by the rest. 0 takes the shape's own default.
	/// </summary>
	public float Detail { get; set; }

	/// <summary>"#rrggbb", or "#rrggbbaa" with an opacity.</summary>
	public string Colour { get; set; } = "#000000";

	/// <summary>Turning speed of the whole layer, degrees a second (-720 to 720).</summary>
	public float Spin { get; set; }

	/// <summary>How much its size pulses, 0 to 1, and how fast (Hz, 0 to 8).</summary>
	public float Pulse { get; set; }
	public float PulseRate { get; set; } = 1f;

	/// <summary>Colour cycle speed: turns round the colour wheel a second, 0 to 2.</summary>
	public float Hue { get; set; }

	/// <summary>Whether each copy is mirrored (a tomoe's tail or a blade's bite curling the other way).</summary>
	public bool Mirror { get; set; }

	/// <summary>The shape it turns into ("" none) and how far, 0 to 1.</summary>
	public string MorphShape { get; set; } = "";
	public float Morph { get; set; }

	public int ShapeIndex() => Math.Max( PicassoEyeShapes.IndexOf( Shape ), 0 );

	/// <summary>The shape it morphs into, or its own when none.</summary>
	public int MorphIndex()
	{
		var index = PicassoEyeShapes.IndexOf( MorphShape );
		return index < 0 ? ShapeIndex() : index;
	}

	public int Copies() => Math.Clamp( Count, 1, MostCount );
	public float RadiusNow() => Within( Radius, 0f, MostRadius, 0f );
	public float AngleNow() => Within( Angle, -MostAngle, MostAngle, 0f );
	public float SizeNow() => Within( Size, LeastSize, MostSize, 0.2f );
	public float ThicknessNow() => Within( Thickness, 0f, MostThickness, 0f );
	public float TurnNow() => Within( Turn, -MostAngle, MostAngle, 0f );
	public float BendNow() => Within( Bend, -1f, 1f, 0f );
	public float DetailNow() => Within( Detail, 0f, 360f, 0f );
	public float SpinNow() => Within( Spin, -MostSpin, MostSpin, 0f );
	public float PulseNow() => Within( Pulse, 0f, 1f, 0f );
	public float PulseRateNow() => Within( PulseRate, 0f, MostPulseRate, 1f );
	public float HueNow() => Within( Hue, 0f, MostHue, 0f );
	public float MorphNow() => PicassoEyeShapes.IndexOf( MorphShape ) < 0 ? 0f : Within( Morph, 0f, 1f, 0f );

	/// <summary>Its colour as red, green, blue, opacity (0 to 1); black when unreadable.</summary>
	public float[] Rgba()
	{
		var rgba = PicassoEyes.Rgba( Colour );
		return rgba ?? new float[] { 0f, 0f, 0f, 1f };
	}

	/// <summary>Takes another's settings.</summary>
	public void CopyFrom( PicassoEyeLayer other )
	{
		Shape = other.Shape ?? "circle";
		Count = other.Count;
		Radius = other.Radius;
		Angle = other.Angle;
		Size = other.Size;
		Thickness = other.Thickness;
		Turn = other.Turn;
		Bend = other.Bend;
		Detail = other.Detail;
		Colour = other.Colour ?? "#000000";
		Spin = other.Spin;
		Pulse = other.Pulse;
		PulseRate = other.PulseRate;
		Hue = other.Hue;
		MorphShape = other.MorphShape ?? "";
		Morph = other.Morph;
		Mirror = other.Mirror;
	}

	/// <summary>A copy kept within limits: unknown shapes become circles, colours black, numbers clamped.</summary>
	public PicassoEyeLayer Clean()
	{
		var clean = new PicassoEyeLayer();
		clean.Shape = PicassoEyeShapes.NameOf( ShapeIndex() );
		clean.Count = Copies();
		clean.Radius = RadiusNow();
		clean.Angle = AngleNow();
		clean.Size = SizeNow();
		clean.Thickness = ThicknessNow();
		clean.Turn = TurnNow();
		clean.Bend = BendNow();
		clean.Detail = DetailNow();
		clean.Colour = PicassoEyes.Rgba( Colour ) is null ? "#000000" : Colour.ToLowerInvariant();
		clean.Spin = SpinNow();
		clean.Pulse = PulseNow();
		clean.PulseRate = PulseRateNow();
		clean.Hue = HueNow();
		clean.MorphShape = PicassoEyeShapes.IndexOf( MorphShape ) < 0 ? "" : PicassoEyeShapes.NameOf( MorphIndex() );
		clean.Morph = MorphNow();
		clean.Mirror = Mirror;
		return clean;
	}

	static float Within( float value, float least, float most, float otherwise )
	{
		if ( value != value ) return otherwise;
		return Math.Clamp( value, least, most );
	}
}
