/// <summary>
/// One eye's drawing (<see cref="PicassoEyes.Design"/>, and <see cref="PicassoEyes.Right"/> for a right eye of its own),
/// in iris radii (the iris edge is 1): the iris gradient (two colours, or several stops radial, angular or linear) and
/// its streaks, how real its fibres look, the limbal ring, the pupil's shape,
/// the white and its veins, the cornea's shine and gloss, a glow, a turn of the whole drawing and up to
/// <see cref="MostLayers"/> shape layers drawn in order. Colours left "" take <see cref="PicassoEyes"/>' own (its
/// Colour, Sclera, Glow). Plain data saved with the look; the getters keep anyone's values within limits. Engine-free.
/// </summary>
public sealed class PicassoEyeLook
{
	public const int MostLayers = 10;
	public const float LeastPupil = 0.2f;
	public const float MostPupil = 3f;
	public const float MostLimbal = 0.5f;
	public const float MostShine = 2f;
	public const float MostGloss = 2f;
	public const int MostStops = 6;
	public const float LeastStreakScale = 1f;
	public const float MostStreakScale = 64f;

	/// <summary>The iris's inner and outer colours ("" inner: the eyes' Colour; "" outer: one colour).</summary>
	public string Inner { get; set; } = "";
	public string Outer { get; set; } = "";

	/// <summary>Where the gradient starts and ends, 0 to 1 of the iris radius.</summary>
	public float From { get; set; }
	public float To { get; set; } = 1f;

	/// <summary>
	/// A gradient of several colours over the iris, in place of <see cref="Inner"/>/<see cref="Outer"/>: its kind
	/// ("radial" centre to edge, "angular" round the eye, "linear" across it; "" none), its angle (degrees: where an
	/// angular one starts, which way a linear one runs) and up to <see cref="MostStops"/> stops, blended smoothly.
	/// </summary>
	public string Gradient { get; set; } = "";
	public float GradientAngle { get; set; }
	public List<PicassoEyeStop> Stops { get; set; } = new List<PicassoEyeStop>();

	/// <summary>Streaks blending the iris's colours in strands out from the pupil: how much, 0 to 1, and how many round the eye (1 to 64).</summary>
	public float Streaks { get; set; }
	public float StreakScale { get; set; } = 12f;

	/// <summary>How real the iris looks: 0 a flat drawing, 1 the eye's own fibres and crypts.</summary>
	public float Texture { get; set; } = 1f;

	/// <summary>The limbal ring (the iris's dark edge): colour ("" the eye's own), width 0 to 0.5, softness 0 to 1.</summary>
	public string Limbal { get; set; } = "";
	public float LimbalWidth { get; set; } = 0.09f;
	public float LimbalSoftness { get; set; } = 0.5f;

	/// <summary>The pupil: shape (round, slit, bar, cross, star, ring, none), size (times the eyes' pupil size, 0.2 to 3), turn (degrees), colour ("" black).</summary>
	public string PupilShape { get; set; } = "round";
	public float PupilSize { get; set; } = 1f;
	public float PupilTurn { get; set; }
	public string PupilColour { get; set; } = "";

	/// <summary>The white's colour ("" the eyes' Sclera), and whether it is painted solid (black or red whites) rather than tinted.</summary>
	public string White { get; set; } = "";
	public bool WhitePaint { get; set; }
	/// <summary>The white's second colour ("" none): the white goes from <see cref="White"/> at the iris's edge to this at the eyeball's edge.</summary>
	public string White2 { get; set; } = "";

	/// <summary>
	/// The drawing covers the whole visible eye, not just the iris: its disc's edge (radius 1) is the eyeball's visible
	/// edge, so the iris colour, gradient, layers and paths fill the white too (owner, r18: references whose whole eye is
	/// coloured).
	/// </summary>
	public bool Cover { get; set; }

	/// <summary>Veins on the white: colour ("" the eye's own red) and how many more, 0 to 1.</summary>
	public string Veins { get; set; } = "";
	public float VeinAmount { get; set; }

	/// <summary>The cornea's catchlight: size 0 to 1 (0 none), strength 0 to 2, where round the eye (degrees).</summary>
	public float ShineSize { get; set; }
	public float ShineStrength { get; set; } = 1f;
	public float ShineAngle { get; set; } = 45f;

