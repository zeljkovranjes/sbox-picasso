/// <summary>
/// What a layer's built-in animation does each frame, worked out before it is drawn: its rhythm (<c>layer.Rhythm</c>:
/// pulse, flicker, rainbow, spin round its joint, jiggle), how much it shows (<c>When</c>, a moment's <c>Burst</c> and
/// <c>ShowFor</c>, <c>FadeWithSpeed</c>), and each sprite's colour by its <c>ColorMode</c> over its <c>Palette</c> (the
/// skins' clan tag motions, <see cref="PicassoSkinAnimator"/>: Rain, Cycl, Cyln; Mix keeps one palette colour a sprite).
/// Results go in the layer's <c>Look*</c> fields and <see cref="PicassoFxLayer.Shown"/>. Allocation-free once a layer's
/// colour frame is made.
/// </summary>
public static class PicassoFxLook
{
	/// <summary>How fast a layer's place moves for FadeWithSpeed to show it fully (a run, a swing), inches a second.</summary>
	public const float FullSpeed = 300f;
	/// <summary>How often a moment layer bursts again in a preview of the whole effect (<see cref="PicassoFxEffect.PreviewAll"/>), seconds.</summary>
	public const float PreviewBurstSeconds = 0.5f;
	/// <summary>How far Jiggle wobbles a layer at amount 1, inches.</summary>
	public const float JiggleInches = 3f;
	/// <summary>How many bands a colour mode runs over flowing sprites (each takes the next as it appears).</summary>
	public const int FlowingBands = 16;

	// The clan tags' colours (^1..^5) and the scanner's highlight and rest
	const string GamePalette = "#ff3333 #00ff00 #ffff00 #0000ff #00ffff";
	const string ScannerPalette = "#ff3333 #ffffff";

	/// <summary>
	/// The layer's rhythm at <paramref name="t"/> seconds: <see cref="PicassoFxLayer.LookBright"/>, <c>LookSize</c>,
	/// <c>LookRainbow</c> (the wheel's turn, -1 for none), <c>LookTurn</c> (degrees round its joint) and <c>LookShift</c>.
	/// </summary>
	public static void Rhythm( PicassoFxLayer l, float t )
	{
		l.LookTime = t;
		l.LookBright = 1f;
		l.LookSize = 1f;
		l.LookRainbow = -1f;
		l.LookTurn = 0f;
		l.LookShift = Vector3.Zero;
		var amount = l.RhythmAmount;
		var beat = t * l.RhythmSpeed;
		int rhythm = l.RhythmId;
		switch ( rhythm )
		{
			case PicassoFxLibrary.RhythmPulse:
			{
				// Brightness swings at most MostFlashesPerSecond times a second, however fast the beat
				var k = 0.5f - 0.5f * MathF.Cos( t * MathF.Min( l.RhythmSpeed, PicassoFxCaps.MostFlashesPerSecond ) * MathF.PI * 2f );
				l.LookBright = 1f - amount * 0.75f * (1f - k);
				l.LookSize = 1f - amount * 0.35f * (1f - k);
				return;
			}
			case PicassoFxLibrary.RhythmFlicker:
			{
				// A new random brightness eight times a beat (two a flash at most), eased into
				var at = t * MathF.Min( l.RhythmSpeed * 8f, PicassoFxCaps.MostFlashesPerSecond * 2f );
				var step = MathF.Floor( at );
				var from = Hash( step );
				var to = Hash( step + 1f );
				var k = at - step;
				l.LookBright = 1f - amount * 0.85f * (from + (to - from) * k * k * (3f - 2f * k));
				return;
			}
			case PicassoFxLibrary.RhythmRainbow:
				l.LookRainbow = Frac( beat * 0.25f );
				return;
			case PicassoFxLibrary.RhythmSpin:
				l.LookTurn = (beat * 360f * amount) % 360f;
				return;
			case PicassoFxLibrary.RhythmJiggle:
				l.LookShift = new Vector3( Wobble( beat * 3f, 1f ), Wobble( beat * 3f, 2f ), Wobble( beat * 3f, 3f ) ) * (amount * JiggleInches);
				return;
		}
	}

