/// <summary>
/// Photo mode's look, as one value undo can keep (JSON): the lens (field of view, roll, depth of field), exposure, a
/// filter (a grade preset) with its own amounts, the frame (an aspect cut out of the screen, a thirds grid), the face,
/// the lights, the background, and what is hidden. Filters, aspects and light presets are named here; the engine side
/// turns them into post-processing, the frame's bars and lights. Engine-free.
/// </summary>
public sealed class PicassoPhotoLook
{
	public const int MoodCount = 7;
	public const int LightCount = 6;
	public const int BackgroundCount = 2;
	public const int AspectCount = 7;

	public static string AspectAt( int i )
	{
		switch ( i )
		{
			case 0: return "screen";
			case 1: return "16:9";
			case 2: return "21:9";
			case 3: return "4:3";
			case 4: return "1:1";
			case 5: return "4:5";
			case 6: return "9:16";
		}
		return "";
	}

	public static string AspectNameAt( int i )
	{
		switch ( i )
		{
			case 0: return "Whole screen";
			case 1: return "Wide 16:9";
			case 2: return "Cinema 21:9";
			case 3: return "Classic 4:3";
			case 4: return "Square 1:1";
			case 5: return "Portrait 4:5";
			case 6: return "Story 9:16";
		}
		return "";
	}

	/// <summary>Width over height of <paramref name="aspect"/>; 0 for the whole screen (or one it doesn't know).</summary>
	public static float RatioOf( string aspect )
	{
		switch ( aspect )
		{
			case "16:9": return 16f / 9f;
			case "21:9": return 2.39f;
			case "4:3": return 4f / 3f;
			case "1:1": return 1f;
			case "4:5": return 0.8f;
			case "9:16": return 9f / 16f;
		}
		return 0f;
	}

	/// <summary>
	/// The photo's part of a <paramref name="width"/> × <paramref name="height"/> screen for <paramref name="aspect"/>:
	/// the largest centred rectangle of its ratio, in whole pixels { x, y, width, height } (the whole screen for none).
	/// </summary>
	public static int[] FrameOf( string aspect, int width, int height )
	{
		var ratio = RatioOf( aspect );
		if ( ratio <= 0f || width <= 0 || height <= 0 ) return new int[] { 0, 0, Math.Max( 0, width ), Math.Max( 0, height ) };
		var w = width;
		var h = (int)MathF.Round( width / ratio );
		if ( h > height )
		{
			h = height;
			w = Math.Min( width, (int)MathF.Round( height * ratio ) );
		}
		w = Math.Max( 1, w );
		h = Math.Max( 1, h );
		return new int[] { (width - w) / 2, (height - h) / 2, w, h };
	}

	static bool KnownAspect( string aspect )
	{
		for ( int i = 0; i < AspectCount; i++ )
			if ( AspectAt( i ) == aspect ) return true;
		return false;
	}

	public static string MoodAt( int i )
	{
		switch ( i )
		{
			case 0: return "natural";
			case 1: return "warm";
			case 2: return "cool";
			case 3: return "noir";
			case 4: return "faded";
			case 5: return "vivid";
			case 6: return "dream";
		}
		return "";
	}

	public static string MoodNameAt( int i )
	{
		switch ( i )
		{
			case 0: return "Natural";
			case 1: return "Warm";
			case 2: return "Cool";
			case 3: return "Noir";
			case 4: return "Faded";
			case 5: return "Vivid";
			case 6: return "Dream";
		}
		return "";
	}

	public static string LightAt( int i )
	{
		switch ( i )
		{
			case 0: return "world";
			case 1: return "key";
			case 2: return "three-point";
			case 3: return "rim";
			case 4: return "sunset";
			case 5: return "neon";
		}
		return "";
	}

	public static string LightNameAt( int i )
	{
		switch ( i )
		{
			case 0: return "The world's";
			case 1: return "Key light";
			case 2: return "Three point";
			case 3: return "Rim";
			case 4: return "Sunset";
			case 5: return "Neon";
		}
		return "";
	}

	public static string BackgroundAt( int i )
	{
		switch ( i )
		{
			case 0: return "world";
			case 1: return "colour";
		}
		return "";
	}

	public static string BackgroundNameAt( int i )
	{
		switch ( i )
		{
			case 0: return "The world";
			case 1: return "A colour";
		}
		return "";
	}

