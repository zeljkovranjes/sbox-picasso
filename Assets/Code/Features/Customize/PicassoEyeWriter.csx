/// <summary>
/// Writes a <see cref="PicassoEyeFrame"/> to a renderer's attributes, the names Picasso's eye shader reads (see
/// picasso_eye.shader): per side the base float4s (with the iris gradient's and its six stops) and seven per layer, the right side's with "_r" / "eye_r…". Angles go
/// out in radians, a layer's colour turned round the colour wheel by its hue cycle. The names are made once; writing
/// allocates nothing.
/// </summary>
public sealed class PicassoEyeWriter
{
	const float Radians = 0.017453292f;

	const int LayerParts = 7;

	string[] _base = new string[] { "eye_iris_out", "eye_iris_mix", "eye_limbal", "eye_limbal_shape", "eye_pupil", "eye_pupil_shape", "eye_veins", "eye_misc", "eye_shine", "eye_sclera", "eye_glow",
		"eye_grad", "eye_streak", "eye_stop0", "eye_stop1", "eye_stop2", "eye_stop3", "eye_stop4", "eye_stop5", "eye_shine2", "eye_white2" };
	string[] _baseRight;
	string[] _layers;

	/// <summary>Where traced paths' pictures come from (set by <see cref="PicassoEyeMaterials"/>).</summary>
	public PicassoEyePathTextures Paths { get; set; }

	public PicassoEyeWriter()
	{
		_baseRight = new string[_base.Length];
		for ( int i = 0; i < _base.Length; i++ ) _baseRight[i] = _base[i] + "_r";
		_layers = new string[2 * PicassoEyeLook.MostLayers * LayerParts];
		var parts = "abcdefg";
		for ( int side = 0; side < 2; side++ )
			for ( int layer = 0; layer < PicassoEyeLook.MostLayers; layer++ )
				for ( int part = 0; part < LayerParts; part++ )
					_layers[(side * PicassoEyeLook.MostLayers + layer) * LayerParts + part] = "eye_" + (side == 0 ? "l" : "r") + layer + parts[part];
	}

