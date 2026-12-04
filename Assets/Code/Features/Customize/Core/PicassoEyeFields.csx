/// <summary>
/// Every eye number an animation or script can drive, by name: "iris.inner", "pupil.size", "layer2.turn" …, each also
/// as "right.…" for the right eye's own drawing, and "blend" (a design, see <see cref="PicassoEyePresets"/>). The source
/// of truth for Animations' eye tracks: names, how many values each takes (a colour 3: red, green, blue 0 to 1), their
/// limits, and where each sits in a <see cref="PicassoEyeFrame"/> (<see cref="Apply"/>). Engine-free, no state.
/// </summary>
public static class PicassoEyeFields
{
	const int BaseCount = 44;
	const int LayerFields = 19;
	// The first gradient stop's colour field; each stop has a colour then a position, up to StopsEnd
	const int FirstStop = 29;
	const int StopsEnd = FirstStop + 2 * PicassoEyeLook.MostStops;
	const int PerSide = BaseCount + LayerFields * PicassoEyeLook.MostLayers;
	const float Wide = 36000f;

	/// <summary>The index of "blend".</summary>
	public const int Blend = 2 * PerSide;

	/// <summary>How many fields there are (both sides and "blend").</summary>
	public static int Count() => 2 * PerSide + 1;

	/// <summary>Field <paramref name="i"/>'s name ("" past the list).</summary>
	public static string NameOf( int i )
	{
		if ( i == Blend ) return "blend";
		if ( i < 0 || i > Blend ) return "";
		var prefix = i >= PerSide ? "right." : "";
		int local = i % PerSide;
		if ( local < BaseCount ) return prefix + BaseName( local );
		int layer = (local - BaseCount) / LayerFields;
		return prefix + "layer" + (layer + 1) + "." + LayerName( (local - BaseCount) % LayerFields );
	}

	/// <summary>The field called <paramref name="name"/> (any case, "right." for the right eye), or -1.</summary>
	public static int IndexOf( string name )
	{
		var text = (name ?? "").Trim().ToLowerInvariant();
		if ( text == "blend" ) return Blend;
		var side = 0;
		if ( text.StartsWith( "right." ) )
		{
			side = 1;
			text = text.Substring( 6 );
		}
		for ( int k = 0; k < BaseCount; k++ )
			if ( BaseName( k ) == text ) return side * PerSide + k;
		if ( !text.StartsWith( "layer" ) ) return -1;
		var dot = text.IndexOf( '.' );
		if ( dot < 6 ) return -1;
		var number = 0;
		for ( int c = 5; c < dot; c++ )
		{
			var digit = text[c] - '0';
			if ( digit < 0 || digit > 9 ) return -1;
			number = number * 10 + digit;
		}
		if ( number < 1 || number > PicassoEyeLook.MostLayers ) return -1;
		var field = text.Substring( dot + 1 );
		for ( int k = 0; k < LayerFields; k++ )
			if ( LayerName( k ) == field ) return side * PerSide + BaseCount + (number - 1) * LayerFields + k;
		return -1;
	}

	/// <summary>Every field's name (the right eye's and "blend" included), for docs and completion.</summary>
	public static List<string> Names()
	{
		var names = new List<string>();
		for ( int i = 0; i < Count(); i++ ) names.Add( NameOf( i ) );
		return names;
	}

	/// <summary>How many values field <paramref name="i"/> takes: 3 for a colour, else 1.</summary>
	public static int Arity( int i ) => IsColour( i ) ? 3 : 1;

	/// <summary>Whether field <paramref name="i"/> is a colour (red, green, blue 0 to 1; "#rrggbb" in code).</summary>
	public static bool IsColour( int i )
	{
		if ( i < 0 || i >= Blend ) return false;
		int local = i % PerSide;
		if ( local < BaseCount ) return local == 0 || local == 1 || local == 5 || local == 11 || local == 12 || local == 14 || local == 20
			|| (local >= FirstStop && local < StopsEnd && (local - FirstStop) % 2 == 0);
		var field = (local - BaseCount) % LayerFields;
		return field == 9 || field == 17 || field == 18;
	}

