/// <summary>
/// One shape layer drawn on an eye (<see cref="PicassoEyeLook.Layers"/>), in iris radii (the iris edge is 1): a shape
/// repeated <see cref="Count"/> times round the centre at <see cref="Radius"/>, each copy turned by <see cref="Turn"/>,
/// filled or (with a <see cref="Thickness"/>) outlined, in its colour; it may spin, pulse, cycle its colour and morph
/// into another shape. Plain data saved with the look; the getters keep anyone's values within limits. Engine-free.
/// </summary>
public sealed class PicassoEyeLayer
{
	public const int MostCount = 12;
	public const float MostRadius = 1f;
	public const float LeastSize = 0.02f;
	public const float MostSize = 1f;
	public const float MostThickness = 0.5f;
	public const float MostAngle = 36000f;
	public const float MostSpin = 720f;
	public const float MostPulseRate = 8f;
	public const float MostHue = 2f;

	/// <summary>The shape's name (see <see cref="PicassoEyeShapes"/>: circle, dot, ring, arc, petal, blade, triangle, star, tomoe … dotring).</summary>
	public string Shape { get; set; } = "circle";

	/// <summary>How many copies, evenly round the centre (3 tomoe: one tomoe, 3 copies), 1 to 12.</summary>
	public int Count { get; set; } = 1;

	/// <summary>How far each copy's middle is from the eye's centre, 0 to 1 (the iris's edge; nothing draws past it).</summary>
	public float Radius { get; set; }

	/// <summary>Where the first copy sits round the centre, degrees (counter-clockwise from the eye's right).</summary>
	public float Angle { get; set; }

	/// <summary>Each copy's size (a circle's radius, other shapes' length), 0.02 to 1, at most 1 - <see cref="Radius"/>.</summary>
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

	/// <summary>
	/// A gradient fill: <see cref="Colour"/> into a second colour and on into a third ("" none), smoothly, along
	/// <see cref="Along"/>: "along" each copy from its back to its tip, "out" from the eye's centre outward over the
	/// layer's reach, "round" once round the eye from the first copy (turning with the layer). The opacity is the
	/// first colour's.
	/// </summary>
	public string Colour2 { get; set; } = "";
	public string Colour3 { get; set; } = "";
	public string Along { get; set; } = "along";

	/// <summary>Turning speed of the whole layer, degrees a second (-720 to 720).</summary>
	public float Spin { get; set; }

	/// <summary>How much its size pulses, 0 to 1, and how fast (Hz, 0 to 8).</summary>
	public float Pulse { get; set; }
	public float PulseRate { get; set; } = 1f;

	/// <summary>Colour cycle speed: turns round the colour wheel a second, 0 to 2.</summary>
	public float Hue { get; set; }

	/// <summary>Whether each copy is mirrored (a tomoe's tail or a blade's bite curling the other way).</summary>
	public bool Mirror { get; set; }

	/// <summary>
	/// With a <see cref="Thickness"/>: whether each copy is outlined on its own (crossing copies show every edge) rather
	/// than their outline together.
	/// </summary>
	public bool OutlineEach { get; set; }

	/// <summary>A traced path's contours (shape "path", <c>Look.EyePath</c>): see <see cref="PicassoEyePath"/>; "" otherwise.</summary>
	public string Points { get; set; } = "";

	/// <summary>Whether it is a traced path with points that read.</summary>
	public bool IsPath() => ShapeIndex() == PathShape && PicassoEyePath.Mistake( Points ) == "";

	public const int PathShape = 38;

	/// <summary>The shape it turns into ("" none) and how far, 0 to 1.</summary>
	public string MorphShape { get; set; } = "";
	public float Morph { get; set; }

	public int ShapeIndex() => Math.Max( PicassoEyeShapes.IndexOf( Shape ), 0 );

	/// <summary>The gradient's direction as a number: 0 along, 1 out, 2 round.</summary>
	public int AlongIndex() => AlongIndexOf( Along );

	public static int AlongIndexOf( string along )
	{
		switch ( (along ?? "").Trim().ToLowerInvariant() )
		{
			case "out": return 1;
			case "round": return 2;
		}
		return 0;
	}

	public static string AlongNameOf( int index ) => index == 1 ? "out" : index == 2 ? "round" : "along";

	/// <summary>Whether it fades between colours (a second colour is set).</summary>
	public bool HasGradient() => PicassoEyes.Rgb( Colour2 ) is not null;

	/// <summary>The shape it morphs into, or its own when none.</summary>
	public int MorphIndex()
	{
		var index = PicassoEyeShapes.IndexOf( MorphShape );
		return index < 0 ? ShapeIndex() : index;
	}

	public int Copies() => Math.Clamp( Count, 1, MostCount );
	public float RadiusNow() => Within( Radius, 0f, MostRadius, 0f );
	public float AngleNow() => Within( Angle, -MostAngle, MostAngle, 0f );
	// A copy's size reaches at most the iris's edge from where it sits (the shader cuts the rest anyway)
	public float SizeNow() => Math.Min( Within( Size, LeastSize, MostSize, 0.2f ), Math.Max( LeastSize, MostRadius - RadiusNow() ) );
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
		Colour2 = other.Colour2 ?? "";
		Colour3 = other.Colour3 ?? "";
		Along = other.Along ?? "along";
		Spin = other.Spin;
		Pulse = other.Pulse;
		PulseRate = other.PulseRate;
		Hue = other.Hue;
		MorphShape = other.MorphShape ?? "";
		Morph = other.Morph;
		Mirror = other.Mirror;
		OutlineEach = other.OutlineEach;
		Points = other.Points ?? "";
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
		// A third colour only after a second
		clean.Colour2 = Hex( Colour2 );
		clean.Colour3 = clean.Colour2 == "" ? "" : Hex( Colour3 );
		clean.Along = AlongNameOf( AlongIndex() );
		clean.Spin = SpinNow();
		clean.Pulse = PulseNow();
		clean.PulseRate = PulseRateNow();
		clean.Hue = HueNow();
		clean.MorphShape = PicassoEyeShapes.IndexOf( MorphShape ) < 0 ? "" : PicassoEyeShapes.NameOf( MorphIndex() );
		clean.Morph = MorphNow();
		clean.Mirror = Mirror;
		clean.OutlineEach = OutlineEach;
		// A path keeps its points written plainly; without points that read it is a circle
		clean.Points = ShapeIndex() == PathShape ? PicassoEyePath.Clean( Points ) : "";
		if ( ShapeIndex() == PathShape && clean.Points == "" ) clean.Shape = "circle";
		if ( clean.Points != "" ) clean.Thickness = Math.Min( clean.Thickness, PicassoEyePath.MostThickness );
		return clean;
	}

	// "#rrggbb" lower case, "" for anything else
	static string Hex( string text ) => PicassoEyes.Rgb( text ) is null ? "" : "#" + text.TrimStart( '#' ).ToLowerInvariant();

	static float Within( float value, float least, float most, float otherwise )
	{
		if ( value != value ) return otherwise;
		return Math.Clamp( value, least, most );
	}
}
