/// <summary>
/// Eyes read from JSON someone else wrote (a Workshop share, a saved preset): field by field from plain JSON (a
/// script type can't be deserialized while a script calls this), every value kept to its limits, colours only as
/// "#rrggbb", layers at most <see cref="PicassoEyeLook.MostLayers"/>, the animation only into a built-in design.
/// (System.Text.Json isn't in the engine-free tests' reach, so this lives outside Core.)
/// </summary>
public static class PicassoEyesJson
{
	/// <summary>The eyes in <paramref name="json"/>, checked; null when it isn't eyes.</summary>
	public static PicassoEyes Read( string json )
	{
		if ( string.IsNullOrEmpty( json ) ) return null;
		System.Text.Json.Nodes.JsonObject node = null;
		try
		{
			node = System.Text.Json.Nodes.JsonNode.Parse( json ) as System.Text.Json.Nodes.JsonObject;
		}
		catch ( Exception )
		{
			return null;
		}
		return node is null ? null : Eyes( node );
	}

	static PicassoEyes Eyes( System.Text.Json.Nodes.JsonObject node )
	{
		// Set raw, then kept to the limits through the getters
		var read = new PicassoEyes();
		read.GlowStrength = Number( node, "GlowStrength", read.GlowStrength );
		read.IrisSize = Number( node, "IrisSize", read.IrisSize );
		read.PupilSize = Number( node, "PupilSize", read.PupilSize );
		read.Pattern = Number( node, "Pattern", read.Pattern );

		var eyes = new PicassoEyes();
		eyes.Colour = Hex( Field( node, "Colour" ) );
		eyes.RightColour = Hex( Field( node, "RightColour" ) );
		eyes.Sclera = Hex( Field( node, "Sclera" ) );
		eyes.Glow = Hex( Field( node, "Glow" ) );
		eyes.GlowStrength = read.Strength();
		eyes.IrisSize = read.Iris();
		eyes.PupilSize = read.Pupil();
		eyes.Pattern = read.PatternSeed();
		eyes.Design = Look( node["Design"] as System.Text.Json.Nodes.JsonObject );
		eyes.Right = Look( node["Right"] as System.Text.Json.Nodes.JsonObject );
		var anim = node["Anim"] as System.Text.Json.Nodes.JsonObject;
		if ( anim is not null && PicassoEyePresets.Has( Field( anim, "Target" ) ) )
		{
			eyes.Anim = new PicassoEyeAnim();
			eyes.Anim.Target = PicassoEyePresets.NameOf( PicassoEyePresets.IndexOf( Field( anim, "Target" ) ) );
			eyes.Anim.Hold = Number( anim, "Hold", 2f );
			eyes.Anim.Blend = Number( anim, "Blend", 1f );
			eyes.Anim.Loop = Field( anim, "Loop" ).ToLowerInvariant() == "true";
			eyes.Anim.Hold = eyes.Anim.HoldNow();
			eyes.Anim.Blend = eyes.Anim.BlendNow();
		}
		return eyes;
	}

