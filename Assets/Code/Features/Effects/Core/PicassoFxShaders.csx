/// <summary>
/// The shaders a sprite or trail layer can be drawn with (<c>layer.Shader</c>): Default, the engine's own particle
/// sprite (what effects always used, and what a script that never names a shader gets), and Picasso's fifteen stock
/// particle shaders (<c>Assets/shaders/fx</c>, their textures authored in Houdini; Billow, Blaze, Plasma, Electric and
/// Aurora are the high quality ones). Ids are the <c>Shader.*</c> choice values; names are what scripts write
/// (<c>Shader.LitSmoke</c>, or a text such as "lit smoke"), short names what the Effects page shows. A player who
/// asks for high quality effects sees LitSmoke as Billow, Fire as Blaze and Ribbon as Aurora (<see cref="Upgraded"/>),
/// on their own machine only. Engine-free.
/// </summary>
public sealed class PicassoFxShaders
{
	public const int Default = 0;
	public const int Soft = 1;
	public const int LitSmoke = 2;
	public const int Dissolve = 3;
	public const int Sparks = 4;
	public const int Ribbon = 5;
	public const int Rim = 6;
	public const int Glitter = 7;
	public const int Fire = 8;
	public const int Heat = 9;
	public const int Flag = 10;
	public const int Billow = 11;
	public const int Blaze = 12;
	public const int Plasma = 13;
	public const int Electric = 14;
	public const int Aurora = 15;
	public const int Count = 16;

	/// <summary>How a shader's particles are built: camera-facing quads, a strip through the points, or a mesh each.</summary>
	public const int DrawQuads = 0;
	public const int DrawStrip = 1;
	public const int DrawMesh = 2;

	/// <summary>The choice name scripts write after <c>Shader.</c> ("LitSmoke").</summary>
	public static string Name( int id ) => Pick( id, "Default", "Soft", "LitSmoke", "Dissolve", "Sparks", "Ribbon", "Rim", "Glitter", "Fire", "Heat", "Flag",
		"Billow", "Blaze", "Plasma", "Electric", "Aurora" );

	/// <summary>The Effects page's short name ("Lit smoke").</summary>
	public static string ShortName( int id ) => Pick( id, "Default", "Soft", "Lit smoke", "Dissolve", "Sparks", "Ribbon", "Rim glow", "Glitter", "Fire", "Heat haze", "Flags",
		"Billow smoke", "Blaze", "Plasma", "Electric", "Aurora" );

	/// <summary>One line on what it looks like (the picker's tooltip and the reference).</summary>
	public static string Summary( int id ) => Pick( id,
		"The standard particle sprite, drawn with the layer's Picture.",
		"Soft puffs that fade where they meet walls and floors.",
		"Smoke lit by the scene's lights, blooming and thinning over its life.",
		"Solid puffs that burn away along noise with a glowing edge.",
		"Streaks stretched along their motion, cooling from white hot to red.",
		"A flowing band of light through the layer's points.",
		"Glowing orbs and bubbles, bright at the rim.",
		"Tiny facets that flash a star as they catch the light.",
		"A flame that plays smoothly over each particle's life.",
		"Invisible hot air that bends the picture behind it.",
		"Small cloth banners waving in the wind.",
		"Rolling smoke lit by the scene, its billows drifting and thinning as it ages.",
		"A bright flame coloured by its heat, white hot at its heart.",
		"A ball of swirling energy with a white-hot core.",
		"Arcs of electricity crackling across each particle.",
		"A band of northern lights: drifting curtains of light along the trail." );

	/// <summary>What its ShaderAmount (0..1) changes, for the reference.</summary>
	public static string AmountMeaning( int id ) => Pick( id,
		"nothing",
		"how far the soft edge reaches and breaks up",
		"how dense the smoke is",
		"how wide and bright the burning edge is",
		"how long the streaks stretch",
		"how fast the strands flow",
		"how thin and sharp the rim is",
		"how often the facets flash",
		"how many times the flame plays over a life",
		"how strongly it bends the picture",
		"how fast the banners wave",
		"how dense the smoke is",
		"how wild the flame is",
		"how fast it swirls and how sharp the tendrils are",
		"how often the arcs jump and how far they wander",
		"how fast the curtains drift" );

