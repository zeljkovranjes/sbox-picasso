/// <summary>
/// Ready-made finishes for the finish editor (<see cref="PicassoFinishPanel"/>): each a name, one line on it, a colour
/// for its chip and its whole finish code, read like any finish (<see cref="PicassoItemFinishSource"/>). Engine-free.
/// </summary>
public static class PicassoFinishPresets
{
	/// <summary>Every preset's name, in the order shown.</summary>
	public static List<string> Names()
	{
		return new List<string>
		{
			"Pearl", "Oil slick", "Beetle shell", "Holo foil", "Prism", "Carbon fibre", "Brushed steel", "Gold inlay",
			"Lava", "Plasma veins", "Energy shield", "Ghost smoke", "Galaxy", "Candy stripes", "Dragon scales", "Arcade"
		};
	}

	/// <summary>One line on the preset.</summary>
	public static string Summary( string name )
	{
		switch ( name )
		{
			case "Pearl": return "Soft white with a faint rainbow sheen.";
			case "Oil slick": return "Dark metal flowing with rainbow colours.";
			case "Beetle shell": return "Green and violet that shift as it turns.";
			case "Holo foil": return "Silver foil that flashes every colour and sparkles.";
			case "Prism": return "Glossy white with rainbow bands sliding over it.";
			case "Carbon fibre": return "Woven black carbon under clear lacquer.";
			case "Brushed steel": return "Machined steel with fine brushed lines.";
			case "Gold inlay": return "Dark lacquer with a polished gold honeycomb.";
			case "Lava": return "Black rock with fire burning through its cracks.";
			case "Plasma veins": return "Dark metal with glowing veins that breathe.";
			case "Energy shield": return "A glowing honeycomb that slides across.";
			case "Ghost smoke": return "Pale smoke rolling over dark glass.";
			case "Galaxy": return "Deep space with drifting starry clouds.";
			case "Candy stripes": return "Glossy stripes that slide along.";
			case "Dragon scales": return "Iridescent green scales.";
			case "Arcade": return "Dots cycling through every colour.";
		}
		return "";
	}

	/// <summary>The chip's colour ("#rrggbb").</summary>
	public static string Swatch( string name )
	{
		var finish = Make( name );
		return finish is null ? "#ffffff" : finish.Colour;
	}