	/// <summary>A second catchlight: size 0 to 1 (0 none), strength 0 to 2, where round the eye (degrees).</summary>
	public float Shine2Size { get; set; }
	public float Shine2Strength { get; set; } = 1f;
	public float Shine2Angle { get; set; } = 225f;

	/// <summary>How wet the cornea's reflection is, 0 to 2 (1 as made).</summary>
	public float Gloss { get; set; } = 1f;

	/// <summary>The iris's glow: colour ("" the eyes' Glow) and strength 0 to 1.</summary>
	public string GlowColour { get; set; } = "";
	public float GlowStrength { get; set; } = 0.5f;

	/// <summary>The whole drawing turned, degrees.</summary>
	public float Turn { get; set; }

	/// <summary>The shape layers, drawn in order (later on top), at most <see cref="MostLayers"/>.</summary>
	public List<PicassoEyeLayer> Layers { get; set; } = new List<PicassoEyeLayer>();

	public float FromNow() => Within( From, 0f, 1f, 0f );
	public float ToNow() => Within( To, 0f, 1f, 1f );
	public float TextureNow() => Within( Texture, 0f, 1f, 1f );
	public int GradientIndex() => GradientIndexOf( Gradient );
	public float GradientAngleNow() => Within( GradientAngle, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, 0f );
	public float StreaksNow() => Within( Streaks, 0f, 1f, 0f );
	public float StreakScaleNow() => Within( StreakScale, LeastStreakScale, MostStreakScale, 12f );

	/// <summary>How many gradient stops draw: none without a kind, at most <see cref="MostStops"/>.</summary>
	public int StopCount() => GradientIndex() == 0 || Stops is null ? 0 : Math.Min( Stops.Count, MostStops );

	/// <summary>A gradient kind's number (1 radial, 2 angular, 3 linear; 0 none or unknown).</summary>
	public static int GradientIndexOf( string kind )
	{
		switch ( (kind ?? "").Trim().ToLowerInvariant() )
		{
			case "radial": return 1;
			case "angular": return 2;
			case "linear": return 3;
		}
		return 0;
	}

	/// <summary>A gradient kind's name ("" for 0).</summary>
	public static string GradientNameOf( int index )
	{
		switch ( index )
		{
			case 1: return "radial";
			case 2: return "angular";
			case 3: return "linear";
		}
		return "";
	}
	public float LimbalWidthNow() => Within( LimbalWidth, 0f, MostLimbal, 0.09f );
	public float LimbalSoftnessNow() => Within( LimbalSoftness, 0f, 1f, 0.5f );
	public int PupilIndex() => Math.Max( PicassoEyeShapes.PupilIndexOf( PupilShape ), 0 );
	public float PupilSizeNow() => Within( PupilSize, LeastPupil, MostPupil, 1f );
	public float PupilTurnNow() => Within( PupilTurn, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, 0f );
	public float VeinAmountNow() => Within( VeinAmount, 0f, 1f, 0f );
	public float ShineSizeNow() => Within( ShineSize, 0f, 1f, 0f );
	public float ShineStrengthNow() => Within( ShineStrength, 0f, MostShine, 1f );
	public float ShineAngleNow() => Within( ShineAngle, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, 45f );
	public float Shine2SizeNow() => Within( Shine2Size, 0f, 1f, 0f );
	public float Shine2StrengthNow() => Within( Shine2Strength, 0f, MostShine, 1f );
	public float Shine2AngleNow() => Within( Shine2Angle, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, 225f );
	public float GlossNow() => Within( Gloss, 0f, MostGloss, 1f );
	public float GlowStrengthNow() => Within( GlowStrength, 0f, 1f, 0.5f );
	public float TurnNow() => Within( Turn, -PicassoEyeLayer.MostAngle, PicassoEyeLayer.MostAngle, 0f );

	/// <summary>How many layers draw (at most <see cref="MostLayers"/>).</summary>
	public int LayerCount() => Layers is null ? 0 : Math.Min( Layers.Count, MostLayers );

