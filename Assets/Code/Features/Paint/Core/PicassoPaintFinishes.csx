/// <summary>
/// The finishes a painted stroke can take after it is painted (its right-click menu): Matte (plain paint, ""), Satin,
/// Gloss, Metal, Chrome and Glow. Each sets the surface under the stroke's texels through the canvas's material
/// channels (<see cref="PicassoPaintRaster.Channels"/>): roughness, metalness and light given off, each 0 to 255.
/// Engine-free.
/// </summary>
public static class PicassoPaintFinishes
{
	/// <summary>How many finishes there are.</summary>
	public const int Count = 6;

	/// <summary>The titles, quoted and joined for messages: Matte", "Satin", … "Glow.</summary>
	public const string TitleList = "Matte\", \"Satin\", \"Gloss\", \"Metal\", \"Chrome\", \"Glow";

	/// <summary>The finish at <paramref name="i"/>, in menu order; the first ("") is plain matte paint.</summary>
	public static string NameAt( int i )
	{
		switch ( i )
		{
			case 1: return "Satin";
			case 2: return "Gloss";
			case 3: return "Metal";
			case 4: return "Chrome";
			case 5: return "Glow";
		}
		return "";
	}

	/// <summary>How the finish at <paramref name="i"/> reads in menus.</summary>
	public static string TitleAt( int i )
	{
		switch ( i )
		{
			case 1: return "Satin";
			case 2: return "Gloss";
			case 3: return "Metal";
			case 4: return "Chrome";
			case 5: return "Glow";
		}
		return "Matte";
	}

	// Roughness, metalness and glow per finish, 0 to 255
	static int RoughAt( int i )
	{
		switch ( i )
		{
			case 1: return 150;
			case 2: return 40;
			case 3: return 90;
			case 4: return 15;
			case 5: return 200;
		}
		return 255;
	}

	static int MetalAt( int i )
	{
		switch ( i )
		{
			case 3: return 255;
			case 4: return 255;
		}
		return 0;
	}

	static int GlowAt( int i ) => i == 5 ? 255 : 0;

	/// <summary>The finish's place in menu order (any case, its title too); 0 (matte) when unknown.</summary>
	public static int IndexOf( string name )
	{
		var wanted = (name ?? "").Trim().ToLowerInvariant();
		for ( int i = 0; i < Count; i++ )
			if ( NameAt( i ).ToLowerInvariant() == wanted || TitleAt( i ).ToLowerInvariant() == wanted ) return i;
		return 0;
	}

	/// <summary>Whether <paramref name="name"/> is a stroke finish ("" and "Matte" are).</summary>
	public static bool Known( string name )
	{
		var wanted = (name ?? "").Trim().ToLowerInvariant();
		for ( int i = 0; i < Count; i++ )
			if ( NameAt( i ).ToLowerInvariant() == wanted || TitleAt( i ).ToLowerInvariant() == wanted ) return true;
		return false;
	}

	/// <summary>The finish's name as kept ("" for matte).</summary>
	public static string Canonical( string name ) => NameAt( IndexOf( name ) );

	/// <summary>The finish's title ("Matte" for "").</summary>
	public static string Title( string name ) => TitleAt( IndexOf( name ) );

	/// <summary>Whether it changes the surface (anything but matte): a canvas then keeps material channels.</summary>
	public static bool Special( string name ) => IndexOf( name ) != 0;

	public static int Rough( string name ) => RoughAt( IndexOf( name ) );
	public static int Metal( string name ) => MetalAt( IndexOf( name ) );
	public static int Glow( string name ) => GlowAt( IndexOf( name ) );
}
