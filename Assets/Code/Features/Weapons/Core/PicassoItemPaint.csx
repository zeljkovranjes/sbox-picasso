/// <summary>
/// How a whole item, or one of its parts, is painted in a skin. Text fields are "" and numbers 0 when not set (the
/// finish's values -1): a part then follows the whole item, and the whole item shows as made.
/// - Colour, finish (with its metalness, roughness and glow overridden when set) and pattern (with its second colour,
///   its tiles' scale and how fast it scrolls);
/// - a motion moving its colour over time (see <see cref="PicassoSkinAnimator"/>): its speed, how many bands it runs
///   in along the item, and the colours it goes through;
/// - for a part, whether it is hidden (<see cref="Hidden"/>: never taken from the whole item), and the prop drawn in
///   its place (<see cref="Prop"/>, a name from <see cref="PicassoItemProps"/>: the part hides, the prop follows the
///   part's bone, placed by <see cref="PropX"/>… from the part's middle and fitted to its size, and wears this paint);
/// - a part's brush strokes (<see cref="Strokes"/>, painted in the Paint section), laid over all of that on the
///   part's own canvas. They aren't a look: <see cref="Merge"/>, <see cref="Key"/> and <see cref="CopyLook"/> leave
///   them out.
/// </summary>
public sealed class PicassoItemPaint
{
	/// <summary>The part's name ("" for the whole item).</summary>
	public string Name { get; set; } = "";

	/// <summary>Its colour, "#rrggbb".</summary>
	public string Colour { get; set; } = "";

	/// <summary>Its finish's name: a stock one ("Gold") or one of your own.</summary>
	public string Finish { get; set; } = "";

	/// <summary>How metallic it is, 0 to 1, over its finish's own; -1 not set (the finish's own).</summary>
	public float Metalness { get; set; } = -1f;

	/// <summary>How rough it is, 0 (mirror) to 1, over its finish's own; -1 not set (the finish's own).</summary>
	public float Roughness { get; set; } = -1f;

	/// <summary>How much it is lit from within, 0 to 1, over its finish's own; -1 not set (the finish's own).</summary>
	public float Glow { get; set; } = -1f;

	/// <summary>Its pattern's name (see <see cref="PicassoItemPatterns"/>).</summary>
	public string Pattern { get; set; } = "";

	/// <summary>The pattern's second colour, "#rrggbb".</summary>
	public string PatternColour { get; set; } = "";

	/// <summary>How many times bigger the pattern's tiles are drawn, 0.25 to 8; 0 not set (1).</summary>
	public float PatternScale { get; set; }

	/// <summary>How fast the pattern scrolls across it, tiles a second (either way); 0 still.</summary>
	public float PatternScroll { get; set; }

	/// <summary>Its motion's name (see <see cref="PicassoSkinAnimator.Motions"/>).</summary>
	public string Motion { get; set; } = "";

	/// <summary>How fast its motion runs: 1 is the clan tags' own pace; 0 not set (1).</summary>
	public float Speed { get; set; }

	/// <summary>How many bands its motion runs in along the item; 0 not set (8).</summary>
	public int Bands { get; set; }

	/// <summary>The colours its motion goes through, "#rrggbb" each, space between; "" for the motion's own.</summary>
	public string Palette { get; set; } = "";

	/// <summary>Whether the part isn't drawn (parts only: the whole item never hides, and a part never takes it from the whole).</summary>
	public bool Hidden { get; set; }

	/// <summary>The prop drawn in the part's place (parts only): a name <see cref="PicassoItemProps.Find"/> knows, "" for none.</summary>
	public string Prop { get; set; } = "";

	/// <summary>Where the prop sits from the part's middle, inches along the model's own x, y and z.</summary>
	public float PropX { get; set; }
	public float PropY { get; set; }
	public float PropZ { get; set; }

	/// <summary>How the prop is turned, degrees (pitch, yaw, roll), in the model's own space.</summary>
	public float PropPitch { get; set; }
	public float PropYaw { get; set; }
	public float PropRoll { get; set; }

	/// <summary>How many times its fitted size the prop is drawn (1 fills the part's longest side); 0 not set (1).</summary>
	public float PropScale { get; set; }

	/// <summary>Whether the part isn't drawn: hidden, or replaced by its prop.</summary>
	public bool Hides => Hidden || Prop != "";

	/// <summary>Whether the prop is placed anywhere but the part's middle, turned or scaled.</summary>
	public bool PropMoved => PropX != 0f || PropY != 0f || PropZ != 0f || PropPitch != 0f || PropYaw != 0f || PropRoll != 0f || PropScale != 0f;

	/// <summary>The part's brush strokes, oldest first (none on the whole item: paint lands on a part).</summary>
	public List<PicassoItemPaintStroke> Strokes { get; set; } = new List<PicassoItemPaintStroke>();

