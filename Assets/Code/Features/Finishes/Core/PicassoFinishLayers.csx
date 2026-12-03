/// <summary>
/// The layers a finish can lay over its colour (<c>Finish.Layer = "Carbon";</c>), the <c>g_flFinishLayer</c> numbers of
/// <c>shaders/picasso/picasso_finish.shader</c> (its header lists the same). Textured ones read Picasso's own Houdini
/// textures bound in <c>materials/picasso_finish.vmat</c>; the rest are drawn by the shader. Nothing here names a path, so
/// a finish from another player can only pick from this list. Engine-free.
/// </summary>
public static class PicassoFinishLayers
{
	public const int None = 0;
	public const int Noise = 1;
	public const int Cells = 2;
	public const int Veins = 3;
	public const int Strands = 4;
	public const int Fire = 5;
	public const int Smoke = 6;
	public const int Carbon = 7;
	public const int Brushed = 8;
	public const int Hex = 9;
	public const int Stripes = 10;
	public const int Dots = 11;
	public const int Scales = 12;
	public const int Count = 13;

	/// <summary>The name code and the editor use ("Carbon"); "" for none.</summary>
	public static string Name( int id )
	{
		switch ( id )
		{
			case 1: return "Noise";
			case 2: return "Cells";
			case 3: return "Veins";
			case 4: return "Strands";
			case 5: return "Fire";
			case 6: return "Smoke";
			case 7: return "Carbon";
			case 8: return "Brushed";
			case 9: return "Hex";
			case 10: return "Stripes";
			case 11: return "Dots";
			case 12: return "Scales";
		}
		return "";
	}

	/// <summary>One line on what it looks like.</summary>
	public static string Summary( int id )
	{
		switch ( id )
		{
			case 1: return "Soft cloudy noise, like stone or camouflage.";
			case 2: return "Cracked cells, like dry earth or reptile skin.";
			case 3: return "Fine branching veins, like marble or lightning.";
			case 4: return "Long flowing fibres.";
			case 5: return "A burning flame that plays over the surface.";
			case 6: return "Rolling smoke that plays over the surface.";
			case 7: return "Woven carbon fibre.";
			case 8: return "Fine brushed lines, like machined steel.";
			case 9: return "A honeycomb of thin lines, like an energy shield.";
			case 10: return "Diagonal stripes.";
			case 11: return "A grid of round dots.";
			case 12: return "Overlapping scales.";
		}
		return "No layer: the colour alone.";
	}

	/// <summary>Whether it is a flipbook (frames the Flipbook motion plays).</summary>
	public static bool IsFlipbook( int id ) => id == Fire || id == Smoke;

	/// <summary>Whether the layer brings its own colours (Fire): its layer colour tints it instead of painting it.</summary>
	public static bool HasOwnColours( int id ) => id == Fire;

	/// <summary>The layer a name means, any case; 0 (none) for "" or "None"; -1 for an unknown name.</summary>
	public static int Find( string name )
	{
		var key = PicassoFinishNames.Key( name );
		if ( key == "" || key == "none" ) return None;
		for ( int i = 1; i < Count; i++ )
		{
			if ( PicassoFinishNames.Key( Name( i ) ) == key ) return i;
		}
		return -1;
	}
}