	/// <summary>Degrees across.</summary>
	public float Fov { get; set; } = 60f;
	/// <summary>Degrees the camera leans.</summary>
	public float Roll { get; set; }
	public bool Focus { get; set; }
	/// <summary>Which part of the screen is the photo (<see cref="AspectAt"/>).</summary>
	public string Aspect { get; set; } = "screen";
	/// <summary>Thirds lines over the frame (never in the photo).</summary>
	public bool Grid { get; set; }
	/// <summary>The face's expression (<see cref="PicassoPhotoExpression"/>), "" for the face as it is.</summary>
	public string Expression { get; set; } = "";
	/// <summary>Inches from the camera to what is sharp.</summary>
	public float FocusDistance { get; set; } = 80f;
	/// <summary>How soft the rest gets, 0 to 1.</summary>
	public float Blur { get; set; } = 0.5f;
	/// <summary>Stops brighter (+) or darker (-).</summary>
	public float Exposure { get; set; }
	public string Mood { get; set; } = "natural";
	/// <summary>How much of the mood, 0 to 1.</summary>
	public float MoodAmount { get; set; } = 1f;
	public float Grain { get; set; }
	/// <summary>A picture style (Picasso's post-processing styles by index, 0 for none) and how much of it, 0 to 1.</summary>
	public int Style { get; set; }
	public float StyleAmount { get; set; } = 1f;
	public float Vignette { get; set; } = 0.2f;
	public string Light { get; set; } = "world";
	/// <summary>The lights' turn round the character, degrees.</summary>
	public float LightTurn { get; set; }
	public string Background { get; set; } = "world";
	/// <summary>The background colour as hex ("#101418").</summary>
	public string BackgroundColour { get; set; } = "#101418";
	public bool HideCharacter { get; set; }
	public bool HideWeapon { get; set; } = true;
	public bool HideOthers { get; set; }
	public bool Freeze { get; set; }
	/// <summary>Your eyes follow the camera while photo mode is open.</summary>
	public bool EyesFollow { get; set; }
	/// <summary>An orbit clip's length in seconds (one whole turn), 2 to 8.</summary>
	public float ClipSeconds { get; set; } = 4f;
	/// <summary>An orbit clip's longer side in pixels: 240, 360 or 480.</summary>
	public int ClipSide { get; set; } = 360;

	/// <summary>Every number in range and every name one it knows (a look read back from undo or a file).</summary>
	public void Tidy()
	{
		Fov = Math.Clamp( Fov, 10f, 120f );
		Roll = Math.Clamp( Roll, -45f, 45f );
		FocusDistance = Math.Clamp( FocusDistance, 4f, 2000f );
		ClipSeconds = Math.Clamp( ClipSeconds, 2f, 8f );
		ClipSide = ClipSide <= 300 ? 240 : ClipSide <= 420 ? 360 : 480;
		Blur = Math.Clamp( Blur, 0f, 1f );
		Exposure = Math.Clamp( Exposure, -3f, 3f );
		MoodAmount = Math.Clamp( MoodAmount, 0f, 1f );
		Grain = Math.Clamp( Grain, 0f, 1f );
		Vignette = Math.Clamp( Vignette, 0f, 1f );
		LightTurn = Math.Clamp( LightTurn, -180f, 180f );
		Style = Math.Clamp( Style, 0, 63 );
		StyleAmount = Math.Clamp( StyleAmount, 0f, 1f );
		if ( !KnownMood( Mood ) ) Mood = "natural";
		if ( !KnownLight( Light ) ) Light = "world";
		if ( !KnownBackground( Background ) ) Background = "world";
		if ( BackgroundColour is null || BackgroundColour.Length != 7 || BackgroundColour[0] != '#' ) BackgroundColour = "#101418";
		if ( !KnownAspect( Aspect ) ) Aspect = "screen";
		if ( !PicassoPhotoExpression.Known( Expression ) ) Expression = "";
	}

	static bool KnownMood( string mood )
	{
		for ( int i = 0; i < MoodCount; i++ )
			if ( MoodAt( i ) == mood ) return true;
		return false;
	}

	static bool KnownLight( string light )
	{
		for ( int i = 0; i < LightCount; i++ )
			if ( LightAt( i ) == light ) return true;
		return false;
	}

	static bool KnownBackground( string background )
	{
		for ( int i = 0; i < BackgroundCount; i++ )
			if ( BackgroundAt( i ) == background ) return true;
		return false;
	}

	/// <summary>The mood's grade at full amount: saturation, contrast, brightness (1 = as is), warmth (-1 cool to 1 warm).</summary>
	public static float[] Grade( string mood )
	{
		switch ( mood )
		{
			case "warm": return new float[] { 1.1f, 1.05f, 1.02f, 0.6f };
			case "cool": return new float[] { 0.95f, 1.05f, 1f, -0.6f };
			case "noir": return new float[] { 0f, 1.35f, 0.95f, 0f };
			case "faded": return new float[] { 0.7f, 0.8f, 1.08f, 0.15f };
			case "vivid": return new float[] { 1.45f, 1.15f, 1f, 0.1f };
			case "dream": return new float[] { 0.85f, 0.85f, 1.12f, -0.2f };
		}
		return new float[] { 1f, 1f, 1f, 0f };
	}

	/// <summary>Photo files: "photo-20261127-213005.png" for a time given as its parts.</summary>
	public static string FileName( int year, int month, int day, int hour, int minute, int second, int extra )
	{
		var name = "photo-" + year.ToString( "D4" ) + month.ToString( "D2" ) + day.ToString( "D2" ) + "-" + hour.ToString( "D2" ) + minute.ToString( "D2" ) + second.ToString( "D2" );
		return (extra > 0 ? name + "-" + extra : name) + ".png";
	}
}
