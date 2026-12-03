/// <summary>
/// The eyes as numbers, the way Picasso's eye shader takes them: per side (0 left or both, 1 right) a block of
/// <see cref="SideSize"/> floats (the base: iris gradient, limbal ring, pupil, white, veins, cornea, glow, turn, layer
/// count, shared sizes; then <see cref="PicassoEyeLook.MostLayers"/> layers of <see cref="LayerSize"/>). Animation works
/// here: designs blend (<see cref="Mix"/>), tracks and scripts set fields by offset (<see cref="PicassoEyeFields"/>),
/// and the wearer writes it to the body's attributes. Filled in place, so nothing is allocated per frame. Engine-free.
/// </summary>
public sealed class PicassoEyeFrame
{
	// Base offsets in a side's block
	public const int Inner = 0;          // rgb, set
	public const int Outer = 4;          // rgb, set
	public const int From = 8;
	public const int To = 9;
	public const int Texture = 10;
	public const int Limbal = 11;        // rgb, set
	public const int LimbalWidth = 15;
	public const int LimbalSoftness = 16;
	public const int PupilShape = 17;
	public const int PupilSize = 18;
	public const int PupilTurn = 19;
	public const int PupilColour = 20;   // rgb, set
	public const int White = 24;         // rgb, set
	public const int WhitePaint = 28;
	public const int Veins = 29;         // rgb, set
	public const int VeinAmount = 33;
	public const int ShineSize = 34;
	public const int ShineStrength = 35;
	public const int ShineAngle = 36;
	public const int Gloss = 37;
	public const int Glow = 38;          // rgb, strength
	public const int Turn = 42;
	public const int LayerCount = 43;
	public const int IrisSize = 44;
	public const int Pattern = 45;
	public const int LayersAt = 48;

	// Offsets in a layer's block
	public const int Shape = 0;
	public const int MorphShape = 1;
	public const int Morph = 2;
	public const int Count = 3;
	public const int Radius = 4;
	public const int Angle = 5;
	public const int Size = 6;
	public const int Thickness = 7;
	public const int LayerTurn = 8;
	public const int Bend = 9;
	public const int Detail = 10;
	public const int Colour = 11;        // rgba
	public const int Spin = 15;
	public const int Pulse = 16;
	public const int PulseRate = 17;
	public const int Hue = 18;
	public const int Mirror = 19;

	public const int LayerSize = 20;
	public const int SideSize = LayersAt + PicassoEyeLook.MostLayers * LayerSize;

	/// <summary>Both sides' blocks: [0, SideSize) the left (or both), [SideSize, 2 SideSize) the right.</summary>
	public float[] Values { get; private set; } = new float[2 * SideSize];

	/// <summary>Whether the right eye has a block of its own (else it draws as the left).</summary>
	public bool RightOwn { get; set; }

	// Scratch drawings for filling, kept so filling allocates nothing once warm
	PicassoEyeLook _scratch = new PicassoEyeLook();

	/// <summary>Where side <paramref name="side"/>'s block starts.</summary>
	public static int SideAt( int side ) => side == 0 ? 0 : SideSize;

	/// <summary>Where layer <paramref name="layer"/> (from 0) of side <paramref name="side"/> starts.</summary>
	public static int LayerAt( int side, int layer ) => SideAt( side ) + LayersAt + layer * LayerSize;

	/// <summary>Fills both sides from <paramref name="eyes"/> (null: plain eyes, the avatar's colour).</summary>
	public void Load( PicassoEyes eyes )
	{
		var plain = eyes is null;
		RightOwn = !plain && eyes.RightOwn();
		for ( int side = 0; side < 2; side++ )
		{
			if ( plain ) _scratch.Reset();
			else eyes.Effective( side == 1, _scratch );
			Fill( side, _scratch, plain ? 1f : eyes.Iris(), plain ? 1f : eyes.Pupil(), plain ? -1f : eyes.PatternSeed() );
		}
	}

	/// <summary>Takes another frame's numbers.</summary>
	public void CopyFrom( PicassoEyeFrame other )
	{
		Copy( other.Values, 0, Values, 0, Values.Length );
		RightOwn = other.RightOwn;
	}

