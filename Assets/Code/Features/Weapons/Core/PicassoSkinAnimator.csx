/// <summary>
/// Moving colours for skins, the Player Model Selector's weapon skin motions (its <c>SkinMotions</c> presets, same
/// numbers), worked out on the CPU into a <see cref="PicassoSkinFrame"/> for whatever draws them (an item's part, a
/// character's skin):
/// - Rainbow: the colour wheel laid along the item, flowing forwards once round every four seconds;
/// - Rain, Cycl, Cyln: World at War's clan tag colourings in bands along the item (the palette scrolling a band every
///   100 ms; a colour wiping across the bands; a scanner eye sweeping back and forth);
/// - Pulse: brighter in the palette's first colour and back, once a second; Glow: lit from within, breathing;
/// - Shimmer: a sheen sweeping from back to front every two seconds; Palette: each colour in turn, fading into the next.
/// Engine-free and allocation-free once a frame's palette is set. A script of the player's own can take a motion's
/// place (<see cref="PicassoSkinScript"/>).
/// </summary>
public sealed class PicassoSkinAnimator
{
	public const float MaxSpeed = 10f;
	public const int MinBands = 2;
	public const int MaxBands = 32;
	public const int DefaultBands = 8;

	// The clan tags' colour table (^1..^5) and the scanner's two colours
	const string GamePalette = "#ff3333 #00ff00 #ffff00 #0000ff #00ffff";
	const string ScannerPalette = "#ff3333 #ffffff";
	const string White = "#ffffff";
	const long StepMs = 100;

	PicassoItemCode _code = new PicassoItemCode();
	List<string> _motions = new List<string> { "Rainbow", "Rain", "Cycl", "Cyln", "Pulse", "Glow", "Shimmer", "Palette" };
	List<string> _colours = new List<string>();

	/// <summary>Every motion's name, in the order offered.</summary>
	public List<string> Motions => _motions;

	public bool Has( string motion ) => _motions.Contains( motion );

	/// <summary>
	/// Whether <paramref name="motion"/> differs along the item (Rainbow, Rain, Cycl, Cyln, Shimmer: each band, or each
	/// place along it, its own colour), so whatever draws it must give each part its own band; Pulse, Glow and Palette
	/// colour the whole item alike.
	/// </summary>
	public static bool Banded( string motion ) => motion == "Rainbow" || motion == "Rain" || motion == "Cycl" || motion == "Cyln" || motion == "Shimmer";

	// A day in ticks (100 ns): the shared clock starts again at each UTC midnight
	const long TicksPerDay = 864000000000L;

	/// <summary>
	/// The seconds every machine agrees on for skin motions: the UTC time of day of <paramref name="utcTicks"/>
	/// (<c>DateTime.UtcNow.Ticks</c>), so your first-person model, your world model and other players' copies of it run a
	/// motion in step (clocks a few milliseconds apart), with no network traffic. <c>RealTime</c> counts from each game's
	/// start, so two machines were minutes apart.
	/// </summary>
	public static double SharedSeconds( long utcTicks ) => (utcTicks % TicksPerDay) / 10000000.0;

	/// <summary>The shared seconds (<see cref="SharedSeconds"/>) motions run at now: set once a frame by whoever ticks them.</summary>
	public double Clock { get; set; }

	/// <summary>
	/// The colours <paramref name="motion"/> goes through, given a skin's own <paramref name="palette"/> ("#rrggbb" each,
	/// spaces between; "" for none): its own, or the game's five; for Cyln the highlight and the rest (red and white);
	/// for Pulse, Glow and Shimmer only the first (white without one). Into <paramref name="frame"/>'s palette.
	/// </summary>
	public void SetPalette( string motion, string palette, PicassoSkinFrame frame )
	{
		_colours.Clear();
		foreach ( var word in (palette ?? "").Split( ' ' ) )
		{
			var hex = _code.Hex( word );
			if ( hex is not null && _colours.Count < PicassoSkinFrame.MaxPalette ) _colours.Add( hex );
		}

		var own = _colours.Count;
		if ( motion == "Cyln" && own < 2 ) Fill( ScannerPalette );
		else if ( motion == "Pulse" || motion == "Glow" || motion == "Shimmer" )
		{
			if ( own == 0 ) _colours.Add( White );
			while ( _colours.Count > 1 ) _colours.RemoveAt( _colours.Count - 1 );
		}
		else if ( own == 0 ) Fill( GamePalette );
		frame.SetPalette( _colours, _code );
	}

	void Fill( string colours )
	{
		_colours.Clear();
		foreach ( var word in colours.Split( ' ' ) ) _colours.Add( word );
	}

	/// <summary>
	/// Runs <paramref name="motion"/> (or <paramref name="script"/>, when it runs) for band <paramref name="band"/> of
	/// <paramref name="bands"/>, <paramref name="along"/> the item (0 back to 1 front), <paramref name="seconds"/> after the
	/// skin started showing at <paramref name="speed"/> (1 the clan tags' pace); the palette must be set
	/// (<see cref="SetPalette"/>). The outputs are left in <paramref name="frame"/>. No allocation.
	/// </summary>
	public void Run( string motion, PicassoSkinScript script, float speed, double seconds, int band, int bands, double along, PicassoSkinFrame frame )
	{
		var pace = Math.Clamp( speed <= 0f ? 1f : speed, 0f, MaxSpeed );
		var ms = (long)(seconds * 1000.0 * pace);
		frame.Time = ms;
		frame.Seconds = ms / 1000.0;
		frame.Bands = Math.Max( 1, bands );
		frame.Band = Math.Clamp( band, 0, frame.Bands - 1 );
		frame.Along = along;
		frame.Still();
		if ( frame.PaletteCount == 0 ) return;
		if ( script is not null && script.Run( frame ) ) return;
		Stock( motion, frame );
	}