	/// <summary>Every choice name, in id order.</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < Count; i++ ) names.Add( Name( i ) );
		return names;
	}

	/// <summary>Whether it adds light by default (glows) rather than covering what is behind it (smoke); a Solid layer covers.</summary>
	public static bool Adds( int id ) => id != LitSmoke && id != Dissolve && id != Heat && id != Flag && id != Billow;

	/// <summary>How its particles are built (<see cref="DrawQuads"/>, <see cref="DrawStrip"/>, <see cref="DrawMesh"/>).</summary>
	public static int DrawOf( int id ) => id == Ribbon || id == Aurora ? DrawStrip : id == Flag ? DrawMesh : DrawQuads;

	/// <summary>
	/// The shader <paramref name="id"/> is drawn with for a player who asks for high quality effects: LitSmoke as Billow,
	/// Fire as Blaze, Ribbon as Aurora (each drawn and blended the same way as the one it stands in for); the rest as
	/// they are.
	/// </summary>
	public static int Upgraded( int id ) => id == LitSmoke ? Billow : id == Fire ? Blaze : id == Ribbon ? Aurora : id;

	static string Pick( int id, string a0, string a1, string a2, string a3, string a4, string a5, string a6, string a7, string a8, string a9, string a10,
		string a11, string a12, string a13, string a14, string a15 )
	{
		switch ( id )
		{
			case 1: return a1;
			case 2: return a2;
			case 3: return a3;
			case 4: return a4;
			case 5: return a5;
			case 6: return a6;
			case 7: return a7;
			case 8: return a8;
			case 9: return a9;
			case 10: return a10;
			case 11: return a11;
			case 12: return a12;
			case 13: return a13;
			case 14: return a14;
			case 15: return a15;
		}
		return a0;
	}

	/// <summary>The material a shader draws with ("" for Default, which the engine's sprite draws).</summary>
	public static string MaterialOf( int id ) => id <= Default || id >= Count ? "" : "materials/fx/picasso_fx_" + Name( id ).ToLowerInvariant() + ".vmat";

	/// <summary>The picker's preview picture of a shader.</summary>
	public static string PreviewOf( int id ) => "ui/fx/picasso_fx_" + Name( id ).ToLowerInvariant() + ".png";

	/// <summary>
	/// The id a text names: a choice name or a short name, any case, spaces, hyphens and underscores ignored
	/// ("lit smoke", "LitSmoke", "lit-smoke"; also "streaks", "flipbook", "distortion", "vat"); -1 when none does.
	/// </summary>
	public static int Find( string text )
	{
		var key = Key( text );
		if ( key == "" ) return -1;
		for ( int i = 0; i < Count; i++ )
		{
			if ( Key( Name( i ) ) == key || Key( ShortName( i ) ) == key ) return i;
		}

		if ( key == "standard" || key == "sprite" || key == "none" ) return Default;
		if ( key == "smoke" ) return LitSmoke;
		if ( key == "streaks" || key == "spark" || key == "sparkstreaks" ) return Sparks;
		if ( key == "trail" || key == "trails" || key == "ribbons" ) return Ribbon;
		if ( key == "fresnel" || key == "fresnelrim" || key == "rimglow" ) return Rim;
		if ( key == "twinkle" ) return Glitter;
		if ( key == "flipbook" || key == "flames" || key == "fireflipbook" ) return Fire;
		if ( key == "distortion" || key == "heatdistortion" || key == "haze" ) return Heat;
		if ( key == "vat" || key == "cloth" || key == "banner" || key == "banners" ) return Flag;
		if ( key == "smokehq" || key == "volumetricsmoke" || key == "billows" ) return Billow;
		if ( key == "flame" || key == "firehq" ) return Blaze;
		if ( key == "energy" || key == "orb" ) return Plasma;
		if ( key == "lightning" || key == "arc" || key == "arcs" || key == "electricity" ) return Electric;
		if ( key == "northernlights" ) return Aurora;
		return -1;
	}

	/// <summary>The words every name is compared by: lower case letters and digits only.</summary>
	static string Key( string text )
	{
		if ( text is null ) return "";
		var lower = text.ToLowerInvariant();
		var kept = new System.Text.StringBuilder();
		for ( int i = 0; i < lower.Length; i++ )
		{
			var c = lower[i];
			if ( char.IsLetterOrDigit( c ) ) kept.Append( c );
		}
		return kept.ToString();
	}
}