	/// <summary>The preset's finish code; "" for an unknown name.</summary>
	public static string Code( string name )
	{
		switch ( name )
		{
			case "Pearl":
				return Base( "Shiny", "#f2ede4", 0.1f, 0.3f, 0f ) + "Finish.Iridescence = 0.35;\nFinish.Film = 0.2;\n";
			case "Oil slick":
				return Base( "Shiny", "#1c1e24", 1f, 0.2f, 0f ) + "Finish.Iridescence = 1;\nFinish.Film = 0.55;\n";
			case "Beetle shell":
				return Base( "Shiny", "#1d5a2c", 0.8f, 0.25f, 0f ) + "Finish.Iridescence = 0.8;\nFinish.Film = 0.8;\n";
			case "Holo foil":
				return Base( "Shiny", "#c9ccd2", 1f, 0.15f, 0f ) + "Finish.Holographic = 1;\n";
			case "Prism":
				return Base( "Plain", "#f4f4f6", 0f, 0.2f, 0f ) + "Finish.Holographic = 0.6;\nFinish.Iridescence = 0.3;\nFinish.Film = 0.4;\n";
			case "Carbon fibre":
				return Base( "Shiny", "#141516", 0.2f, 0.25f, 0f ) + Layer( "Carbon", "#2c2f33", 1f, 6f, "Paint" );
			case "Brushed steel":
				return Base( "Shiny", "#9a9ea4", 1f, 0.35f, 0f ) + Layer( "Brushed", "#c8ccd2", 0.8f, 2f, "Paint" );
			case "Gold inlay":
				return Base( "Shiny", "#101114", 0.1f, 0.2f, 0f ) + Layer( "Hex", "#ffc24a", 1f, 2f, "Inlay" );
			case "Lava":
				return Base( "Plain", "#1a1210", 0f, 0.8f, 0f ) + Layer( "Cells", "#ff5a10", 1f, 2f, "Glow" ) + Motion( "Pulse", 0.4f );
			case "Plasma veins":
				return Base( "Shiny", "#14121e", 0.9f, 0.3f, 0f ) + Layer( "Veins", "#a040ff", 1f, 2f, "Glow" ) + Motion( "Pulse", 0.6f );
			case "Energy shield":
				return Base( "Shiny", "#0c1a24", 0.6f, 0.3f, 0f ) + Layer( "Hex", "#30d8ff", 1f, 3f, "Glow" ) + Motion( "Scroll", 0.3f ) + "Finish.Direction = 90;\n";
			case "Ghost smoke":
				return Base( "Shiny", "#101418", 0.3f, 0.15f, 0f ) + Layer( "Smoke", "#c8d8e8", 0.9f, 1f, "Glow" ) + Motion( "Flipbook", 0.5f );
			case "Galaxy":
				return Base( "Shiny", "#0a0818", 0.4f, 0.3f, 0f ) + "Finish.Holographic = 0.3;\n" + Layer( "Noise", "#3a1aa0", 0.45f, 1.5f, "Glow" ) + Motion( "Scroll", 0.05f );
			case "Candy stripes":
				return Base( "Plain", "#ffffff", 0f, 0.2f, 0f ) + Layer( "Stripes", "#ff3060", 1f, 2f, "Paint" ) + Motion( "Scroll", 0.25f );
			case "Dragon scales":
				return Base( "Shiny", "#123a1c", 0.7f, 0.3f, 0f ) + "Finish.Iridescence = 0.7;\nFinish.Film = 0.75;\n" + Layer( "Scales", "#2a7a3a", 1f, 3f, "Paint" );
			case "Arcade":
				return Base( "Plain", "#101018", 0f, 0.4f, 0f ) + Layer( "Dots", "#ff2080", 1f, 4f, "Glow" ) + Motion( "Cycle", 0.5f );
		}
		return "";
	}

	/// <summary>A new finish made from the preset (named as it); null for an unknown name.</summary>
	public static PicassoItemFinish Make( string name )
	{
		var code = Code( name );
		if ( code == "" ) return null;
		var finish = PicassoFinishCode.Parse( code );
		if ( finish is not null ) finish.Name = name;
		return finish;
	}

	/// <summary>The preset <paramref name="finish"/> looks like ("" when none): what the editor marks as picked.</summary>
	public static string NameOf( PicassoItemFinish finish )
	{
		if ( finish is null ) return "";
		var key = finish.Key();
		foreach ( var name in Names() )
		{
			var made = Make( name );
			if ( made is not null && made.Key() == key ) return name;
		}
		return "";
	}

	static string Base( string basis, string colour, float metalness, float roughness, float glow )
	{
		var code = new PicassoItemCode();
		var text = "Finish.Base = " + code.Quote( basis ) + ";\nFinish.Color = " + code.WriteColour( colour ) + ";\n";
		text += "Finish.Metalness = " + code.Write( metalness ) + ";\nFinish.Roughness = " + code.Write( roughness ) + ";\n";
		if ( glow > 0f ) text += "Finish.Glow = " + code.Write( glow ) + ";\n";
		return text;
	}

	static string Layer( string layer, string colour, float amount, float scale, string mode )
	{
		var code = new PicassoItemCode();
		return "Finish.Layer = " + code.Quote( layer ) + ";\nFinish.LayerColor = " + code.WriteColour( colour ) + ";\nFinish.LayerAmount = "
			+ code.Write( amount ) + ";\nFinish.LayerScale = " + code.Write( scale ) + ";\nFinish.LayerMode = " + code.Quote( mode ) + ";\n";
	}

	static string Motion( string motion, float speed )
	{
		var code = new PicassoItemCode();
		return "Finish.Motion = " + code.Quote( motion ) + ";\nFinish.Speed = " + code.Write( speed ) + ";\n";
	}
}
