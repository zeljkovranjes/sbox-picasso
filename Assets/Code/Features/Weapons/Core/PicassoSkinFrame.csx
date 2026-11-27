/// <summary>
/// One run of a skin motion (see <see cref="PicassoSkinAnimator"/>): what it is given (the time, which band of how many
/// along the item, how far along, the palette) and what it gives back (a colour painted over the item and how much of
/// it covers, a glow from within, a sheen, a shade the item's own colour is multiplied by). The same outputs the Player
/// Model Selector's skin scripts set, so a script VM can fill them later (see <see cref="PicassoSkinScript"/>). Reused
/// run after run: nothing here allocates.
/// </summary>
public sealed class PicassoSkinFrame
{
	public const int MaxPalette = 8;

	// ---- Inputs

	/// <summary>Milliseconds into the motion at its speed (the clan tags count whole milliseconds).</summary>
	public long Time { get; set; }

	/// <summary>Seconds into the motion at its speed.</summary>
	public double Seconds { get; set; }

	/// <summary>Which band along the item this run colours, 0 to <see cref="Bands"/> - 1.</summary>
	public int Band { get; set; }
	public int Bands { get; set; } = 1;

	/// <summary>How far along the item, back (0) to front (1).</summary>
	public double Along { get; set; } = 0.5;

	/// <summary>The palette, 0 to 1 per channel (<see cref="PaletteCount"/> of them).</summary>
	public float[] PaletteR { get; set; } = new float[MaxPalette];
	public float[] PaletteG { get; set; } = new float[MaxPalette];
	public float[] PaletteB { get; set; } = new float[MaxPalette];
	public int PaletteCount { get; set; }

	// ---- Outputs

	/// <summary>The colour painted over the item, and how much of the item's own it covers (0 none, 1 all).</summary>
	public float ColourR { get; set; } = 1f;
	public float ColourG { get; set; } = 1f;
	public float ColourB { get; set; } = 1f;
	public float Cover { get; set; }

	/// <summary>Light from within, 0 up.</summary>
	public float GlowR { get; set; }
	public float GlowG { get; set; }
	public float GlowB { get; set; }

	/// <summary>A sheen polishing the item, 0 to 1.</summary>
	public float Sheen { get; set; }

	/// <summary>What the item's own colour is multiplied by.</summary>
	public float ShadeR { get; set; } = 1f;
	public float ShadeG { get; set; } = 1f;
	public float ShadeB { get; set; } = 1f;

	/// <summary>Puts every output back to still: no paint, no glow, no sheen, its own shade.</summary>
	public void Still()
	{
		ColourR = 1f;
		ColourG = 1f;
		ColourB = 1f;
		Cover = 0f;
		GlowR = 0f;
		GlowG = 0f;
		GlowB = 0f;
		Sheen = 0f;
		ShadeR = 1f;
		ShadeG = 1f;
		ShadeB = 1f;
	}

	/// <summary>Sets the palette from "#rrggbb" colours (at most <see cref="MaxPalette"/>).</summary>
	public void SetPalette( List<string> colours, PicassoItemCode code )
	{
		PaletteCount = 0;
		foreach ( var colour in colours )
		{
			if ( PaletteCount >= MaxPalette ) break;
			PaletteR[PaletteCount] = code.Channel( colour, 0 );
			PaletteG[PaletteCount] = code.Channel( colour, 1 );
			PaletteB[PaletteCount] = code.Channel( colour, 2 );
			PaletteCount++;
		}
	}
}