	// One side's block from a drawing
	void Fill( int side, PicassoEyeLook look, float iris, float pupil, float pattern )
	{
		var v = Values;
		var at = SideAt( side );
		Colour3( at + Inner, look.Inner );
		Colour3( at + Outer, look.Outer );
		v[at + From] = look.FromNow();
		v[at + To] = look.ToNow();
		v[at + Texture] = look.TextureNow();
		Colour3( at + Limbal, look.Limbal );
		v[at + LimbalWidth] = look.LimbalWidthNow();
		v[at + LimbalSoftness] = look.LimbalSoftnessNow();
		v[at + PupilShape] = look.PupilIndex();
		v[at + PupilSize] = look.PupilSizeNow() * pupil;
		v[at + PupilTurn] = look.PupilTurnNow();
		Colour3( at + PupilColour, look.PupilColour );
		Colour3( at + White, look.White );
		v[at + WhitePaint] = look.WhitePaint ? 1f : 0f;
		Colour3( at + Veins, look.Veins );
		v[at + VeinAmount] = look.VeinAmountNow();
		v[at + ShineSize] = look.ShineSizeNow();
		v[at + ShineStrength] = look.ShineStrengthNow();
		v[at + ShineAngle] = look.ShineAngleNow();
		v[at + Gloss] = look.GlossNow();
		var glow = PicassoEyes.Rgb( look.GlowColour );
		v[at + Glow] = glow is null ? 0f : glow[0];
		v[at + Glow + 1] = glow is null ? 0f : glow[1];
		v[at + Glow + 2] = glow is null ? 0f : glow[2];
		v[at + Glow + 3] = glow is null ? 0f : look.GlowStrengthNow();
		v[at + Turn] = look.TurnNow();
		var count = look.LayerCount();
		v[at + LayerCount] = count;
		v[at + IrisSize] = iris;
		v[at + Pattern] = pattern;
		for ( int i = 0; i < PicassoEyeLook.MostLayers; i++ )
		{
			var l = LayerAt( side, i );
			if ( i >= count || look.Layers[i] is null )
			{
				for ( int k = 0; k < LayerSize; k++ ) v[l + k] = 0f;
				continue;
			}
			var layer = look.Layers[i];
			v[l + Shape] = layer.ShapeIndex();
			v[l + MorphShape] = layer.MorphIndex();
			v[l + Morph] = layer.MorphNow();
			v[l + Count] = layer.Copies();
			v[l + Radius] = layer.RadiusNow();
			v[l + Angle] = layer.AngleNow();
			v[l + Size] = layer.SizeNow();
			v[l + Thickness] = layer.ThicknessNow();
			v[l + LayerTurn] = layer.TurnNow();
			v[l + Bend] = layer.BendNow();
			v[l + Detail] = layer.DetailNow();
			var rgba = PicassoEyes.Rgba( layer.Colour );
			v[l + Colour] = rgba is null ? 0f : rgba[0];
			v[l + Colour + 1] = rgba is null ? 0f : rgba[1];
			v[l + Colour + 2] = rgba is null ? 0f : rgba[2];
			v[l + Colour + 3] = rgba is null ? 1f : rgba[3];
			v[l + Spin] = layer.SpinNow();
			v[l + Pulse] = layer.PulseNow();
			v[l + PulseRate] = layer.PulseRateNow();
			v[l + Hue] = layer.HueNow();
			v[l + Mirror] = layer.Mirror ? 1f : 0f;
		}
	}

	// A colour and its "set" flag (0 when "": the shader keeps its own)
	void Colour3( int at, string hex )
	{
		var rgb = PicassoEyes.Rgb( hex );
		Values[at] = rgb is null ? 0f : rgb[0];
		Values[at + 1] = rgb is null ? 0f : rgb[1];
		Values[at + 2] = rgb is null ? 0f : rgb[2];
		Values[at + 3] = rgb is null ? 0f : 1f;
	}