	/// <summary>
	/// How much the layer shows this frame (<see cref="PicassoFxLayer.Shown"/>), placed at <paramref name="place"/> on
	/// <paramref name="joint"/> after <paramref name="dt"/> seconds: its When (a moment bursts its sprites and shows it
	/// for ShowFor), times its place's speed when it fades with speed. Also measures the place's speed and way.
	/// Returns whether its moment came this frame.
	/// </summary>
	public static bool Show( PicassoFxLayer l, PicassoFxEffect e, int joint, Vector3 place, float dt )
	{
		if ( l.Placed && dt > 0f )
		{
			var moved = place - l.LastPlace;
			var length = moved.Length;
			l.PlaceSpeed = length / dt;
			l.PlaceWay = length > 0.001f ? moved / length : Vector3.Zero;
		}
		else
		{
			l.PlaceSpeed = 0f;
			l.PlaceWay = Vector3.Zero;
		}
		l.LastPlace = place;
		l.Placed = true;

		var when = l.WhenId;
		var came = false;
		float shown;
		if ( e.PreviewAll )
		{
			// The whole effect at once: every layer on, a moment's burst again and again
			if ( when >= PicassoFxWhen.FirstMoment && e.T >= l.ShowUntil )
			{
				came = true;
				l.ShowUntil = e.T + MathF.Max( PreviewBurstSeconds, l.ShowFor );
				if ( l.Burst > 0 && l.Kind == PicassoFxLayer.KindSprite ) l.Swarm.Emit( l.Burst );
			}
			l.Shown = 1f;
			return came;
		}
		if ( when < PicassoFxWhen.FirstMoment ) shown = PicassoFxWhen.Holds( when, e ) ? 1f : 0f;
		else
		{
			if ( PicassoFxWhen.Happened( when, e, joint ) )
			{
				came = true;
				var seconds = l.ShowFor > 0f || l.Burst > 0 ? l.ShowFor : PicassoFxWhen.MomentSeconds;
				l.ShowUntil = e.T + seconds;
				if ( l.Burst > 0 && l.Kind == PicassoFxLayer.KindSprite ) l.Swarm.Emit( l.Burst );
			}
			shown = e.T < l.ShowUntil ? 1f : 0f;
		}

		if ( l.FadeWithSpeed ) shown *= Math.Clamp( l.PlaceSpeed / FullSpeed, 0f, 1f );
		l.Shown = shown;
		return came;
	}

	/// <summary>Whether the layer's sprites (or points) are coloured one by one: a colour mode or a rainbow.</summary>
	public static bool Colours( PicassoFxLayer l ) => l.ColourMode != PicassoFxLibrary.ColorModeFixed || l.LookRainbow >= 0f;

	/// <summary>Sets up the layer's colour mode for this frame (its palette, or the clan tags' own); once a frame before <see cref="Tint"/>.</summary>
	public static void Prepare( PicassoFxLayer l )
	{
		int mode = l.ColourMode;
		if ( mode == PicassoFxLibrary.ColorModeFixed ) return;
		if ( l.ColourFrame is null )
		{
			l.ColourFrame = new PicassoSkinFrame();
			l.Animator = new PicassoSkinAnimator();
		}

		var f = l.ColourFrame;
		if ( l.PaletteCount > 0 )
		{
			f.PaletteR = l.PaletteR;
			f.PaletteG = l.PaletteG;
			f.PaletteB = l.PaletteB;
			f.PaletteCount = l.PaletteCount;
			return;
		}

		// No palette of its own: the frame's own arrays hold the game's (set only when the mode asks for others)
		var game = mode == PicassoFxLibrary.ColorModeScan ? 2 : 5;
		if ( f.PaletteCount == game && f.PaletteR.Length == PicassoSkinFrame.MaxPalette ) return;
		if ( f.PaletteR.Length != PicassoSkinFrame.MaxPalette )
		{
			f.PaletteR = new float[PicassoSkinFrame.MaxPalette];
			f.PaletteG = new float[PicassoSkinFrame.MaxPalette];
			f.PaletteB = new float[PicassoSkinFrame.MaxPalette];
		}
		l.Animator.SetPalette( mode == PicassoFxLibrary.ColorModeScan ? "Cyln" : "Rain", mode == PicassoFxLibrary.ColorModeScan ? ScannerPalette : GamePalette, f );
	}