	static PicassoEyeLook Look( System.Text.Json.Nodes.JsonObject node )
	{
		if ( node is null ) return null;
		var look = new PicassoEyeLook();
		look.Inner = Field( node, "Inner" );
		look.Outer = Field( node, "Outer" );
		look.From = Number( node, "From", 0f );
		look.To = Number( node, "To", 1f );
		look.Texture = Number( node, "Texture", 1f );
		look.Gradient = Field( node, "Gradient" );
		look.GradientAngle = Number( node, "GradientAngle", 0f );
		look.Streaks = Number( node, "Streaks", 0f );
		look.StreakScale = Number( node, "StreakScale", 12f );
		var stops = node["Stops"] as System.Text.Json.Nodes.JsonArray;
		if ( stops is not null )
		{
			foreach ( var item in stops )
			{
				if ( look.Stops.Count >= PicassoEyeLook.MostStops ) break;
				var stop = item as System.Text.Json.Nodes.JsonObject;
				if ( stop is null ) continue;
				var read = new PicassoEyeStop();
				read.Colour = Field( stop, "Colour" );
				read.Position = Number( stop, "Position", 0f );
				look.Stops.Add( read );
			}
		}
		look.Limbal = Field( node, "Limbal" );
		look.LimbalWidth = Number( node, "LimbalWidth", 0.09f );
		look.LimbalSoftness = Number( node, "LimbalSoftness", 0.5f );
		look.PupilShape = Field( node, "PupilShape" );
		look.PupilSize = Number( node, "PupilSize", 1f );
		look.PupilTurn = Number( node, "PupilTurn", 0f );
		look.PupilColour = Field( node, "PupilColour" );
		look.White = Field( node, "White" );
		look.WhitePaint = Field( node, "WhitePaint" ).ToLowerInvariant() == "true";
		look.White2 = Field( node, "White2" );
		look.Cover = Field( node, "Cover" ).ToLowerInvariant() == "true";
		look.Veins = Field( node, "Veins" );
		look.VeinAmount = Number( node, "VeinAmount", 0f );
		look.ShineSize = Number( node, "ShineSize", 0f );
		look.ShineStrength = Number( node, "ShineStrength", 1f );
		look.ShineAngle = Number( node, "ShineAngle", 45f );
		look.Shine2Size = Number( node, "Shine2Size", 0f );
		look.Shine2Strength = Number( node, "Shine2Strength", 1f );
		look.Shine2Angle = Number( node, "Shine2Angle", 225f );
		look.Gloss = Number( node, "Gloss", 1f );
		look.GlowColour = Field( node, "GlowColour" );
		look.GlowStrength = Number( node, "GlowStrength", 0.5f );
		look.Turn = Number( node, "Turn", 0f );
		var layers = node["Layers"] as System.Text.Json.Nodes.JsonArray;
		if ( layers is not null )
		{
			foreach ( var item in layers )
			{
				if ( look.Layers.Count >= PicassoEyeLook.MostLayers ) break;
				var layer = item as System.Text.Json.Nodes.JsonObject;
				if ( layer is null ) continue;
				var read = new PicassoEyeLayer();
				read.Shape = Field( layer, "Shape" );
				read.Count = (int)Number( layer, "Count", 1f );
				read.Radius = Number( layer, "Radius", 0f );
				read.Angle = Number( layer, "Angle", 0f );
				read.Size = Number( layer, "Size", 0.2f );
				read.Thickness = Number( layer, "Thickness", 0f );
				read.Turn = Number( layer, "Turn", 0f );
				read.Bend = Number( layer, "Bend", 0f );
				read.Detail = Number( layer, "Detail", 0f );
				read.Colour = Field( layer, "Colour" );
				read.Spin = Number( layer, "Spin", 0f );
				read.Pulse = Number( layer, "Pulse", 0f );
				read.PulseRate = Number( layer, "PulseRate", 1f );
				read.Hue = Number( layer, "Hue", 0f );
				read.MorphShape = Field( layer, "MorphShape" );
				read.Morph = Number( layer, "Morph", 0f );
				read.Mirror = Field( layer, "Mirror" ).ToLowerInvariant() == "true";
				read.Colour2 = Field( layer, "Colour2" );
				read.Colour3 = Field( layer, "Colour3" );
				read.Along = Field( layer, "Along" );
				read.OutlineEach = Field( layer, "OutlineEach" ).ToLowerInvariant() == "true";
				read.Points = Field( layer, "Points" );
				look.Layers.Add( read );
			}
		}
		// Kept within limits: colours only "#rrggbb", numbers clamped, shapes known
		return look.Clean();
	}

	// A JSON field as text ("" when missing)
	static string Field( System.Text.Json.Nodes.JsonObject node, string name )
	{
		var value = node[name];
		return value is null ? "" : value.ToString();
	}

	// A JSON field as a number, or <paramref name="fallback"/> when missing or not a number
	static float Number( System.Text.Json.Nodes.JsonObject node, string name, float fallback )
	{
		var field = node[name];
		if ( field is null ) return fallback;
		var value = fallback;
		try
		{
			value = (float)field.GetValue<double>();
		}
		catch ( Exception )
		{
			return fallback;
		}
		return float.IsFinite( value ) ? value : fallback;
	}

	// A colour kept only as "#rrggbb", lower case; "" for anything else
	static string Hex( string text ) => PicassoEyes.Rgb( text ) is null ? "" : "#" + text.TrimStart( '#' ).ToLowerInvariant();
}