	/// <summary>Whether it sets any of the look (colour, finish and its values, pattern, motion, hidden, prop), strokes aside.</summary>
	public bool HasLook => !(Colour == "" && Finish == "" && Metalness < 0f && Roughness < 0f && Glow < 0f && Pattern == ""
		&& PatternColour == "" && PatternScale == 0f && PatternScroll == 0f && Motion == "" && Speed == 0f && Bands == 0
		&& Palette == "" && !Hidden && Prop == "");

	/// <summary>Whether it has brush strokes.</summary>
	public bool HasStrokes => Strokes is not null && Strokes.Count > 0;

	/// <summary>Whether it changes nothing: no look and no strokes.</summary>
	public bool IsEmpty => !HasLook && !HasStrokes;

	/// <summary>Whether it needs a material of its own (a finish or its values, a pattern or a motion), not just a tint.</summary>
	public bool NeedsMaterial => Finish != "" || Metalness >= 0f || Roughness >= 0f || Glow >= 0f || Pattern != "" || Motion != "";

	/// <summary>Whether its colour moves.</summary>
	public bool IsAnimated => Motion != "";

	/// <summary>
	/// This part's paint (<paramref name="part"/>, null for none) over <paramref name="whole"/>'s: each field its own when
	/// set, else the whole item's; <see cref="Hidden"/> and the prop only the part's own.
	/// </summary>
	public void Merge( PicassoItemPaint part, PicassoItemPaint whole )
	{
		CopyLook( whole );
		Name = part is null ? "" : part.Name;
		Hidden = part is not null && part.Hidden;
		CopyProp( part );
		if ( part is null ) return;
		Colour = Pick( part.Colour, whole.Colour );
		Finish = Pick( part.Finish, whole.Finish );
		if ( part.Metalness >= 0f ) Metalness = part.Metalness;
		if ( part.Roughness >= 0f ) Roughness = part.Roughness;
		if ( part.Glow >= 0f ) Glow = part.Glow;
		Pattern = Pick( part.Pattern, whole.Pattern );
		PatternColour = Pick( part.PatternColour, whole.PatternColour );
		if ( part.PatternScale != 0f ) PatternScale = part.PatternScale;
		if ( part.PatternScroll != 0f ) PatternScroll = part.PatternScroll;
		Motion = Pick( part.Motion, whole.Motion );
		if ( part.Speed != 0f ) Speed = part.Speed;
		if ( part.Bands != 0 ) Bands = part.Bands;
		Palette = Pick( part.Palette, whole.Palette );
	}

	/// <summary>Takes everything from <paramref name="other"/>: its name, its look and a copy of its strokes.</summary>
	public void CopyFrom( PicassoItemPaint other )
	{
		Name = other.Name;
		CopyLook( other );
		Strokes = new List<PicassoItemPaintStroke>();
		foreach ( var stroke in other.Strokes ) Strokes.Add( stroke.Copy() );
	}

	/// <summary>Takes everything but the name from <paramref name="other"/>.</summary>
	public void CopyLook( PicassoItemPaint other )
	{
		Colour = other.Colour;
		Finish = other.Finish;
		Metalness = other.Metalness;
		Roughness = other.Roughness;
		Glow = other.Glow;
		Pattern = other.Pattern;
		PatternColour = other.PatternColour;
		PatternScale = other.PatternScale;
		PatternScroll = other.PatternScroll;
		Motion = other.Motion;
		Speed = other.Speed;
		Bands = other.Bands;
		Palette = other.Palette;
		Hidden = other.Hidden;
		CopyProp( other );
	}

	// The prop and its placing from other (none for null)
	void CopyProp( PicassoItemPaint other )
	{
		Prop = other is null ? "" : other.Prop;
		PropX = other is null ? 0f : other.PropX;
		PropY = other is null ? 0f : other.PropY;
		PropZ = other is null ? 0f : other.PropZ;
		PropPitch = other is null ? 0f : other.PropPitch;
		PropYaw = other is null ? 0f : other.PropYaw;
		PropRoll = other is null ? 0f : other.PropRoll;
		PropScale = other is null ? 0f : other.PropScale;
	}

	/// <summary>Sets nothing (the name stays).</summary>
	public void Reset()
	{
		Colour = "";
		Finish = "";
		Metalness = -1f;
		Roughness = -1f;
		Glow = -1f;
		Pattern = "";
		PatternColour = "";
		PatternScale = 0f;
		PatternScroll = 0f;
		Motion = "";
		Speed = 0f;
		Bands = 0;
		Palette = "";
		Hidden = false;
		CopyProp( null );
	}

	/// <summary>Text telling this paint's look from another's (the name aside), for sharing what draws it.</summary>
	public string Key() => Colour + "|" + Finish + "|" + Metalness + "|" + Roughness + "|" + Glow + "|" + Pattern + "|" + PatternColour
		+ "|" + PatternScale + "|" + PatternScroll + "|" + Motion + "|" + Speed + "|" + Bands + "|" + Palette + "|" + (Hidden ? "hidden" : "");

	static string Pick( string own, string whole ) => own != "" ? own : whole;
}