	/// <summary>
	/// Element <paramref name="element"/>'s colour (a sprite or a beam's point; of <paramref name="elements"/> kept, or 0
	/// for flowing sprites, which go by the order they came in), from <paramref name="own"/> (its colour fading to the end
	/// colour) by the colour mode at <paramref name="t"/>, then the rainbow; <paramref name="seed"/> its own random 0..1.
	/// </summary>
	public static Color Tint( PicassoFxLayer l, float t, int element, int elements, float seed, Color own )
	{
		var r = own.r;
		var g = own.g;
		var b = own.b;
		int mode = l.ColourMode;
		if ( mode != PicassoFxLibrary.ColorModeFixed && l.ColourFrame is not null && l.ColourFrame.PaletteCount > 0 )
		{
			var f = l.ColourFrame;
			var n = f.PaletteCount;
			if ( mode == PicassoFxLibrary.ColorModeMix )
			{
				var pick = elements > 0 ? element % n : Math.Clamp( (int)(seed * n), 0, n - 1 );
				r = f.PaletteR[pick];
				g = f.PaletteG[pick];
				b = f.PaletteB[pick];
			}
			else
			{
				var bands = elements > 0 ? elements : FlowingBands;
				var band = elements > 0 ? element : element % FlowingBands;
				var motion = mode == PicassoFxLibrary.ColorModeRain ? "Rain" : mode == PicassoFxLibrary.ColorModeCycle ? "Cycl" : "Cyln";
				// A whole layer (one element) steps at a third of the clan tags' pace: no strobing
				l.Animator.Run( motion, null, bands > 1 ? 1f : 0.3f, t, band, bands, bands > 1 ? band / (double)(bands - 1) : 0.5, f );
				r = f.ColourR;
				g = f.ColourG;
				b = f.ColourB;
			}
		}

		if ( l.LookRainbow >= 0f )
		{
			// Kept sprites spread round the wheel, flowing ones a little apart
			var share = elements > 0 ? element / (float)elements : seed * 0.15f;
			var hue = Frac( l.LookRainbow + share ) * 6f;
			var x = 1f - MathF.Abs( hue % 2f - 1f );
			var sector = (int)hue;
			var hr = sector == 0 || sector == 5 ? 1f : sector == 1 || sector == 4 ? x : 0f;
			var hg = sector == 1 || sector == 2 ? 1f : sector == 0 || sector == 3 ? x : 0f;
			var hb = sector == 3 || sector == 4 ? 1f : sector == 2 || sector == 5 ? x : 0f;
			var a = l.RhythmAmount;
			r += (hr - r) * a;
			g += (hg - g) * a;
			b += (hb - b) * a;
		}

		return new Color( r, g, b, own.a );
	}

	/// <summary>The layer's one colour this frame (a light, a trail, a drawn shape, a ghost): its colour by its colour mode and rainbow.</summary>
	public static Color Whole( PicassoFxLayer l, float t )
	{
		if ( !Colours( l ) ) return l.Colour;
		Prepare( l );
		return Tint( l, t, 0, 1, 0f, l.Colour );
	}

	static float Frac( float x ) => x - MathF.Floor( x );

	// A random 0..1 for a whole number (the same each time)
	static float Hash( float n ) => Frac( MathF.Sin( n * 12.9898f ) * 43758.547f );

	// A smooth wobble -1..1, different for each seed
	static float Wobble( float x, float seed ) => MathF.Sin( x * 1.3f + seed * 7.1f ) * 0.6f + MathF.Sin( x * 2.9f + seed * 3.7f ) * 0.4f;
}