	/// <summary>Whether it draws anything the plain eye doesn't (a colour of its own, a shape, a changed number).</summary>
	public bool IsSet()
	{
		return Rgb( Inner ) is not null || Rgb( Outer ) is not null || StopCount() > 0 || StreaksNow() != 0f || FromNow() != 0f || ToNow() != 1f || TextureNow() != 1f
			|| Rgb( Limbal ) is not null || LimbalWidthNow() != 0.09f || LimbalSoftnessNow() != 0.5f
			|| PupilIndex() != 0 || PupilSizeNow() != 1f || PupilTurnNow() != 0f || Rgb( PupilColour ) is not null
			|| Rgb( White ) is not null || WhitePaint || Rgb( White2 ) is not null || Cover || Rgb( Veins ) is not null || VeinAmountNow() != 0f
			|| ShineSizeNow() != 0f || Shine2SizeNow() != 0f || GlossNow() != 1f || Rgb( GlowColour ) is not null || TurnNow() != 0f || LayerCount() > 0;
	}

	/// <summary>Back to the plain eye (no layers), keeping its own objects.</summary>
	public void Reset()
	{
		Inner = "";
		Outer = "";
		From = 0f;
		To = 1f;
		Texture = 1f;
		Gradient = "";
		GradientAngle = 0f;
		if ( Stops is null ) Stops = new List<PicassoEyeStop>();
		Stops.Clear();
		Streaks = 0f;
		StreakScale = 12f;
		Limbal = "";
		LimbalWidth = 0.09f;
		LimbalSoftness = 0.5f;
		PupilShape = "round";
		PupilSize = 1f;
		PupilTurn = 0f;
		PupilColour = "";
		White = "";
		WhitePaint = false;
		White2 = "";
		Cover = false;
		Veins = "";
		VeinAmount = 0f;
		ShineSize = 0f;
		ShineStrength = 1f;
		ShineAngle = 45f;
		Shine2Size = 0f;
		Shine2Strength = 1f;
		Shine2Angle = 225f;
		Gloss = 1f;
		GlowColour = "";
		GlowStrength = 0.5f;
		Turn = 0f;
		if ( Layers is null ) Layers = new List<PicassoEyeLayer>();
		Layers.Clear();
	}

	/// <summary>Takes another's settings (its layers copied).</summary>
	public void CopyFrom( PicassoEyeLook other )
	{
		Inner = other.Inner ?? "";
		Outer = other.Outer ?? "";
		From = other.From;
		To = other.To;
		Texture = other.Texture;
		Gradient = other.Gradient ?? "";
		GradientAngle = other.GradientAngle;
		CopyStops( other.Stops );
		Streaks = other.Streaks;
		StreakScale = other.StreakScale;
		Limbal = other.Limbal ?? "";
		LimbalWidth = other.LimbalWidth;
		LimbalSoftness = other.LimbalSoftness;
		PupilShape = other.PupilShape ?? "round";
		PupilSize = other.PupilSize;
		PupilTurn = other.PupilTurn;
		PupilColour = other.PupilColour ?? "";
		White = other.White ?? "";
		WhitePaint = other.WhitePaint;
		White2 = other.White2 ?? "";
		Cover = other.Cover;
		Veins = other.Veins ?? "";
		VeinAmount = other.VeinAmount;
		ShineSize = other.ShineSize;
		ShineStrength = other.ShineStrength;
		ShineAngle = other.ShineAngle;
		Shine2Size = other.Shine2Size;
		Shine2Strength = other.Shine2Strength;
		Shine2Angle = other.Shine2Angle;
		Gloss = other.Gloss;
		GlowColour = other.GlowColour ?? "";
		GlowStrength = other.GlowStrength;
		Turn = other.Turn;
		CopyLayers( other.Layers );
	}

	/// <summary>Its stops become copies of <paramref name="stops"/> (at most <see cref="MostStops"/>), reusing its own objects.</summary>
	public void CopyStops( List<PicassoEyeStop> stops )
	{
		if ( Stops is null ) Stops = new List<PicassoEyeStop>();
		var count = stops is null ? 0 : Math.Min( stops.Count, MostStops );
		while ( Stops.Count > count ) Stops.RemoveAt( Stops.Count - 1 );
		for ( int i = 0; i < count; i++ )
		{
			if ( i >= Stops.Count ) Stops.Add( new PicassoEyeStop() );
			Stops[i].Colour = stops[i] is null ? "" : stops[i].Colour ?? "";
			Stops[i].Position = stops[i] is null ? 0f : stops[i].Position;
		}
	}

