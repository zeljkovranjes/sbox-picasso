/// <summary>
/// The finish code of <see cref="PicassoFinishExtras"/>, read and written beside the base fields by
/// <see cref="PicassoItemFinishSource"/>:
/// <code>
/// Finish.Iridescence = 0.6;               // 0 to 1: colours shift with the angle
/// Finish.Film = 0.3;                      // 0 to 1: which colours
/// Finish.Holographic = 0.5;               // 0 to 1: a rainbow foil that sparkles
/// Finish.Layer = "Carbon";                // None, Noise, Cells, Veins, Strands, Fire, Smoke, Carbon, Brushed, Hex, Stripes, Dots, Scales
/// Finish.LayerColor = Color.Parse( "#20e0ff" );
/// Finish.LayerAmount = 1;                 // 0 to 1
/// Finish.LayerScale = 4;                  // repeats, 0.25 to 32
/// Finish.LayerMode = "Glow";              // Paint, Glow or Inlay
/// Finish.Motion = "Scroll";               // Still, Scroll, Pulse, Flipbook or Cycle
/// Finish.Speed = 1;                       // 0 to 4
/// Finish.Direction = 90;                  // degrees, for Scroll
/// </code>
/// Also <see cref="Safe"/>: a whole finish's code made safe to keep and show from anyone (a prop's finish). Engine-free.
/// </summary>
public static class PicassoFinishCode
{
	/// <summary>The longest finish code a prop keeps (a full finish is about 600 characters).</summary>
	public const int MaxLength = 1200;

	/// <summary>Whether <paramref name="field"/> is one of these (after <c>Finish.</c>).</summary>
	public static bool Reads( string field )
	{
		switch ( field )
		{
			case "Iridescence":
			case "Film":
			case "Holographic":
			case "Layer":
			case "LayerColor":
			case "LayerColour":
			case "LayerAmount":
			case "LayerScale":
			case "LayerMode":
			case "Motion":
			case "Speed":
			case "Direction":
				return true;
		}
		return false;
	}

	/// <summary>Sets one field of <paramref name="extras"/> from <paramref name="statement"/>; a bad value is reported on <paramref name="code"/>.</summary>
	public static void Read( PicassoFinishExtras extras, PicassoItemCodeStatement statement, PicassoItemCode code )
	{
		var field = statement.Field;
		var line = statement.Line;
		if ( field == "Layer" || field == "LayerMode" || field == "Motion" )
		{
			var text = code.Text( statement.Value );
			if ( field == "Layer" )
			{
				var layer = PicassoFinishLayers.Find( text );
				if ( text is null || layer < 0 ) code.Fail( line, "Layer is one of: None, " + LayerList() );
				else extras.Layer = layer;
			}
			else if ( field == "LayerMode" )
			{
				var mode = PicassoFinishNames.FindMode( text );
				if ( text is null || mode < 0 ) code.Fail( line, "LayerMode is \"Paint\", \"Glow\" or \"Inlay\"" );
				else extras.LayerMode = mode;
			}
			else
			{
				var motion = PicassoFinishNames.FindMotion( text );
				if ( text is null || motion < 0 ) code.Fail( line, "Motion is \"Still\", \"Scroll\", \"Pulse\", \"Flipbook\" or \"Cycle\"" );
				else extras.Motion = motion;
			}
			return;
		}

		if ( field == "LayerColor" || field == "LayerColour" )
		{
			var colour = code.Colour( statement.Value );
			if ( colour is null ) code.Fail( line, "LayerColor takes a colour, like Color.Parse( \"#20e0ff\" )" );
			else extras.LayerColour = colour;
			return;
		}

		var number = code.Number( statement.Value );
		if ( float.IsNaN( number ) )
		{
			code.Fail( line, field + " takes a number" );
			return;
		}
		if ( field == "Iridescence" ) extras.Iridescence = number;
		else if ( field == "Film" ) extras.Film = number;
		else if ( field == "Holographic" ) extras.Holographic = number;
		else if ( field == "LayerAmount" ) extras.LayerAmount = number;
		else if ( field == "LayerScale" ) extras.LayerScale = number;
		else if ( field == "Speed" ) extras.Speed = number;
		else if ( field == "Direction" ) extras.Direction = number;
		extras.Clamp();
	}

	/// <summary>The code lines for what <paramref name="extras"/> sets ("" when nothing extra).</summary>
	public static string Write( PicassoFinishExtras extras, PicassoItemCode code )
	{
		if ( extras is null || !extras.Active ) return "";
		var text = "";
		if ( extras.Iridescence > 0f )
		{
			text += "Finish.Iridescence = " + code.Write( extras.Iridescence ) + ";\n";
			text += "Finish.Film = " + code.Write( extras.Film ) + ";\n";
		}
		if ( extras.Holographic > 0f ) text += "Finish.Holographic = " + code.Write( extras.Holographic ) + ";\n";
		if ( extras.Layer > PicassoFinishLayers.None )
		{
			text += "Finish.Layer = " + code.Quote( PicassoFinishLayers.Name( extras.Layer ) ) + ";\n";
			text += "Finish.LayerColor = " + code.WriteColour( extras.LayerColour ) + ";\n";
			text += "Finish.LayerAmount = " + code.Write( extras.LayerAmount ) + ";\n";
			text += "Finish.LayerScale = " + code.Write( extras.LayerScale ) + ";\n";
			text += "Finish.LayerMode = " + code.Quote( PicassoFinishNames.Mode( extras.LayerMode ) ) + ";\n";
		}
		if ( extras.Motion != PicassoFinishNames.Still )
		{
			text += "Finish.Motion = " + code.Quote( PicassoFinishNames.Motion( extras.Motion ) ) + ";\n";
			text += "Finish.Speed = " + code.Write( extras.Speed ) + ";\n";
			if ( extras.Motion == PicassoFinishNames.Scroll ) text += "Finish.Direction = " + code.Write( extras.Direction ) + ";\n";
		}
		return text;
	}

	/// <summary>
	/// <paramref name="source"/> as a finish anyone may show: "" when it is empty, too long (<see cref="MaxLength"/>) or
	/// doesn't read as a finish, otherwise the finish written out again (so only known names and clamped numbers remain).
	/// </summary>
	public static string Safe( string source )
	{
		if ( string.IsNullOrWhiteSpace( source ) || source.Length > MaxLength ) return "";
		var finish = Parse( source );
		return finish is null ? "" : new PicassoItemFinishSource().Write( finish );
	}

	/// <summary>The finish <paramref name="source"/> reads as; null when it has mistakes or is too long.</summary>
	public static PicassoItemFinish Parse( string source )
	{
		if ( string.IsNullOrWhiteSpace( source ) || source.Length > MaxLength ) return null;
		var reader = new PicassoItemFinishSource();
		var finish = new PicassoItemFinish();
		reader.Read( finish, source );
		return reader.Errors.Count > 0 ? null : finish;
	}

	static string LayerList()
	{
		var names = "";
		for ( int i = 1; i < PicassoFinishLayers.Count; i++ ) names += (i > 1 ? ", " : "") + PicassoFinishLayers.Name( i );
		return names;
	}
}