	/// <summary>Whether field <paramref name="i"/> takes a design name and an amount ("blend").</summary>
	public static bool IsDesign( int i ) => i == Blend;

	/// <summary>Whether <paramref name="text"/> names a built-in design.</summary>
	public static bool ValidDesign( string text ) => PicassoEyePresets.Has( text );

	/// <summary>The least value of field <paramref name="i"/>'s component <paramref name="component"/>.</summary>
	public static float Least( int i, int component ) => Limit( i, true );

	/// <summary>The most value of field <paramref name="i"/>'s component <paramref name="component"/>.</summary>
	public static float Most( int i, int component ) => Limit( i, false );

	static float Limit( int i, bool least )
	{
		if ( i == Blend ) return least ? 0f : 1f;
		if ( IsColour( i ) ) return least ? 0f : 1f;
		int local = i % PerSide;
		if ( local < BaseCount )
		{
			switch ( local )
			{
				case 6: return least ? 0f : PicassoEyeLook.MostLimbal;
				case 8: return least ? 0f : PicassoEyeShapes.PupilCount - 1;
				case 9: return least ? 0.1f : 6f;
				case 10: case 18: case 22: return least ? -Wide : Wide;
				case 17: case 19: return least ? 0f : 2f;
				case 23: return least ? 0f : PicassoEyeLook.MostLayers;
				case 24: return least ? PicassoEyes.LeastIris : PicassoEyes.MostIris;
				case 25: return least ? -1f : PicassoEyes.MostPattern;
				case 26: return least ? -Wide : Wide;
				case 28: return least ? PicassoEyeLook.LeastStreakScale : PicassoEyeLook.MostStreakScale;
				case 42: return least ? 0f : PicassoEyeLook.MostShine;
				case 43: return least ? -Wide : Wide;
			}
			return least ? 0f : 1f;
		}
		int field = (local - BaseCount) % LayerFields;
		switch ( field )
		{
			case 0: return least ? 0f : PicassoEyeShapes.Count - 1;
			case 1: return least ? 1f : PicassoEyeLayer.MostCount;
			case 2: return least ? 0f : PicassoEyeLayer.MostRadius;
			case 3: case 6: return least ? -Wide : Wide;
			case 4: return least ? PicassoEyeLayer.LeastSize : PicassoEyeLayer.MostSize;
			case 5: return least ? 0f : PicassoEyeLayer.MostThickness;
			case 7: return least ? -1f : 1f;
			case 8: return least ? 0f : 360f;
			case 11: return least ? -PicassoEyeLayer.MostSpin : PicassoEyeLayer.MostSpin;
			case 13: return least ? 0f : PicassoEyeLayer.MostPulseRate;
			case 14: return least ? 0f : PicassoEyeLayer.MostHue;
		}
		return least ? 0f : 1f;
	}