	/// <summary>
	/// Blends towards <paramref name="other"/> by <paramref name="t"/> (0 to 1): numbers and colours lerp, a colour only
	/// one side sets fades in from the other's, a layer only one has fades its opacity, a layer whose shape differs
	/// morphs into the other's shape, whole numbers (counts, pupil shape, paint) switch half way.
	/// </summary>
	public void Mix( PicassoEyeFrame other, float t )
	{
		if ( t != t || t <= 0f ) return;
		if ( t > 1f ) t = 1f;
		var a = Values;
		var b = other.Values;
		if ( other.RightOwn && !RightOwn )
		{
			Copy( a, 0, a, SideSize, SideSize );
			RightOwn = true;
		}
		for ( int side = 0; side < 2; side++ )
		{
			// The other draws its right as its left: blend with its left block
			var from = side == 1 && !other.RightOwn ? 0 : SideAt( side );
			var at = SideAt( side );
			MixColour( a, at + Inner, b, from + Inner, t );
			MixColour( a, at + Outer, b, from + Outer, t );
			for ( int k = From; k <= Texture; k++ ) a[at + k] = Lerp( a[at + k], b[from + k], t );
			MixColour( a, at + Limbal, b, from + Limbal, t );
			a[at + LimbalWidth] = Lerp( a[at + LimbalWidth], b[from + LimbalWidth], t );
			a[at + LimbalSoftness] = Lerp( a[at + LimbalSoftness], b[from + LimbalSoftness], t );
			if ( t >= 0.5f ) a[at + PupilShape] = b[from + PupilShape];
			a[at + PupilSize] = Lerp( a[at + PupilSize], b[from + PupilSize], t );
			a[at + PupilTurn] = Lerp( a[at + PupilTurn], b[from + PupilTurn], t );
			MixColour( a, at + PupilColour, b, from + PupilColour, t );
			MixColour( a, at + White, b, from + White, t );
			a[at + WhitePaint] = Lerp( a[at + WhitePaint], b[from + WhitePaint], t );
			MixColour( a, at + Veins, b, from + Veins, t );
			for ( int k = VeinAmount; k <= Turn; k++ ) a[at + k] = Lerp( a[at + k], b[from + k], t );
			a[at + IrisSize] = Lerp( a[at + IrisSize], b[from + IrisSize], t );
			if ( t >= 0.5f ) a[at + Pattern] = b[from + Pattern];

			var countA = (int)a[at + LayerCount];
			var countB = (int)b[from + LayerCount];
			var count = Math.Max( countA, countB );
			for ( int i = 0; i < count; i++ )
			{
				var l = at + LayersAt + i * LayerSize;
				var m = from + LayersAt + i * LayerSize;
				if ( i >= countB )
				{
					a[l + Colour + 3] = Lerp( a[l + Colour + 3], 0f, t );
					continue;
				}
				if ( i >= countA )
				{
					// Only the other has it: it fades in as itself
					for ( int k = 0; k < LayerSize; k++ ) a[l + k] = b[m + k];
					a[l + Colour + 3] = b[m + Colour + 3] * t;
					continue;
				}
				var shapeA = a[l + Shape];
				var shapeB = b[m + Shape];
				if ( shapeA != shapeB )
				{
					a[l + MorphShape] = shapeB;
					a[l + Morph] = t;
				}
				else a[l + Morph] = Lerp( a[l + Morph], b[m + Morph], t );
				if ( t >= 0.5f )
				{
					a[l + Count] = b[m + Count];
					a[l + Mirror] = b[m + Mirror];
				}
				for ( int k = Radius; k <= Detail; k++ ) a[l + k] = Lerp( a[l + k], b[m + k], t );
				for ( int k = Colour; k <= Hue; k++ ) a[l + k] = Lerp( a[l + k], b[m + k], t );
			}
			a[at + LayerCount] = count;
		}
	}

	// Blends one colour and its set flag: an unset colour blends from (or to) the other's, so it fades rather than jumps
	static void MixColour( float[] a, int at, float[] b, int from, float t )
	{
		var setA = a[at + 3] > 0f;
		var setB = b[from + 3] > 0f;
		if ( !setA && !setB ) return;
		for ( int k = 0; k < 3; k++ )
		{
			var x = setA ? a[at + k] : b[from + k];
			var y = setB ? b[from + k] : a[at + k];
			a[at + k] = Lerp( x, y, t );
		}
		a[at + 3] = Lerp( setA ? 1f : 0f, setB ? 1f : 0f, t );
	}

	static float Lerp( float a, float b, float t ) => a + (b - a) * t;

	/// <summary>Copies <paramref name="count"/> numbers (scripts have no Array.Copy).</summary>
	public static void Copy( float[] from, int fromAt, float[] to, int toAt, int count )
	{
		for ( int i = 0; i < count; i++ ) to[toAt + i] = from[fromAt + i];
	}

	/// <summary>Whether every number equals <paramref name="other"/>'s (what the wearer last wrote).</summary>
	public bool Same( PicassoEyeFrame other )
	{
		if ( RightOwn != other.RightOwn ) return false;
		var a = Values;
		var b = other.Values;
		for ( int i = 0; i < a.Length; i++ )
			if ( a[i] != b[i] ) return false;
		return true;
	}

	/// <summary>Whether a layer cycles its colour (the wearer writes such a frame every frame).</summary>
	public bool Cycles()
	{
		for ( int side = 0; side < 2; side++ )
		{
			var count = (int)Values[SideAt( side ) + LayerCount];
			for ( int i = 0; i < count; i++ )
				if ( Values[LayerAt( side, i ) + Hue] > 0f ) return true;
		}
		return false;
	}
}