	/// <summary>Its layers become copies of <paramref name="layers"/> (at most <see cref="MostLayers"/>), reusing its own objects.</summary>
	public void CopyLayers( List<PicassoEyeLayer> layers )
	{
		if ( Layers is null ) Layers = new List<PicassoEyeLayer>();
		var count = layers is null ? 0 : Math.Min( layers.Count, MostLayers );
		while ( Layers.Count > count ) Layers.RemoveAt( Layers.Count - 1 );
		for ( int i = 0; i < count; i++ )
		{
			if ( i >= Layers.Count ) Layers.Add( new PicassoEyeLayer() );
			if ( layers[i] is not null ) Layers[i].CopyFrom( layers[i] );
		}
	}

	/// <summary>A copy kept within limits (colours that aren't "#rrggbb" dropped, numbers clamped, at most <see cref="MostLayers"/> clean layers).</summary>
	public PicassoEyeLook Clean()
	{
		var clean = new PicassoEyeLook();
		clean.Inner = Hex( Inner );
		clean.Outer = Hex( Outer );
		clean.From = FromNow();
		clean.To = ToNow();
		clean.Texture = TextureNow();
		// A gradient keeps only stops with a colour, and only with a kind
		if ( GradientIndex() > 0 && Stops is not null )
		{
			for ( int i = 0; i < Stops.Count && clean.Stops.Count < MostStops; i++ )
			{
				if ( Stops[i] is null || Hex( Stops[i].Colour ) == "" ) continue;
				var stop = new PicassoEyeStop();
				stop.Colour = Hex( Stops[i].Colour );
				stop.Position = Stops[i].PositionNow();
				clean.Stops.Add( stop );
			}
		}
		clean.Gradient = clean.Stops.Count > 0 ? GradientNameOf( GradientIndex() ) : "";
		clean.GradientAngle = GradientAngleNow();
		clean.Streaks = StreaksNow();
		clean.StreakScale = StreakScaleNow();
		clean.Limbal = Hex( Limbal );
		clean.LimbalWidth = LimbalWidthNow();
		clean.LimbalSoftness = LimbalSoftnessNow();
		clean.PupilShape = PicassoEyeShapes.PupilNameOf( PupilIndex() );
		clean.PupilSize = PupilSizeNow();
		clean.PupilTurn = PupilTurnNow();
		clean.PupilColour = Hex( PupilColour );
		clean.White = Hex( White );
		clean.WhitePaint = WhitePaint;
		clean.White2 = Hex( White2 );
		clean.Cover = Cover;
		clean.Veins = Hex( Veins );
		clean.VeinAmount = VeinAmountNow();
		clean.ShineSize = ShineSizeNow();
		clean.ShineStrength = ShineStrengthNow();
		clean.ShineAngle = ShineAngleNow();
		clean.Shine2Size = Shine2SizeNow();
		clean.Shine2Strength = Shine2StrengthNow();
		clean.Shine2Angle = Shine2AngleNow();
		clean.Gloss = GlossNow();
		clean.GlowColour = Hex( GlowColour );
		clean.GlowStrength = GlowStrengthNow();
		clean.Turn = TurnNow();
		for ( int i = 0; i < LayerCount(); i++ )
			if ( Layers[i] is not null ) clean.Layers.Add( Layers[i].Clean() );
		return clean;
	}

	static float[] Rgb( string hex ) => PicassoEyes.Rgb( hex );

	// "#rrggbb" lower case, "" for anything else
	static string Hex( string text ) => PicassoEyes.Rgb( text ) is null ? "" : "#" + text.TrimStart( '#' ).ToLowerInvariant();

	static float Within( float value, float least, float most, float otherwise )
	{
		if ( value != value ) return otherwise;
		return Math.Clamp( value, least, most );
	}
}