	/// <summary>
	/// Writes field <paramref name="i"/> (<paramref name="a"/>, and <paramref name="b"/>, <paramref name="c"/> for a
	/// colour's green and blue) into <paramref name="frame"/>, clamped to its limits. A right eye field gives the frame a
	/// right eye of its own first (a copy of the left). A layer's shape may be fractional: it morphs into the next one.
	/// "blend" isn't a field here (see <see cref="PicassoEyeFrame.Mix"/>).
	/// </summary>
	public static void Apply( PicassoEyeFrame frame, int i, float a, float b, float c )
	{
		if ( i < 0 || i >= Blend ) return;
		var v = frame.Values;
		var side = i >= PerSide ? 1 : 0;
		if ( side == 1 && !frame.RightOwn )
		{
			PicassoEyeFrame.Copy( v, 0, v, PicassoEyeFrame.SideSize, PicassoEyeFrame.SideSize );
			frame.RightOwn = true;
		}
		var at = PicassoEyeFrame.SideAt( side );
		int local = i % PerSide;
		var x = Clamp( a, Least( i, 0 ), Most( i, 0 ) );
		if ( local < BaseCount )
		{
			var offset = at + BaseOffset( local );
			// Driving a gradient stop past the count shows it (a radial gradient when there was none)
			if ( local >= FirstStop && local < StopsEnd ) ShowStop( v, at, (local - FirstStop) / 2 );
			if ( IsColour( i ) )
			{
				v[offset] = Clamp( a, 0f, 1f );
				v[offset + 1] = Clamp( b, 0f, 1f );
				v[offset + 2] = Clamp( c, 0f, 1f );
				// The glow's fourth value is its strength, a stop's its position; the others' a "set" flag
				if ( local != 20 && (local < FirstStop || local >= StopsEnd) ) v[offset + 3] = 1f;
				return;
			}
			if ( local == 8 || local == 23 ) x = MathF.Round( x );
			v[offset] = x;
			return;
		}
		int layer = (local - BaseCount) / LayerFields;
		int field = (local - BaseCount) % LayerFields;
		var l = PicassoEyeFrame.LayerAt( side, layer );
		// Driving a layer past the count shows it
		var count = at + PicassoEyeFrame.LayerCount;
		if ( v[count] < layer + 1 ) v[count] = layer + 1;
		switch ( field )
		{
			case 0:
			{
				var whole = MathF.Floor( x );
				v[l + PicassoEyeFrame.Shape] = whole;
				v[l + PicassoEyeFrame.MorphShape] = Math.Min( whole + 1f, PicassoEyeShapes.Count - 1 );
				v[l + PicassoEyeFrame.Morph] = x - whole;
				return;
			}
			case 1: v[l + PicassoEyeFrame.Count] = MathF.Round( x ); return;
			case 16: v[l + PicassoEyeFrame.Mirror] = x >= 0.5f ? 1f : 0f; return;
			case 9:
				v[l + PicassoEyeFrame.Colour] = Clamp( a, 0f, 1f );
				v[l + PicassoEyeFrame.Colour + 1] = Clamp( b, 0f, 1f );
				v[l + PicassoEyeFrame.Colour + 2] = Clamp( c, 0f, 1f );
				return;
			case 17:
			case 18:
			{
				var to = l + (field == 17 ? PicassoEyeFrame.Second : PicassoEyeFrame.Third);
				v[to] = Clamp( a, 0f, 1f );
				v[to + 1] = Clamp( b, 0f, 1f );
				v[to + 2] = Clamp( c, 0f, 1f );
				v[to + 3] = 1f;
				// A third colour needs a second: the first colour stands in
				if ( field == 18 && v[l + PicassoEyeFrame.Second + 3] <= 0f )
				{
					for ( int k = 0; k < 3; k++ ) v[l + PicassoEyeFrame.Second + k] = v[l + PicassoEyeFrame.Colour + k];
					v[l + PicassoEyeFrame.Second + 3] = 1f;
				}
				return;
			}
		}
		v[l + LayerOffset( field )] = x;
	}

	static void ShowStop( float[] v, int at, int stop )
	{
		if ( v[at + PicassoEyeFrame.Gradient] <= 0f ) v[at + PicassoEyeFrame.Gradient] = 1f;
		if ( v[at + PicassoEyeFrame.StopCount] < stop + 1 ) v[at + PicassoEyeFrame.StopCount] = stop + 1;
	}

	static float Clamp( float value, float least, float most )
	{
		if ( value != value ) return least;
		return Math.Clamp( value, least, most );
	}

	static string BaseName( int k )
	{
		switch ( k )
		{
			case 0: return "iris.inner";
			case 1: return "iris.outer";
			case 2: return "iris.from";
			case 3: return "iris.to";
			case 4: return "iris.texture";
			case 5: return "limbal.color";
			case 6: return "limbal.width";
			case 7: return "limbal.softness";
			case 8: return "pupil.shape";
			case 9: return "pupil.size";
			case 10: return "pupil.turn";
			case 11: return "pupil.color";
			case 12: return "white.color";
			case 13: return "white.paint";
			case 14: return "veins.color";
			case 15: return "veins.amount";
			case 16: return "shine.size";
			case 17: return "shine.strength";
			case 18: return "shine.angle";
			case 19: return "gloss";
			case 20: return "glow.color";
			case 21: return "glow.strength";
			case 22: return "turn";
			case 23: return "layers";
			case 24: return "iris.size";
			case 25: return "pattern";
			case 26: return "gradient.angle";
			case 27: return "streaks.amount";
			case 28: return "streaks.scale";
			case 41: return "shine2.size";
			case 42: return "shine2.strength";
			case 43: return "shine2.angle";
		}
		if ( k >= FirstStop && k < StopsEnd ) return "gradient.stop" + ((k - FirstStop) / 2 + 1) + ((k - FirstStop) % 2 == 0 ? ".color" : ".position");
		return "";
	}

