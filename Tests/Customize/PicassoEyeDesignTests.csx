/// <summary>
/// Engine-free checks of eye designs: every built-in design reads and comes back the same through its code, every
/// keyframable field finds itself by name and stays within its limits, a right-eye field gives the right eye its own,
/// blending lands on the other design, gradients sort, blend and drive, a design covers the whole eye and a white
/// blends between two colours (r18), traced paths as long as their limits read, and code mistakes are refused plainly
/// (shares: probe r12b/26).
/// </summary>
public static class PicassoEyeDesignTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Presets( failures );
		Fields( failures );
		Blend( failures );
		Gradients( failures );
		MoreShapes( failures );
		Paths( failures );
		Cover( failures );
		Mistakes( failures );
		return failures;
	}

	// Each built-in design reads, draws something, and its code written back reads to the same numbers
	static void Presets( List<string> failures )
	{
		var names = PicassoEyePresets.Names();
		if ( names.Count != PicassoEyePresets.Count() ) failures.Add( "Names() and Count() differ" );
		for ( int i = 0; i < PicassoEyePresets.Count(); i++ )
		{
			var name = PicassoEyePresets.NameOf( i );
			if ( name == "" || name.Length > 48 ) failures.Add( $"Design {i} has a bad name '{name}'" );
			for ( int j = 0; j < i; j++ )
				if ( string.Equals( PicassoEyePresets.NameOf( j ), name, StringComparison.OrdinalIgnoreCase ) ) failures.Add( $"'{name}' is listed twice" );
			var mistake = PicassoEyeDesigns.Mistake( PicassoEyePresets.CodeOf( i ) );
			if ( mistake != "" )
			{
				failures.Add( $"'{name}' doesn't read: {mistake}" );
				continue;
			}
			var eyes = PicassoEyeDesigns.Read( name );
			if ( eyes is null || !eyes.IsSet() || !eyes.NeedsShader() ) failures.Add( $"'{name}' reads as plain eyes" );
			if ( eyes is null ) continue;

			var again = PicassoEyeDesigns.FromCode( PicassoEyeDesigns.CodeOf( eyes ) );
			if ( again is null )
			{
				failures.Add( $"'{name}' written back doesn't read: " + PicassoEyeDesigns.CodeOf( eyes ) );
				continue;
			}
			var a = new PicassoEyeFrame();
			a.Load( eyes );
			var b = new PicassoEyeFrame();
			b.Load( again );
			if ( !a.Same( b ) ) failures.Add( $"'{name}' changed through its code:\n" + PicassoEyeDesigns.CodeOf( eyes ) );
		}
		if ( !PicassoEyePresets.Has( "  sharingan (THREE tomoe) " ) ) failures.Add( "A design's name in another case wasn't found" );
		if ( PicassoEyePresets.Has( "Not a design" ) ) failures.Add( "An unknown design was found" );
	}

	static void Fields( List<string> failures )
	{
		var count = PicassoEyeFields.Count();
		for ( int i = 0; i < count; i++ )
		{
			var name = PicassoEyeFields.NameOf( i );
			if ( PicassoEyeFields.IndexOf( name ) != i ) failures.Add( $"Field {i} '{name}' doesn't find itself" );
			if ( PicassoEyeFields.Least( i, 0 ) > PicassoEyeFields.Most( i, 0 ) ) failures.Add( $"'{name}' has its limits the wrong way round" );
		}
		if ( PicassoEyeFields.IndexOf( "LAYER10.Turn" ) < 0 ) failures.Add( "layer10.turn (any case) wasn't found" );
		foreach ( var bad in new string[] { "layer11.turn", "layer0.turn", "layer2.nothing", "iris", "", null, "right.blend" } )
			if ( PicassoEyeFields.IndexOf( bad ) >= 0 ) failures.Add( $"'{bad}' was taken as a field" );
		if ( !PicassoEyeFields.IsColour( PicassoEyeFields.IndexOf( "iris.inner" ) ) || PicassoEyeFields.Arity( PicassoEyeFields.IndexOf( "layer3.color" ) ) != 3 ) failures.Add( "Colours aren't 3 values" );
		if ( PicassoEyeFields.Most( PicassoEyeFields.IndexOf( "layer1.turn" ), 0 ) < 36000f ) failures.Add( "A turn can't rise far enough for a long spin" );
		if ( !PicassoEyeFields.IsDesign( PicassoEyeFields.IndexOf( "blend" ) ) ) failures.Add( "blend isn't the design field" );

		// Values land clamped where the shader reads them; a right field gives the right eye its own
		var frame = new PicassoEyeFrame();
		frame.Load( null );
		var drive = new PicassoEyeDrive();
		drive.Set( "pupil.size", 99f, 0f, 0f );
		drive.Set( "iris.inner", 1f, 0.5f, 0f );
		drive.Set( "right.layer2.size", 0.5f, 0f, 0f );
		drive.Set( "layer1.shape", 9.25f, 0f, 0f );
		drive.Set( "pupil.size", 2f, 0f, 0f );
		if ( drive.Set( "nothing.here", 1f, 0f, 0f ) ) failures.Add( "An unknown field was taken" );
		drive.ApplyFields( frame );
		var v = frame.Values;
		if ( v[PicassoEyeFrame.PupilSize] != 2f ) failures.Add( $"pupil.size set twice should hold the last value: {v[PicassoEyeFrame.PupilSize]}" );
		if ( v[PicassoEyeFrame.Inner] != 1f || v[PicassoEyeFrame.Inner + 1] != 0.5f || v[PicassoEyeFrame.Inner + 3] != 1f ) failures.Add( "iris.inner didn't set the colour and its flag" );
		if ( !frame.RightOwn || v[PicassoEyeFrame.LayerAt( 1, 1 ) + PicassoEyeFrame.Size] != 0.5f ) failures.Add( "A right field didn't give the right eye its own" );
		if ( v[PicassoEyeFrame.SideAt( 1 ) + PicassoEyeFrame.LayerCount] < 2f ) failures.Add( "Driving layer 2 didn't show it" );
		var l = PicassoEyeFrame.LayerAt( 0, 0 );
		if ( v[l + PicassoEyeFrame.Shape] != 9f || v[l + PicassoEyeFrame.MorphShape] != 10f || Math.Abs( v[l + PicassoEyeFrame.Morph] - 0.25f ) > 1e-5f ) failures.Add( "A fractional shape didn't morph into the next" );
		var clamp = new PicassoEyeFrame();
		PicassoEyeFields.Apply( clamp, PicassoEyeFields.IndexOf( "pupil.size" ), 99f, 0f, 0f );
		if ( clamp.Values[PicassoEyeFrame.PupilSize] != 6f ) failures.Add( "pupil.size wasn't kept to its most" );
		PicassoEyeFields.Apply( clamp, PicassoEyeFields.IndexOf( "glow.strength" ), float.NaN, 0f, 0f );
		if ( clamp.Values[PicassoEyeFrame.Glow + 3] != 0f ) failures.Add( "Not a number didn't read as the least" );
	}

	// Half way between two designs: numbers half way, a different shape morphing, a layer only one has fading
	static void Blend( List<string> failures )
	{
		var a = Design( "Look.EyeIris( \"#000000\", \"\" );\nLook.EyeLayer( \"tomoe\", 3, 0.6, 0.2, \"#000000\" );" );
		var b = Design( "Look.EyeIris( \"#ffffff\", \"\" );\nLook.EyeLayer( \"blade\", 3, 0.4, 0.4, \"#000000\" );\nLook.EyeLayer( \"ring\", 1, 0, 0.6, \"#000000\", 0.03 );" );
		if ( a is null || b is null )
		{
			failures.Add( "Blend designs didn't read" );
			return;
		}
		a.Mix( b, 0.5f );
		var v = a.Values;
		var l = PicassoEyeFrame.LayerAt( 0, 0 );
		if ( Math.Abs( v[PicassoEyeFrame.Inner] - 0.5f ) > 1e-4f ) failures.Add( $"The iris colour isn't half way: {v[PicassoEyeFrame.Inner]}" );
		if ( Math.Abs( v[l + PicassoEyeFrame.Radius] - 0.5f ) > 1e-4f || Math.Abs( v[l + PicassoEyeFrame.Size] - 0.3f ) > 1e-4f ) failures.Add( "A layer's numbers aren't half way" );
		if ( v[l + PicassoEyeFrame.MorphShape] != PicassoEyeShapes.IndexOf( "blade" ) || v[l + PicassoEyeFrame.Morph] != 0.5f ) failures.Add( "A different shape didn't morph half way" );
		if ( v[PicassoEyeFrame.LayerCount] != 2f || Math.Abs( v[PicassoEyeFrame.LayerAt( 0, 1 ) + PicassoEyeFrame.Colour + 3] - 0.5f ) > 1e-4f ) failures.Add( "A layer only the other has didn't fade in half way" );

		var anim = new PicassoEyeAnim();
		anim.Target = "Rinnegan";
		anim.Hold = 2f;
		anim.Blend = 1f;
		if ( anim.AmountAt( 1f ) != 0f || anim.AmountAt( 3.5f ) != 1f || Math.Abs( anim.AmountAt( 2.5f ) - 0.5f ) > 1e-4f ) failures.Add( "The look's animation doesn't hold, blend and stay" );
		anim.Loop = true;
		if ( anim.AmountAt( 6.5f ) > 0.01f ) failures.Add( $"A looping animation didn't come back: {anim.AmountAt( 6.5f )}" );
	}

	// Gradients: the iris's stops read, sort, pad and come back through code; a layer's fill reads and drives; two
	// gradients blend stop by stop
	static void Gradients( List<string> failures )
	{
		var code = "Look.EyeGradient( \"angular\", 30, \"#ff0000\", 1, \"#00ff00\", 0, \"#0000ff\", 0.5 );\nLook.EyeStreaks( 0.5, 24 );\n"
			+ "Look.EyeLayer( \"tomoe\", 3, 0.6, 0.15, \"#000000\" );\nLook.EyeLayerGradient( \"#ff0000\", \"#ffffff\", \"out\" );";
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null || eyes.Design is null )
		{
			failures.Add( "A gradient design didn't read: " + PicassoEyeDesigns.Mistake( code ) );
			return;
		}
		var design = eyes.Design;
		if ( design.GradientIndex() != 2 || design.StopCount() != 3 || design.GradientAngle != 30f || design.StreaksNow() != 0.5f || design.StreakScaleNow() != 24f )
			failures.Add( "Look.EyeGradient or EyeStreaks didn't read" );
		var layer = design.Layers[0];
		if ( layer.Colour2 != "#ff0000" || layer.Colour3 != "#ffffff" || layer.AlongIndex() != 1 ) failures.Add( "Look.EyeLayerGradient didn't read" );
		var again = PicassoEyeDesigns.FromCode( PicassoEyeDesigns.CodeOf( eyes ) );
		if ( again is null || again.Design is null || again.Design.StopCount() != 3 || again.Design.Layers[0].Colour3 != "#ffffff" || again.Design.Layers[0].Along != "out" )
			failures.Add( "A gradient didn't survive its code: " + PicassoEyeDesigns.CodeOf( eyes ) );

		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		var v = frame.Values;
		var s = PicassoEyeFrame.Stops;
		// Sorted by position: green 0, blue 0.5, red 1; the unused stops repeat red
		if ( v[s + 1] != 1f || v[s + 4 + 2] != 1f || v[s + 4 + 3] != 0.5f || v[s + 8] != 1f || v[s + 8 + 3] != 1f ) failures.Add( "The stops weren't sorted by position" );
		if ( v[s + 20] != 1f || v[s + 23] != 1f ) failures.Add( "The unused stops don't repeat the last" );
		if ( v[PicassoEyeFrame.Gradient] != 2f || v[PicassoEyeFrame.StopCount] != 3f ) failures.Add( "The gradient's kind or count didn't reach the frame" );
		var l = PicassoEyeFrame.LayerAt( 0, 0 );
		if ( v[l + PicassoEyeFrame.Second] != 1f || v[l + PicassoEyeFrame.Second + 3] != 1f || v[l + PicassoEyeFrame.Third + 1] != 1f || v[l + PicassoEyeFrame.Along] != 1f )
			failures.Add( "The layer's fill didn't reach the frame" );

		// Driving: a stop's colour keeps its position, a stop past the count shows; a third colour alone brings a second
		var plain = new PicassoEyeFrame();
		plain.Load( PicassoEyeDesigns.FromCode( "Look.EyeLayer( \"ring\", 1, 0, 0.5, \"#336699\", 0.05 );" ) );
		var stop = PicassoEyeFields.IndexOf( "gradient.stop2.color" );
		if ( stop < 0 || !PicassoEyeFields.IsColour( stop ) || PicassoEyeFields.IsColour( PicassoEyeFields.IndexOf( "gradient.stop2.position" ) ) ) failures.Add( "The stop fields aren't colour then position" );
		PicassoEyeFields.Apply( plain, PicassoEyeFields.IndexOf( "gradient.stop2.position" ), 0.7f, 0f, 0f );
		PicassoEyeFields.Apply( plain, stop, 1f, 0f, 0f );
		var pv = plain.Values;
		if ( pv[s + 4] != 1f || pv[s + 7] != 0.7f ) failures.Add( "Driving a stop's colour moved its position" );
		if ( pv[PicassoEyeFrame.StopCount] != 2f || pv[PicassoEyeFrame.Gradient] != 1f ) failures.Add( "Driving a stop didn't show a radial gradient" );
		PicassoEyeFields.Apply( plain, PicassoEyeFields.IndexOf( "layer1.color3" ), 1f, 1f, 1f );
		var pl = PicassoEyeFrame.LayerAt( 0, 0 );
		if ( pv[pl + PicassoEyeFrame.Third + 3] != 1f || pv[pl + PicassoEyeFrame.Second + 3] != 1f || Math.Abs( pv[pl + PicassoEyeFrame.Second + 2] - 0.6f ) > 0.01f )
			failures.Add( "A third colour alone didn't bring the first as the second" );

		// Two gradients blend stop by stop; a gradient only one has switches half way
		var a = Design( "Look.EyeGradient( \"radial\", 0, \"#000000\", 0, \"#000000\", 1 );" );
		var b = Design( "Look.EyeGradient( \"radial\", 0, \"#ffffff\", 0, \"#ffffff\", 0.5, \"#ffffff\", 1 );" );
		var none = Design( "Look.EyeIris( \"#ff0000\", \"\" );" );
		if ( a is null || b is null || none is null )
		{
			failures.Add( "Gradient blend designs didn't read" );
			return;
		}
		a.Mix( b, 0.5f );
		if ( Math.Abs( a.Values[s] - 0.5f ) > 1e-4f || a.Values[PicassoEyeFrame.StopCount] != 3f ) failures.Add( "Two gradients didn't blend half way" );
		none.Mix( b, 0.25f );
		if ( none.Values[PicassoEyeFrame.StopCount] != 0f ) failures.Add( "A gradient came in before half way" );
		none.Mix( b, 0.75f );
		if ( none.Values[PicassoEyeFrame.StopCount] != 3f ) failures.Add( "A gradient didn't come in past half way" );
	}

	// r16: a second shine, a layer outlined copy by copy, hatch and chord read and come back through their code
	static void MoreShapes( List<string> failures )
	{
		var code = "Look.EyeShine2( 0.1, 0.8, 225 );\nLook.EyeLayer( \"almond\", 3, 0, 0.9, \"#250000\", 0.03, 0, 0, 0.6, 90 );\nLook.EyeOutlineEach();\n"
			+ "Look.EyeLayer( \"hatch\", 1, 0, 0.5, \"#000000\", 0.02, 0, 0, 5 );\nLook.EyeLayer( \"chord\", 1, 0.2, 0.6, \"#ffffff\", 0, 0, 0.3 );";
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null || eyes.Design is null || eyes.Design.Layers.Count != 3 )
		{
			failures.Add( "r16 lines didn't read: " + PicassoEyeDesigns.Mistake( code ) );
			return;
		}
		var again = PicassoEyeDesigns.FromCode( PicassoEyeDesigns.CodeOf( eyes ) );
		if ( again is null || again.Design is null || again.Design.Shine2SizeNow() != 0.1f || !again.Design.Layers[0].OutlineEach || again.Design.Layers[1].Shape != "hatch" || again.Design.Layers[2].Shape != "chord" )
			failures.Add( "A second shine, outline each, hatch or chord didn't survive its code" );
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		if ( frame.Values[PicassoEyeFrame.Shine2Size] != 0.1f || frame.Values[PicassoEyeFrame.LayerAt( 0, 0 ) + PicassoEyeFrame.OutlineEach] != 1f ) failures.Add( "Shine2 or outline each didn't reach the frame" );
		if ( PicassoEyeFields.IndexOf( "shine2.angle" ) < 0 || PicassoEyeFields.IndexOf( "gradient.stop6.position" ) < 0 ) failures.Add( "shine2 fields or the last stop field are missing" );
	}

	// r17: traced paths read, clean, come back through code, take their channels, and draw inside-out right
	static void Paths( List<string> failures )
	{
		var square = "-0.5,-0.5 0.5,-0.5 0.5,0.5 -0.5,0.5 | -0.2,-0.2 0.2,-0.2 0.2,0.2 -0.2,0.2";
		if ( PicassoEyePath.Mistake( square ) != "" ) failures.Add( "A square with a hole didn't read: " + PicassoEyePath.Mistake( square ) );
		if ( PicassoEyePath.Clean( "0.12345,0 1,0  0,1.0" ) != "0.123,0 1,0 0,1" ) failures.Add( "A path wasn't written plainly: " + PicassoEyePath.Clean( "0.12345,0 1,0  0,1.0" ) );
		if ( PicassoEyePath.Mistake( "0,0 1,0" ) == "" || PicassoEyePath.Mistake( "0,0 1.5,0 0,1" ) == "" || PicassoEyePath.Mistake( "0,0 a,0 0,1" ) == "" ) failures.Add( "A bad path was taken" );
		var code = "Look.EyePath( \"#ff0000\", 3, 90, 0, \"" + square + "\" );\nLook.EyeMotion( 30 );\nLook.EyeLayer( \"ring\", 1, 0, 0.5, \"#000000\", 0.03 );\nLook.EyePath( \"#00ff00\", 1, 0, 0.02, \"0,0 0.5,0 0,0.5\" );";
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null || eyes.Design is null || eyes.Design.Layers.Count != 3 )
		{
			failures.Add( "EyePath lines didn't read: " + PicassoEyeDesigns.Mistake( code ) );
			return;
		}
		var again = PicassoEyeDesigns.FromCode( PicassoEyeDesigns.CodeOf( eyes ) );
		if ( again is null || again.Design is null || again.Design.Layers[0].Points != eyes.Design.Layers[0].Points || again.Design.Layers[0].Spin != 30f || again.Design.Layers[2].Thickness != 0.02f )
			failures.Add( "A path didn't survive its code: " + PicassoEyeDesigns.CodeOf( eyes ) );
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		if ( frame.Paths[0] != eyes.Design.Layers[0].Points || frame.Paths[1] != eyes.Design.Layers[2].Points || frame.Paths[2] != "" ) failures.Add( "The paths didn't take their channels" );
		if ( frame.Values[PicassoEyeFrame.LayerAt( 0, 2 ) + PicassoEyeFrame.Detail] != 1f || frame.Values[PicassoEyeFrame.LayerAt( 0, 0 ) + PicassoEyeFrame.Shape] != PicassoEyeLayer.PathShape ) failures.Add( "A path layer's shape or channel is wrong" );
		var many = "";
		for ( int i = 0; i < 4; i++ ) many += "Look.EyePath( \"#000000\", 1, 0, 0, \"0,0 0.5,0 0,0.5\" );\n";
		Mistake( failures, many, "at most 3 paths" );
		Mistake( failures, "Look.EyeLayer( \"path\", 1, 0, 1, \"#000000\" );", "Look.EyePath" );

		// The square with a hole: inside the ring is inside (above 128), the hole and the far corner are outside
		var rgba = new byte[PicassoEyePathRaster.Size * PicassoEyePathRaster.Size * 4];
		var raster = new PicassoEyePathRaster();
		raster.Begin( square, rgba, 1 );
		var rounds = 0;
		while ( !raster.Work( 64 ) && rounds < 10000 ) rounds++;
		var n = PicassoEyePathRaster.Size;
		var ring = rgba[((n / 2) * n + (int)(n * 0.33f)) * 4 + 1];
		var hole = rgba[((n / 2) * n + n / 2) * 4 + 1];
		var corner = rgba[1];
		if ( ring <= 128 || hole >= 128 || corner != 0 ) failures.Add( $"The path's picture is wrong: ring {ring}, hole {hole}, corner {corner}" );
	}

	// r18: Look.EyeCover and a white of two colours read, reach the frame, survive their code and blend; a path of 256
	// points (far past the code's usual 256-character texts) reads
	static void Cover( List<string> failures )
	{
		var code = "Look.EyeIris( \"#ffcc00\", \"#ffcc00\", 0, 1, 0 );\nLook.EyeCover( true );\nLook.EyeWhite( \"#ff0000\", \"paint\", \"#200000\" );\n"
			+ "Look.EyeSide( \"right\" );\nLook.EyeIris( \"#00ccff\", \"#00ccff\", 0, 1, 0 );\nLook.EyeWhite( \"#ffffff\", \"tint\" );";
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null || eyes.Design is null || eyes.Right is null )
		{
			failures.Add( "EyeCover or a two-colour EyeWhite didn't read: " + PicassoEyeDesigns.Mistake( code ) );
			return;
		}
		if ( !eyes.Design.Cover || eyes.Design.White2 != "#200000" || !eyes.Design.WhitePaint ) failures.Add( "EyeCover or the white's second colour didn't land on the design" );
		if ( eyes.Right.Cover || eyes.Right.White2 != "" ) failures.Add( "The right eye took the left's cover or second white" );
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		var v = frame.Values;
		var right = PicassoEyeFrame.SideAt( 1 );
		if ( v[PicassoEyeFrame.Cover] != 1f || v[PicassoEyeFrame.White2 + 3] != 1f || Math.Abs( v[PicassoEyeFrame.White2] - 32f / 255f ) > 0.01f )
			failures.Add( "The frame lacks the cover or the white's second colour" );
		if ( v[right + PicassoEyeFrame.Cover] != 0f || v[right + PicassoEyeFrame.White2 + 3] != 0f ) failures.Add( "The right eye's frame covers or has a second white" );
		var again = PicassoEyeDesigns.FromCode( PicassoEyeDesigns.CodeOf( eyes ) );
		var back = new PicassoEyeFrame();
		if ( again is not null ) back.Load( again );
		if ( again is null || !frame.Same( back ) ) failures.Add( "A covering design didn't survive its code: " + PicassoEyeDesigns.CodeOf( eyes ) );
		var plain = new PicassoEyeFrame();
		plain.Load( PicassoEyeDesigns.FromCode( "Look.EyeIris( \"#ffcc00\", \"#ffcc00\", 0, 1, 0 );" ) );
		plain.Mix( frame, 0.5f );
		if ( Math.Abs( plain.Values[PicassoEyeFrame.Cover] - 0.5f ) > 1e-5f ) failures.Add( $"Half way into a covering design should cover half: {plain.Values[PicassoEyeFrame.Cover]}" );
		Mistake( failures, "Look.EyeWhite( \"#ff0000\", \"paint\", \"red\" );", "#rrggbb" );
		Mistake( failures, "Look.EyeCover();", "Look.EyeCover( true or false )" );

		// 256 points in three contours, three decimals each: about 3500 characters in one text
		var path = "";
		var sizes = new int[] { 96, 96, 64 };
		for ( int c = 0; c < sizes.Length; c++ )
		{
			if ( c > 0 ) path += " | ";
			for ( int p = 0; p < sizes[c]; p++ )
			{
				var turn = p * 2f * MathF.PI / sizes[c];
				var reach = 0.45f - 0.12f * c;
				path += (p > 0 ? " " : "") + Thousandths( -0.123f + reach * MathF.Cos( turn ) ) + "," + Thousandths( -0.045f + reach * MathF.Sin( turn ) );
			}
		}
		var longCode = "Look.EyePath( \"#000000\", 3, 0, 0, \"" + path + "\" );";
		if ( path.Length <= 3000 ) failures.Add( $"The long path test's text is only {path.Length} characters" );
		var mistake = PicassoEyeDesigns.Mistake( longCode );
		if ( mistake != "" ) failures.Add( $"A path of 256 points ({path.Length} characters) doesn't read: {mistake}" );
		if ( PicassoEyePath.Mistake( path + new string( ' ', PicassoEyePath.MostText ) ) == "" ) failures.Add( "A path text past its most was taken" );
	}

	// A number written with exactly three decimals ("-0.120")
	static string Thousandths( float value )
	{
		var t = (int)MathF.Round( value * 1000f );
		var whole = Math.Abs( t ) / 1000;
		var rest = Math.Abs( t ) % 1000;
		return (t < 0 ? "-" : "") + whole + "." + rest.ToString().PadLeft( 3, '0' );
	}

	static PicassoEyeFrame Design( string code )
	{
		var eyes = PicassoEyeDesigns.FromCode( code );
		if ( eyes is null ) return null;
		var frame = new PicassoEyeFrame();
		frame.Load( eyes );
		return frame;
	}

	static void Mistakes( List<string> failures )
	{
		var many = "";
		for ( int i = 0; i < 11; i++ ) many += "Look.EyeLayer( \"dot\", 1, 0, 0.1, \"#000000\" );\n";
		Mistake( failures, many, "at most 10 layers" );
		Mistake( failures, "Look.EyeLayer( \"teapot\", 1, 0, 0.1, \"#000000\" );", "No eye shape" );
		Mistake( failures, "Look.EyeLayer( \"dot\", 2.5, 0, 0.1, \"#000000\" );", "whole number" );
		Mistake( failures, "Look.EyeLayer( \"dot\", 1, 0, 0.1, \"black\" );", "#rrggbbaa" );
		Mistake( failures, "Look.EyePupil( \"square\" );", "No pupil shape" );
		Mistake( failures, "Look.EyeMotion( 30 );", "goes after a Look.EyeLayer" );
		Mistake( failures, "Look.EyeAnim( \"Nowhere\" );", "No eye design" );
		Mistake( failures, "Look.EyeSide( \"left\" );", "\"both\"" );
		Mistake( failures, "Look.EyeSide( \"right\" );\nLook.Eyes( \"#ff0000\", 1, 1 );", "both eyes'" );
		Mistake( failures, "Look.EyeIris( \"#ff0000\" );", "Takes 2 to 5 values" );
		Mistake( failures, "Look.EyeGradient( \"radial\", 0, \"#ff0000\", 0 );", "2 to 6 colours" );
		Mistake( failures, "Look.EyeGradient( \"radial\", 0, \"#ff0000\", 0, \"#00ff00\" );", "2 to 6 colours" );
		Mistake( failures, "Look.EyeGradient( \"spiral\", 0, \"#ff0000\", 0, \"#00ff00\", 1 );", "\"radial\", \"angular\" or \"linear\"" );
		Mistake( failures, "Look.EyeLayerGradient( \"#ff0000\" );", "goes after a Look.EyeLayer" );
		Mistake( failures, "Look.EyeLayer( \"dot\", 1, 0, 0.1, \"#000000\" );\nLook.EyeLayerGradient( \"out\" );", "fades into" );
		Mistake( failures, "Look.EyeLayer( \"dot\", 1, 0, 0.1, \"#000000\" );\nLook.EyeLayerGradient( \"#ff0000\", \"sideways\" );", "\"along\" each copy" );
		Mistake( failures, "Look.EyeLayer( \"dot\", 1, 1.2, 0.1, \"#000000\" );", "goes from 0 to 1" );
	}

	static void Mistake( List<string> failures, string code, string expected )
	{
		var mistake = PicassoEyeDesigns.Mistake( code );
		if ( !mistake.Contains( expected ) ) failures.Add( $"'{code}' should be a mistake with '{expected}', got '{mistake}'" );
	}
}
