/// <summary>
/// What photo mode adds to the shot (<see cref="PicassoPhotoThing"/>): stand-ins, props and lights, at most
/// <see cref="MostStandIns"/>, <see cref="MostProps"/> and <see cref="MostLights"/>. Local to the photo: never sent,
/// never saved, gone when photo mode closes. Its JSON is what undo keeps; <see cref="Tidy"/> puts right anything read
/// back. Also the light colours offered and the orbit clip's numbers. Engine-free.
/// </summary>
public sealed class PicassoPhotoSet
{
	public const int MostStandIns = 6;
	public const int MostProps = 12;
	public const int MostLights = 8;
	/// <summary>How far from where you stood anything may go, inches.</summary>
	public const float MostReach = 2000f;
	public const float LeastStandInScale = 0.25f;
	public const float MostStandInScale = 3f;
	public const float MostBrightness = 20f;
	public const float LeastLightReach = 50f;
	public const float MostLightReach = 2000f;
	public const int ColourCount = 8;

	public List<PicassoPhotoThing> Things { get; set; } = new List<PicassoPhotoThing>();

	/// <summary>How many things of <paramref name="kind"/> there are.</summary>
	public int Count( string kind )
	{
		var count = 0;
		foreach ( var thing in Things )
			if ( thing is not null && thing.Kind == kind ) count++;
		return count;
	}

	/// <summary>The most of <paramref name="kind"/> a shot holds.</summary>
	public static int MostOf( string kind ) => kind == PicassoPhotoThing.StandIn ? MostStandIns : kind == PicassoPhotoThing.Prop ? MostProps : kind == PicassoPhotoThing.Light ? MostLights : 0;

	/// <summary>Why another <paramref name="kind"/> can't be added ("" when it can).</summary>
	public string WhyNotAdd( string kind )
	{
		var most = MostOf( kind );
		if ( most == 0 ) return "Photo mode doesn't know that";
		if ( Count( kind ) < most ) return "";
		var noun = kind == PicassoPhotoThing.StandIn ? "characters" : kind == PicassoPhotoThing.Prop ? "props" : "lights";
		return "A shot holds at most " + most + " " + noun;
	}

	/// <summary>
	/// Puts every thing right (a set read back from undo): unknown kinds and stand-in bodies not in
	/// <paramref name="bodies"/> (or <see cref="PicassoPhotoThing.You"/>) go, numbers are held in range, names cut, and
	/// each kind is cut to its most.
	/// </summary>
	public void Tidy( string[] bodies )
	{
		if ( Things is null ) Things = new List<PicassoPhotoThing>();
		var kept = new List<PicassoPhotoThing>();
		var standIns = 0;
		var props = 0;
		var lights = 0;
		foreach ( var thing in Things )
		{
			if ( thing is null ) continue;
			var kind = thing.Kind ?? "";
			if ( kind == PicassoPhotoThing.StandIn )
			{
				if ( standIns >= MostStandIns || !KnownBody( thing.Body, bodies ) ) continue;
				standIns++;
				thing.Scale = Math.Clamp( thing.Scale, LeastStandInScale, MostStandInScale );
				thing.Emote = thing.Emote ?? "";
				thing.Frame = thing.Frame < 0f ? -1f : Math.Clamp( thing.Frame, 0f, 1f );
				if ( thing.Pose is not null )
				{
					PicassoPoseLimits.Tidy( thing.Pose );
					if ( PicassoPoseLimits.Refusal( thing.Pose, false ) != "" ) thing.Pose = null;
				}
			}
			else if ( kind == PicassoPhotoThing.Prop )
			{
				if ( props >= MostProps || thing.Model is null || PicassoPoseLimits.PropRefusal( thing.Model ) != "" ) continue;
				props++;
				thing.Scale = Math.Clamp( thing.Scale, PicassoPoseLimits.LeastPropScale, PicassoPoseLimits.MostPropScale );
			}
			else if ( kind == PicassoPhotoThing.Light )
			{
				if ( lights >= MostLights ) continue;
				lights++;
				thing.Shape = thing.Shape == "spot" ? "spot" : "point";
				thing.Colour = ValidColour( thing.Colour ) ? thing.Colour.ToUpperInvariant() : "#FFFFFF";
				thing.Brightness = Math.Clamp( thing.Brightness, 0f, MostBrightness );
				thing.Reach = Math.Clamp( thing.Reach, LeastLightReach, MostLightReach );
				thing.Scale = 1f;
			}
			else continue;
			var at = thing.At();
			if ( at.Length > MostReach ) at = at.Normal * MostReach;
			var turn = thing.Turn();
			thing.Place( at, new Angles( Wrap( turn.pitch ), Wrap( turn.yaw ), Wrap( turn.roll ) ) );
			thing.Name = Cut( thing.Name ?? "", 40 );
			kept.Add( thing );
		}
		Things = kept;
	}