	void Stock( string motion, PicassoSkinFrame f )
	{
		var n = f.PaletteCount;
		var time = f.Time;
		var t = f.Seconds;
		var i = f.Band;
		var count = f.Bands;

		if ( motion == "Rainbow" )
		{
			var hue = Frac( f.Along - time * 0.00025 ) * 6.0;
			var x = (float)(1.0 - Math.Abs( hue % 2.0 - 1.0 ));
			var sector = (int)hue;
			Paint( f, sector == 0 || sector == 5 ? 1f : sector == 1 ? x : sector == 4 ? x : 0f,
				sector == 1 || sector == 2 ? 1f : sector == 0 ? x : sector == 3 ? x : 0f,
				sector == 3 || sector == 4 ? 1f : sector == 2 ? x : sector == 5 ? x : 0f );
		}
		else if ( motion == "Rain" )
		{
			var step = (int)(time / StepMs % n);
			PaintFrom( f, (step + i) % n );
		}
		else if ( motion == "Cycl" )
		{
			var basis = (int)(time / (count * StepMs) % n);
			var position = (int)(time / StepMs % count);
			PaintFrom( f, i < position ? basis : (basis + n - 1) % n );
		}
		else if ( motion == "Cyln" )
		{
			var position = (int)Math.Floor( (Math.Cos( time * 0.004 ) + 1.0) * 0.5 * count );
			PaintFrom( f, i == position || n < 2 ? 0 : 1 );
		}
		else if ( motion == "Pulse" )
		{
			var beat = (float)(0.5 - 0.5 * Math.Cos( t * Math.PI * 2.0 ));
			f.ShadeR = 1f + (f.PaletteR[0] * 1.4f - 1f) * beat;
			f.ShadeG = 1f + (f.PaletteG[0] * 1.4f - 1f) * beat;
			f.ShadeB = 1f + (f.PaletteB[0] * 1.4f - 1f) * beat;
			Glow( f, f.PaletteR[0], f.PaletteG[0], f.PaletteB[0], beat * 0.6f );
		}
		else if ( motion == "Glow" )
		{
			var beat = (float)(0.6 + 0.4 * Math.Sin( t * Math.PI * 2.0 ));
			Glow( f, f.PaletteR[0], f.PaletteG[0], f.PaletteB[0], beat * 0.6f );
		}
		else if ( motion == "Shimmer" )
		{
			var sweep = Frac( t * 0.5 ) * 1.6 - 0.3;
			var offset = (f.Along - sweep) * 16.0;
			var sheen = (float)Math.Exp( -offset * offset );
			f.Sheen = sheen;
			Glow( f, f.PaletteR[0], f.PaletteG[0], f.PaletteB[0], sheen * 1.2f );
		}
		else if ( motion == "Palette" )
		{
			var step = time / 1000.0;
			var at = (long)Math.Floor( step );
			var from = (int)(at % n);
			var to = (int)((at + 1) % n);
			var k = (float)(step - at);
			k = k * k * (3f - 2f * k);
			Paint( f, f.PaletteR[from] + (f.PaletteR[to] - f.PaletteR[from]) * k,
				f.PaletteG[from] + (f.PaletteG[to] - f.PaletteG[from]) * k,
				f.PaletteB[from] + (f.PaletteB[to] - f.PaletteB[from]) * k );
		}
	}

	/// <summary>
	/// For a character's material (Customize's skin and part colours): the colour <paramref name="motion"/> shows over
	/// <paramref name="ownR"/>/<paramref name="ownG"/>/<paramref name="ownB"/> (its colour as made) — the paint covering
	/// it, then its shade — with the glow left in the frame. Runs <see cref="Run"/> first; set the palette once before.
	/// </summary>
	public void ColourAt( string motion, float speed, double seconds, int band, int bands, double along, float ownR, float ownG, float ownB, PicassoSkinFrame frame )
	{
		Run( motion, null, speed, seconds, band, bands, along, frame );
		var cover = frame.Cover;
		frame.ColourR = (ownR + (frame.ColourR - ownR) * cover) * frame.ShadeR;
		frame.ColourG = (ownG + (frame.ColourG - ownG) * cover) * frame.ShadeG;
		frame.ColourB = (ownB + (frame.ColourB - ownB) * cover) * frame.ShadeB;
	}

	// Painted over most of the item's own colour (keeping its light and dark), glowing a little
	static void Paint( PicassoSkinFrame f, float r, float g, float b )
	{
		f.ColourR = r;
		f.ColourG = g;
		f.ColourB = b;
		f.Cover = 0.85f;
		Glow( f, r, g, b, 0.12f );
	}

	static void PaintFrom( PicassoSkinFrame f, int index ) => Paint( f, f.PaletteR[index], f.PaletteG[index], f.PaletteB[index] );

	static void Glow( PicassoSkinFrame f, float r, float g, float b, float amount )
	{
		f.GlowR = r * amount;
		f.GlowG = g * amount;
		f.GlowB = b * amount;
	}

	static double Frac( double value ) => value - Math.Floor( value );
}
