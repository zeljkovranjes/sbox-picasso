/// <summary>
/// The decals an effect can leave on the world (<c>Decal( Decal.Scorch, ... )</c>, <c>layer.DecalOnHit = "frost"</c>):
/// only these built-in kinds, each drawn from Picasso's own texture. A name from a script (or from another player's
/// script) that isn't one of them is refused: no path is ever loaded from what a script says.
/// </summary>
public sealed class PicassoFxDecalKinds
{
	public const int Scorch = 0;
	public const int Footprint = 1;
	public const int Paint = 2;
	public const int Frost = 3;
	public const int Crack = 4;
	public const int Splat = 5;

	/// <summary>The choice names (<c>Decal.Scorch</c>, ...), in value order.</summary>
	public static List<string> Names() => new List<string> { "Scorch", "Footprint", "Paint", "Frost", "Crack", "Splat" };

	public const int Count = 6;

	/// <summary>The kind a script's text names ("scorch", "Paint splat", any case, spaces ignored), or -1.</summary>
	public static int Find( string name )
	{
		if ( name is null ) return -1;
		var key = name.Replace( " ", "" ).Replace( "-", "" ).Replace( "_", "" ).ToLowerInvariant();
		switch ( key )
		{
			case "scorch": case "burn": return Scorch;
			case "footprint": case "foot": case "step": return Footprint;
			case "paint": case "paintsplat": return Paint;
			case "frost": case "ice": return Frost;
			case "crack": return Crack;
			case "splat": case "splash": return Splat;
		}
		return -1;
	}

	/// <summary>The built-in texture a kind is drawn with (Picasso's own, under textures/fx/).</summary>
	public static string TextureOf( int kind )
	{
		switch ( kind )
		{
			case Footprint: return "textures/fx/fx_decal_footprint.png";
			case Paint: return "textures/fx/fx_decal_paint.png";
			case Frost: return "textures/fx/fx_decal_frost.png";
			case Crack: return "textures/fx/fx_decal_crack.png";
			case Splat: return "textures/fx/fx_decal_splat.png";
		}
		return "textures/fx/fx_decal_scorch.png";
	}
}
