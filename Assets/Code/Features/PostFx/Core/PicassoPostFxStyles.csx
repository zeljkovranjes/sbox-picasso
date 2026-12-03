/// <summary>
/// The picture styles a look can lay over the picture (<see cref="PicassoPostFxLook.Style"/>): the
/// <c>D_PICASSO_POSTFX_STYLE</c> combo of <c>Assets/shaders/postfx/picasso_postfx_style.shader</c>, whose header lists
/// the same ids. <see cref="None"/> draws no style pass at all. Each style has one size knob
/// (<see cref="PicassoPostFxLook.StyleSize"/>), named by <see cref="SizeLabel"/>. Engine-free.
/// </summary>
public static class PicassoPostFxStyles
{
	public const int None = 0;
	public const int Toon = 1;
	public const int OilPaint = 2;
	public const int Sketch = 3;
	public const int PixelArt = 4;
	public const int RetroTv = 5;
	public const int NightVision = 6;
	public const int Thermal = 7;
	public const int Glitch = 8;
	public const int Miniature = 9;
	public const int Noir = 10;
	public const int Dream = 11;
	public const int Count = 12;

	/// <summary>The style's name, as players read it ("Oil paint").</summary>
	public static string Name( int id )
	{
		switch ( id )
		{
			case Toon: return "Toon";
			case OilPaint: return "Oil paint";
			case Sketch: return "Sketch";
			case PixelArt: return "Pixel art";
			case RetroTv: return "Retro TV";
			case NightVision: return "Night vision";
			case Thermal: return "Thermal";
			case Glitch: return "Glitch";
			case Miniature: return "Miniature";
			case Noir: return "Noir";
			case Dream: return "Dream";
		}
		return "None";
	}

	/// <summary>One sentence on what it looks like (a tooltip or hint).</summary>
	public static string Summary( int id )
	{
		switch ( id )
		{
			case Toon: return "Light in flat bands with inked outlines, like a cartoon.";
			case OilPaint: return "Smooth brush strokes that keep the edges, like an oil painting.";
			case Sketch: return "Pencil outlines and hatching on warm paper.";
			case PixelArt: return "Big pixels and a few colours, dithered like an old game.";
			case RetroTv: return "Scanlines and a curved glass screen, like an old arcade monitor.";
			case NightVision: return "Light amplified into green phosphor, grainy and bright.";
			case Thermal: return "Brightness and warm colours shown as heat.";
			case Glitch: return "Slices that jump and colours that tear, like a broken signal.";
			case Miniature: return "Sharp in the middle, blurred above and below: the world looks tiny.";
			case Noir: return "Hard black and white; reds can stay in colour.";
			case Dream: return "Bright parts glow softly and colours turn pastel.";
		}
		return "No style: the picture as it is.";
	}

	/// <summary>What the style's size knob changes, as a slider label ("Brush size").</summary>
	public static string SizeLabel( int id )
	{
		switch ( id )
		{
			case Toon: return "Line weight";
			case OilPaint: return "Brush size";
			case Sketch: return "Pencil spacing";
			case PixelArt: return "Pixel size";
			case RetroTv: return "Scanline size";
			case NightVision: return "Goggles";
			case Thermal: return "Heat contrast";
			case Glitch: return "Slice height";
			case Miniature: return "Blur";
			case Noir: return "Reds kept";
			case Dream: return "Glow size";
		}
		return "Size";
	}

	/// <summary>Every style's name, in id order (a dropdown's items).</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < Count; i++ ) names.Add( Name( i ) );
		return names;
	}

	/// <summary>The style a name means, any case ("oil paint", "OilPaint"); -1 when none does.</summary>
	public static int Find( string text )
	{
		var key = PicassoPostFxLook.Key( text );
		if ( key == "" ) return -1;
		for ( int i = 0; i < Count; i++ )
		{
			if ( PicassoPostFxLook.Key( Name( i ) ) == key ) return i;
		}
		if ( key == "off" || key == "plain" ) return None;
		if ( key == "crt" || key == "tv" || key == "arcade" ) return RetroTv;
		if ( key == "kuwahara" || key == "paint" || key == "painting" ) return OilPaint;
		if ( key == "tiltshift" ) return Miniature;
		if ( key == "pixel" || key == "pixelate" ) return PixelArt;
		return -1;
	}
}