	/// <summary>
	/// Writes <paramref name="frame"/> to <paramref name="attributes"/>. <paramref name="avatar"/> is the avatar's own
	/// eye_color (and <paramref name="avatarSize"/>, <paramref name="avatarPupil"/> its sizes), kept where the frame
	/// sets no iris colour; <paramref name="drawn"/> false writes the neutral values (the avatar's eye as made).
	/// <paramref name="now"/> is the time the hue cycles run on.
	/// </summary>
	public void Write( RenderAttributes attributes, PicassoEyeFrame frame, Vector4 avatar, float avatarSize, float avatarPupil, bool drawn, float now )
	{
		var v = frame.Values;
		var left = PicassoEyeFrame.SideAt( 0 );
		var right = PicassoEyeFrame.SideAt( 1 );
		attributes.Set( "eye_color", drawn && v[left + PicassoEyeFrame.Inner + 3] > 0f ? Rgb1( v, left + PicassoEyeFrame.Inner ) : avatar );
		attributes.Set( "eye_color_right", drawn && frame.RightOwn && v[right + PicassoEyeFrame.Inner + 3] > 0f ? Rgb1( v, right + PicassoEyeFrame.Inner ) : Vector4.Zero );
		attributes.Set( "eye_size", drawn ? v[left + PicassoEyeFrame.IrisSize] : avatarSize );
		attributes.Set( "eye_pupil_size", drawn ? v[left + PicassoEyeFrame.PupilSize] : avatarPupil );
		attributes.Set( "eye_seed", drawn ? v[left + PicassoEyeFrame.Pattern] : -1f );
		attributes.Set( "eye_side_r", new Vector4( drawn && frame.RightOwn ? 1f : 0f, 0f, 0f, 0f ) );
		// Traced paths' pictures, per side (a path layer draws nothing while its picture is being made)
		var n = PicassoEyePath.MostPaths;
		var paths = frame.Paths;
		var leftPaths = drawn && Paths is not null ? Paths.For( paths[0], paths[1], paths[2] ) : null;
		var rightPaths = drawn && Paths is not null ? Paths.For( paths[n], paths[n + 1], paths[n + 2] ) : null;
		attributes.Set( "eye_paths", leftPaths ?? Texture.Transparent );
		attributes.Set( "eye_paths_r", rightPaths ?? leftPaths ?? Texture.Transparent );
		for ( int side = 0; side < 2; side++ )
		{
			var names = side == 0 ? _base : _baseRight;
			if ( !drawn )
			{
				for ( int i = 0; i < names.Length; i++ ) attributes.Set( names[i], Vector4.Zero );
				for ( int layer = 0; layer < PicassoEyeLook.MostLayers; layer++ )
					for ( int part = 0; part < LayerParts; part++ ) attributes.Set( _layers[(side * PicassoEyeLook.MostLayers + layer) * LayerParts + part], Vector4.Zero );
				continue;
			}
			var at = PicassoEyeFrame.SideAt( side );
			attributes.Set( names[0], Four( v, at + PicassoEyeFrame.Outer ) );
			attributes.Set( names[1], new Vector4( v[at + PicassoEyeFrame.From], v[at + PicassoEyeFrame.To], v[at + PicassoEyeFrame.Texture], 1f ) );
			attributes.Set( names[2], Four( v, at + PicassoEyeFrame.Limbal ) );
			// z: the drawing covers the whole eye (r18)
			attributes.Set( names[3], new Vector4( v[at + PicassoEyeFrame.LimbalWidth], v[at + PicassoEyeFrame.LimbalSoftness], v[at + PicassoEyeFrame.Cover], 0f ) );
			attributes.Set( names[4], Four( v, at + PicassoEyeFrame.PupilColour ) );
			attributes.Set( names[5], new Vector4( v[at + PicassoEyeFrame.PupilShape], v[at + PicassoEyeFrame.PupilSize], v[at + PicassoEyeFrame.PupilTurn] * Radians, 0f ) );
			attributes.Set( names[6], Four( v, at + PicassoEyeFrame.Veins ) );
			var count = (int)v[at + PicassoEyeFrame.LayerCount];
			attributes.Set( names[7], new Vector4( v[at + PicassoEyeFrame.VeinAmount], v[at + PicassoEyeFrame.WhitePaint], count, v[at + PicassoEyeFrame.Turn] * Radians ) );
			attributes.Set( names[8], new Vector4( v[at + PicassoEyeFrame.ShineSize], v[at + PicassoEyeFrame.ShineStrength], v[at + PicassoEyeFrame.ShineAngle] * Radians, v[at + PicassoEyeFrame.Gloss] ) );
			attributes.Set( names[9], Four( v, at + PicassoEyeFrame.White ) );
			attributes.Set( names[10], Four( v, at + PicassoEyeFrame.Glow ) );
			attributes.Set( names[11], new Vector4( v[at + PicassoEyeFrame.Gradient], v[at + PicassoEyeFrame.StopCount], v[at + PicassoEyeFrame.GradientAngle] * Radians, 0f ) );
			attributes.Set( names[12], new Vector4( v[at + PicassoEyeFrame.Streaks], v[at + PicassoEyeFrame.StreakScale], 0f, 0f ) );
			for ( int stop = 0; stop < PicassoEyeLook.MostStops; stop++ ) attributes.Set( names[13 + stop], Four( v, at + PicassoEyeFrame.Stops + stop * 4 ) );
			attributes.Set( names[19], new Vector4( v[at + PicassoEyeFrame.Shine2Size], v[at + PicassoEyeFrame.Shine2Strength], v[at + PicassoEyeFrame.Shine2Angle] * Radians, 0f ) );
			// The white's outer colour (rgb, set), r18
			attributes.Set( names[20], Four( v, at + PicassoEyeFrame.White2 ) );
			for ( int layer = 0; layer < PicassoEyeLook.MostLayers; layer++ )
			{
				var name = (side * PicassoEyeLook.MostLayers + layer) * LayerParts;
				if ( layer >= count )
				{
					// Unused layers: only their count part matters (the shader stops at the count)
					continue;
				}
				var l = PicassoEyeFrame.LayerAt( side, layer );
				attributes.Set( _layers[name], new Vector4( v[l + PicassoEyeFrame.Shape] + 64f * v[l + PicassoEyeFrame.MorphShape], v[l + PicassoEyeFrame.Count], v[l + PicassoEyeFrame.Radius], v[l + PicassoEyeFrame.Angle] * Radians ) );
				attributes.Set( _layers[name + 1], new Vector4( v[l + PicassoEyeFrame.Size], v[l + PicassoEyeFrame.Thickness], v[l + PicassoEyeFrame.LayerTurn] * Radians, v[l + PicassoEyeFrame.Detail] ) );
				attributes.Set( _layers[name + 2], Colour( v, l + PicassoEyeFrame.Colour, v[l + PicassoEyeFrame.Hue] * now ) );
				attributes.Set( _layers[name + 3], new Vector4( v[l + PicassoEyeFrame.Bend], v[l + PicassoEyeFrame.Spin] * Radians, v[l + PicassoEyeFrame.Morph], v[l + PicassoEyeFrame.Mirror] ) );
				attributes.Set( _layers[name + 4], new Vector4( v[l + PicassoEyeFrame.Pulse], v[l + PicassoEyeFrame.PulseRate], v[l + PicassoEyeFrame.Along], v[l + PicassoEyeFrame.OutlineEach] ) );
				// The gradient fill's second and third colours (w: set), hue-cycled with the first
				attributes.Set( _layers[name + 5], Colour( v, l + PicassoEyeFrame.Second, v[l + PicassoEyeFrame.Hue] * now ) );
				attributes.Set( _layers[name + 6], Colour( v, l + PicassoEyeFrame.Third, v[l + PicassoEyeFrame.Hue] * now ) );
			}
		}
	}

	static Vector4 Four( float[] v, int at ) => new Vector4( v[at], v[at + 1], v[at + 2], v[at + 3] );

	static Vector4 Rgb1( float[] v, int at ) => new Vector4( v[at], v[at + 1], v[at + 2], 1f );

	// A layer's colour, turned round the colour wheel by <paramref name="turns"/> (its hue cycle so far)
	static Vector4 Colour( float[] v, int at, float turns )
	{
		var r = v[at];
		var g = v[at + 1];
		var b = v[at + 2];
		if ( turns != 0f )
		{
			// Rotation about the grey axis (a hue turn keeping lightness)
			var angle = (turns - MathF.Floor( turns )) * MathF.PI * 2f;
			var cos = MathF.Cos( angle );
			var sin = MathF.Sin( angle );
			var k = (1f - cos) / 3f;
			var s = sin * 0.57735f;
			var nr = r * (cos + k) + g * (k - s) + b * (k + s);
			var ng = r * (k + s) + g * (cos + k) + b * (k - s);
			var nb = r * (k - s) + g * (k + s) + b * (cos + k);
			r = Math.Clamp( nr, 0f, 1f );
			g = Math.Clamp( ng, 0f, 1f );
			b = Math.Clamp( nb, 0f, 1f );
		}
		return new Vector4( r, g, b, v[at + 3] );
	}
}