	static bool KnownBody( string body, string[] bodies )
	{
		if ( body == PicassoPhotoThing.You ) return true;
		if ( body is null || bodies is null ) return false;
		foreach ( var known in bodies )
			if ( known == body ) return true;
		return false;
	}

	/// <summary>Whether <paramref name="text"/> is a colour as #RRGGBB.</summary>
	public static bool ValidColour( string text )
	{
		if ( text is null || text.Length != 7 || text[0] != '#' ) return false;
		for ( int i = 1; i < 7; i++ )
		{
			var c = text[i];
			var hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
			if ( !hex ) return false;
		}
		return true;
	}

	/// <summary>The light colours offered, as #RRGGBB.</summary>
	public static string ColourAt( int i )
	{
		switch ( i )
		{
			case 0: return "#FFFFFF";
			case 1: return "#FFD9B0";
			case 2: return "#B8D0FF";
			case 3: return "#FF4D4D";
			case 4: return "#FF9A2E";
			case 5: return "#4DFF88";
			case 6: return "#3D8BFF";
			case 7: return "#FF4FD8";
		}
		return "#FFFFFF";
	}

	public static string ColourNameAt( int i )
	{
		switch ( i )
		{
			case 0: return "White";
			case 1: return "Warm";
			case 2: return "Cool";
			case 3: return "Red";
			case 4: return "Amber";
			case 5: return "Green";
			case 6: return "Blue";
			case 7: return "Pink";
		}
		return "White";
	}

	// Degrees in -180 to 180
	static float Wrap( float degrees )
	{
		var d = degrees % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d < -180f ) d += 360f;
		return d;
	}

	static string Cut( string text, int most ) => text.Length <= most ? text : text.Substring( 0, most );

	// ------------------------------------------------------------------ the orbit clip

	/// <summary>An orbit clip's frame time: 12.5 frames a second (a GIF counts in hundredths).</summary>
	public const int ClipDelayCentis = 8;
	public const float LeastClipSeconds = 2f;
	public const float MostClipSeconds = 8f;

	/// <summary>How many frames a clip of <paramref name="seconds"/> holds (whole turns, at least 2).</summary>
	public static int ClipFrames( float seconds )
	{
		var held = Math.Clamp( seconds, LeastClipSeconds, MostClipSeconds );
		return Math.Max( 2, (int)MathF.Round( held * 100f / ClipDelayCentis ) );
	}

	/// <summary>The yaw (degrees) frame <paramref name="frame"/> of <paramref name="frames"/> turns by: one whole turn, never the same picture twice.</summary>
	public static float ClipYaw( int frame, int frames ) => frames <= 0 ? 0f : 360f * frame / frames;

	/// <summary>
	/// The clip's size for a photo frame of <paramref name="width"/> by <paramref name="height"/> pixels: its longer side
	/// <paramref name="longest"/> (no bigger than the frame), the same shape, even numbers (rounded down, so never past
	/// the frame), at least 2 by 2.
	/// </summary>
	public static int[] ClipSize( int width, int height, int longest )
	{
		var w = Math.Max( 1, width );
		var h = Math.Max( 1, height );
		var side = Math.Clamp( longest, 2, Math.Max( w, h ) );
		var k = (float)side / Math.Max( w, h );
		var cw = Math.Max( 2, (int)(w * k / 2f + 0.001f) * 2 );
		var ch = Math.Max( 2, (int)(h * k / 2f + 0.001f) * 2 );
		return new int[] { cw, ch };
	}

	/// <summary>An orbit clip's file name: "orbit-20261203-213005.gif" (and "-2" on for another in the same second).</summary>
	public static string ClipName( int year, int month, int day, int hour, int minute, int second, int extra )
	{
		var name = "orbit-" + year.ToString( "D4" ) + month.ToString( "D2" ) + day.ToString( "D2" ) + "-" + hour.ToString( "D2" ) + minute.ToString( "D2" ) + second.ToString( "D2" );
		return (extra > 0 ? name + "-" + extra : name) + ".gif";
	}
}