	static int BaseOffset( int k )
	{
		switch ( k )
		{
			case 0: return PicassoEyeFrame.Inner;
			case 1: return PicassoEyeFrame.Outer;
			case 2: return PicassoEyeFrame.From;
			case 3: return PicassoEyeFrame.To;
			case 4: return PicassoEyeFrame.Texture;
			case 5: return PicassoEyeFrame.Limbal;
			case 6: return PicassoEyeFrame.LimbalWidth;
			case 7: return PicassoEyeFrame.LimbalSoftness;
			case 8: return PicassoEyeFrame.PupilShape;
			case 9: return PicassoEyeFrame.PupilSize;
			case 10: return PicassoEyeFrame.PupilTurn;
			case 11: return PicassoEyeFrame.PupilColour;
			case 12: return PicassoEyeFrame.White;
			case 13: return PicassoEyeFrame.WhitePaint;
			case 14: return PicassoEyeFrame.Veins;
			case 15: return PicassoEyeFrame.VeinAmount;
			case 16: return PicassoEyeFrame.ShineSize;
			case 17: return PicassoEyeFrame.ShineStrength;
			case 18: return PicassoEyeFrame.ShineAngle;
			case 19: return PicassoEyeFrame.Gloss;
			case 20: return PicassoEyeFrame.Glow;
			case 21: return PicassoEyeFrame.Glow + 3;
			case 22: return PicassoEyeFrame.Turn;
			case 23: return PicassoEyeFrame.LayerCount;
			case 24: return PicassoEyeFrame.IrisSize;
			case 25: return PicassoEyeFrame.Pattern;
			case 26: return PicassoEyeFrame.GradientAngle;
			case 27: return PicassoEyeFrame.Streaks;
			case 28: return PicassoEyeFrame.StreakScale;
			case 41: return PicassoEyeFrame.Shine2Size;
			case 42: return PicassoEyeFrame.Shine2Strength;
			case 43: return PicassoEyeFrame.Shine2Angle;
		}
		if ( k >= FirstStop && k < StopsEnd ) return PicassoEyeFrame.Stops + (k - FirstStop) / 2 * 4 + ((k - FirstStop) % 2 == 0 ? 0 : 3);
		return 0;
	}

	static string LayerName( int k )
	{
		switch ( k )
		{
			case 0: return "shape";
			case 1: return "count";
			case 2: return "radius";
			case 3: return "angle";
			case 4: return "size";
			case 5: return "thickness";
			case 6: return "turn";
			case 7: return "bend";
			case 8: return "detail";
			case 9: return "color";
			case 10: return "opacity";
			case 11: return "spin";
			case 12: return "pulse";
			case 13: return "rate";
			case 14: return "hue";
			case 15: return "morph";
			case 16: return "mirror";
			case 17: return "color2";
			case 18: return "color3";
		}
		return "";
	}

	static int LayerOffset( int k )
	{
		switch ( k )
		{
			case 2: return PicassoEyeFrame.Radius;
			case 3: return PicassoEyeFrame.Angle;
			case 4: return PicassoEyeFrame.Size;
			case 5: return PicassoEyeFrame.Thickness;
			case 6: return PicassoEyeFrame.LayerTurn;
			case 7: return PicassoEyeFrame.Bend;
			case 8: return PicassoEyeFrame.Detail;
			case 10: return PicassoEyeFrame.Colour + 3;
			case 11: return PicassoEyeFrame.Spin;
			case 12: return PicassoEyeFrame.Pulse;
			case 13: return PicassoEyeFrame.PulseRate;
			case 14: return PicassoEyeFrame.Hue;
			case 15: return PicassoEyeFrame.Morph;
			case 16: return PicassoEyeFrame.Mirror;
		}
		return 0;
	}
}
