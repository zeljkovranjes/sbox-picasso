/// <summary>
/// A small pixel picture a script writes as rows of text (<c>Pixels( "..1..", ".111.", "11111" )</c>): each character
/// is one pixel, <c>.</c> or a space clear and <c>0</c> to <c>9</c>, <c>a</c> to <c>f</c> one of the 16 colours of
/// <see cref="Palette"/>; anything else is clear. At most <see cref="MostSide"/> pixels a side. Set as a sprite
/// layer's <c>Picture</c>; the scene keeps one texture per different picture (<see cref="Key"/>), made a few at a time.
/// </summary>
public sealed class PicassoFxPixels
{
	public const int MostSide = PicassoFxCaps.PixelsMostSide;
	public const int Colours = 16;

	/// <summary>Pixels across and down.</summary>
	public int Width { get; private set; }
	public int Height { get; private set; }

	/// <summary>Each pixel's colour, row by row from the top: -1 clear, else 0 to 15.</summary>
	public int[] Cells { get; private set; } = new int[0];

	/// <summary>What the picture is (its size and pixels): the same for the same picture everywhere.</summary>
	public string Key { get; private set; } = "";

	/// <summary>Reads <paramref name="rows"/>; false when nothing is left (no rows, or none with a pixel).</summary>
	public bool Read( List<string> rows )
	{
		var height = Math.Min( rows.Count, MostSide );
		var width = 0;
		for ( int y = 0; y < height; y++ ) width = Math.Max( width, Math.Min( (rows[y] ?? "").Length, MostSide ) );
		if ( width == 0 || height == 0 ) return false;
		int[] cells = new int[width * height];
		char[] marks = new char[width * height];
		string digits = "0123456789abcdef";
		bool any = false;
		for ( int y = 0; y < height; y++ )
		{
			string row = rows[y] ?? "";
			for ( int x = 0; x < width; x++ )
			{
				int colour = x < row.Length ? ColourOf( row[x] ) : -1;
				cells[y * width + x] = colour;
				if ( colour >= 0 ) any = true;
				marks[y * width + x] = colour < 0 ? '.' : digits[colour];
			}
		}
		if ( !any ) return false;
		Width = width;
		Height = height;
		Cells = cells;
		Key = width + "x" + height + ":" + new string( marks );
		return true;
	}

	/// <summary>A flipbook's frames in order (<c>Pixels.Frames( a, b, ... )</c>), null for one picture; the flipbook itself reads as its first frame.</summary>
	public List<PicassoFxPixels> Frames { get; private set; }

	/// <summary>How many frames it has (1 for one picture).</summary>
	public int FrameCount => Frames is null || Frames.Count == 0 ? 1 : Frames.Count;

	/// <summary>Frame <paramref name="index"/> (going round past the last); itself for one picture.</summary>
	public PicassoFxPixels Frame( int index ) => Frames is null || Frames.Count == 0 ? this : Frames[((index % Frames.Count) + Frames.Count) % Frames.Count];

	/// <summary>Makes this a flipbook of <paramref name="frames"/> (one picture each, at least one): it reads as the first.</summary>
	public void TakeFrames( List<PicassoFxPixels> frames )
	{
		var first = frames[0];
		Width = first.Width;
		Height = first.Height;
		Cells = first.Cells;
		Key = first.Key;
		Frames = frames;
	}

	/// <summary>The colour a character stands for, -1 clear.</summary>
	public static int ColourOf( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}

	/// <summary>Colour <paramref name="index"/> of the 16 (0 black, 1 navy, 2 plum, 3 green, 4 brown, 5 slate, 6 silver, 7 white, 8 red, 9 orange, a yellow, b lime, c sky, d lavender, e pink, f peach).</summary>
	public static Color Palette( int index )
	{
		switch ( index )
		{
			case 0: return new Color( 0f, 0f, 0f, 1f );
			case 1: return new Color( 0.114f, 0.169f, 0.325f, 1f );
			case 2: return new Color( 0.494f, 0.145f, 0.325f, 1f );
			case 3: return new Color( 0f, 0.529f, 0.318f, 1f );
			case 4: return new Color( 0.671f, 0.322f, 0.212f, 1f );
			case 5: return new Color( 0.373f, 0.341f, 0.310f, 1f );
			case 6: return new Color( 0.761f, 0.765f, 0.780f, 1f );
			case 7: return new Color( 1f, 0.945f, 0.910f, 1f );
			case 8: return new Color( 1f, 0f, 0.302f, 1f );
			case 9: return new Color( 1f, 0.639f, 0f, 1f );
			case 10: return new Color( 1f, 0.925f, 0.153f, 1f );
			case 11: return new Color( 0f, 0.894f, 0.212f, 1f );
			case 12: return new Color( 0.161f, 0.678f, 1f, 1f );
			case 13: return new Color( 0.514f, 0.463f, 0.612f, 1f );
			case 14: return new Color( 1f, 0.467f, 0.659f, 1f );
			case 15: return new Color( 1f, 0.8f, 0.667f, 1f );
		}
		return new Color( 0f, 0f, 0f, 0f );
	}
}
