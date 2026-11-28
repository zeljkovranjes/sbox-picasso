/// <summary>
/// Engine-free checks of batch 3 of the effect-code additions: the shared beat (tempo caps, phase and count from the
/// clock, one OnBeat a new beat and no catching up, alike for two machines); pixel pictures (rows read, colours,
/// clear pixels, size caps, the same key for the same picture, 4 an effect); mirror and radial copies (counts held to
/// 8, places turned and mirrored); morphing (points, ends, once a frame); the body's dissolve (its timeline, the overlay
/// taken over and given back); and every new name compiles, builds, clamps and reads back. <see cref="Run"/> returns
/// the failures.
/// </summary>
public static class PicassoFxShowtimeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Beats( failures );
		Pixels( failures );
		Copies( failures );
		Morphs( failures );
		Fades( failures );
		Names( failures );
		return failures;
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	static void Beats( List<string> failures )
	{
		var beat = new PicassoFxBeat();
		beat.SetTempo( 1000f );
		if ( beat.Tempo != PicassoFxCaps.MostTempo ) failures.Add( "beat: tempo not held to its most" );
		beat.SetTempo( 1f );
		if ( beat.Tempo != PicassoFxCaps.LeastTempo ) failures.Add( "beat: tempo not held to its least" );
		beat.SetTempo( float.NaN );
		if ( beat.Tempo != PicassoFxCaps.LeastTempo ) failures.Add( "beat: NaN changed the tempo" );
		beat.SetTempo( 120f );
		if ( beat.Count( 10.0 ) != 20 ) failures.Add( $"beat: 10 s at 120 is {beat.Count( 10.0 )} beats, not 20" );
		if ( !Near( beat.Phase( 10.25 ), 0.5f, 0.001f ) ) failures.Add( "beat: phase a quarter second in at 120 isn't a half" );
		if ( beat.Due( 10.1 ) ) failures.Add( "beat: the first frame fired" );
		if ( beat.Due( 10.2 ) ) failures.Add( "beat: fired within one beat" );
		if ( !beat.Due( 10.6 ) ) failures.Add( "beat: a new beat didn't fire" );
		if ( !beat.Due( 30.0 ) || beat.Due( 30.01 ) ) failures.Add( "beat: a long frame didn't fire once (or caught up)" );
		var other = new PicassoFxBeat();
		other.SetTempo( 120f );
		if ( other.Count( 1234.567 ) != beat.Count( 1234.567 ) || other.Phase( 1234.567 ) != beat.Phase( 1234.567 ) ) failures.Add( "beat: two machines differ on the same clock" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "Beat.Tempo( 60 );\nvar beats = 0;\nvar phase = 0;\nvoid OnBeat( float b )\n{\n\tbeats = beats + 1;\n}\nvoid OnUpdate( float dt )\n{\n\tphase = Beat.Phase();\n\tif ( Beat.Count() < 0 ) Print( \"negative\" );\n}\n", "beat script" );
		if ( m is not null && m.Extras.Shows.Beat.Tempo != 60f ) failures.Add( "beat: Beat.Tempo wasn't kept" );
	}

	static void Pixels( List<string> failures )
	{
		var p = new PicassoFxPixels();
		if ( !p.Read( new List<string> { "..8", "f.A", "x" } ) ) failures.Add( "pixels: didn't read" );
		if ( p.Width != 3 || p.Height != 3 ) failures.Add( $"pixels: {p.Width} by {p.Height}, not 3 by 3" );
		if ( p.Cells[0] != -1 || p.Cells[2] != 8 || p.Cells[3] != 15 || p.Cells[5] != 10 || p.Cells[6] != -1 || p.Cells[8] != -1 ) failures.Add( "pixels: colours read wrong" );
		var same = new PicassoFxPixels();
		same.Read( new List<string> { "..8", "f.a", "x" } );
		if ( same.Key != p.Key ) failures.Add( "pixels: the same picture gave another key" );
		if ( new PicassoFxPixels().Read( new List<string> { "...", "  " } ) ) failures.Add( "pixels: a clear picture read" );
		var wide = new List<string>();
		for ( int i = 0; i < 40; i++ ) wide.Add( new string( '7', 50 ) );
		var big = new PicassoFxPixels();
		big.Read( wide );
		if ( big.Width != PicassoFxPixels.MostSide || big.Height != PicassoFxPixels.MostSide ) failures.Add( "pixels: bigger than the cap" );
		if ( PicassoFxPixels.Palette( 7 ).a != 1f || PicassoFxPixels.Palette( 99 ).a != 0f ) failures.Add( "pixels: palette wrong" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var s = Sprite();\ns.Picture = Pixels( \"8.8\", \".8.\" );\nvar a = Pixels( \"1\" );\nvar b = Pixels( \"2\" );\nvar c = Pixels( \"3\" );\nvar d = Pixels( \"4\" );\nvar e = Pixels( \"5\" );\n", "pixels script" );
		if ( m is not null )
		{
			var layer = m.Effect.Layers[0];
			if ( layer.Extras.Pixels is null || layer.Picture != PicassoFxLibrary.PictureOfShape ) failures.Add( "pixels: Picture didn't take them" );
			if ( m.Printed.Count == 0 ) failures.Add( "pixels: a fifth picture wasn't refused" );
		}
		Faults( failures, library, "var s = Sprite();\ns.Picture = Pixels( \"...\" );\n", "an empty pixel picture" );
		Faults( failures, library, "var l = Light();\nl.Picture = Pixels( \"8\" );\n", "pixels on a light" );
	}

	static void Copies( List<string> failures )
	{
		if ( PicassoFxCopies.Count( false, 1 ) != 1 || PicassoFxCopies.Count( true, 1 ) != 2 || PicassoFxCopies.Count( false, 20 ) != PicassoFxCaps.MostCopies || PicassoFxCopies.Count( true, 20 ) != PicassoFxCaps.MostCopies )
			failures.Add( "copies: counts not held to the cap" );
		var place = new Vector3( 10f, 20f, 30f );
		var facing = Rotation.Identity;
		var at = place + new Vector3( 0f, 5f, 0f );
		var same = PicassoFxCopies.Place( at, place, facing, 0, true, 4 );
		if ( (same - at).Length > 0.001f ) failures.Add( "copies: copy 0 moved" );
		// A quarter turn round the out axis (x): +y goes to +z
		var turned = PicassoFxCopies.Place( at, place, facing, 1, false, 4 );
		if ( (turned - (place + new Vector3( 0f, 0f, 5f ))).Length > 0.01f ) failures.Add( $"copies: a radial copy is at {turned - place}" );
		// Mirrored left to right (y)
		var mirrored = PicassoFxCopies.Place( at, place, facing, 4, true, 4 );
		if ( (mirrored - (place + new Vector3( 0f, -5f, 0f ))).Length > 0.01f ) failures.Add( $"copies: a mirrored copy is at {mirrored - place}" );
	}

	static void Morphs( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var a = Shapes.Circle;\nvar b = Shapes.Star5;\nvar s = Shape();\ns.Morph( a, b, 0 );\nvar line = Draw( s );\n", "morph" );
		if ( m is null ) return;
		var s = (PicassoFxShape)m.Effect.Layers[0].Shape;
		if ( s.PointCount != PicassoFxCaps.MorphPoints || s.StrokeCount != 1 || s.StrokeKinds[0] != PicassoFxShape.Loop ) failures.Add( $"morph: {s.PointCount} points in {s.StrokeCount} strokes" );
		var version = s.Version;
		var morph = m.Extras.Shows.Morph;
		var circle = new PicassoFxShape();
		circle.Id = 900;
		circle.Circle( 1f, 32 );
		var star = new PicassoFxShape();
		star.Id = 901;
		star.Star( 5, 1f, 0.4f );
		var target = new PicassoFxShape();
		target.Id = 902;
		morph.Build( target, circle, star, 0.5f, 1f );
		var built = target.Version;
		morph.Build( target, circle, star, 0.9f, 1f );
		if ( target.Version != built ) failures.Add( "morph: rebuilt twice in a frame" );
		morph.Build( target, circle, star, 0.9f, 2f );
		if ( target.Version == built ) failures.Add( "morph: not rebuilt on the next frame" );
		Faults( failures, library, "var s = Shape();\ns.Morph( s, Shapes.Circle, 0.5 );\n", "a shape morphed from itself" );
		Faults( failures, library, "var s = Shape();\ns.Morph( 3, Shapes.Circle, 0.5 );\n", "morph from a number" );
		if ( version == 0 ) failures.Add( "morph: never built" );
	}

	static void Fades( List<string> failures )
	{
		var f = new PicassoFxBodyFade();
		f.Start( false, 1f, 0f );
		if ( f.BodyHidden || !Near( f.Amount, 1f, 0.001f ) ) failures.Add( "fade: dissolving didn't start covered with the body shown" );
		f.Step( 0.5f );
		if ( !f.BodyHidden || f.Amount >= 1f || f.Amount <= 0f ) failures.Add( "fade: halfway through dissolving is wrong" );
		f.Step( 2f );
		if ( !f.BodyHidden || f.Drives || f.Kind != PicassoFxBodyFade.None ) failures.Add( "fade: a dissolved body came back" );
		f.Start( true, 100f, 2f );
		f.Step( 2f + PicassoFxCaps.FadeMostSeconds + 0.01f );
		if ( f.BodyHidden || f.Drives ) failures.Add( "fade: materialising didn't end within the cap with the body shown" );
		f.Start( false, 1f, 10f );
		f.Reset();
		if ( f.BodyHidden || f.Drives ) failures.Add( "fade: reset left the body hidden" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "Body.Overlay = \"rim\";\nBody.Dissolve( 1 );\n", "dissolve" );
		if ( m is null ) return;
		var overlay = m.Effect.Overlay;
		if ( overlay.Look != PicassoFxOverlay.Dissolve ) failures.Add( "fade: the overlay wasn't taken over" );
		m.Effect.T = 5f;
		m.Extras.Shows.StepFade();
		if ( overlay.Look != PicassoFxOverlay.Rim ) failures.Add( "fade: the script's overlay wasn't given back" );
		if ( !m.Extras.Shows.Fade.BodyHidden ) failures.Add( "fade: the body came back after dissolving" );
		Faults( failures, library, "var s = Sprite();\ns.Dissolve( 1 );\n", "a sprite layer dissolved" );
	}

	static void Names( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var s = Sprite();\ns.Mirror = true;\ns.Radial = 30;\ns.Lights = 9;\ns.Blend = Blend.Alpha;\nif ( !s.Mirror || s.Radial != 8 || s.Lights != 4 || s.Blend != Blend.Alpha ) Print( \"read\" );\nvar t2 = Trail();\nt2.Blend = Blend.Additive;\nvar e = Player.Emote;\nvar d = Player.AimDirection;\n", "names" );
		if ( m is not null )
		{
			if ( m.Printed.Count > 0 ) failures.Add( "names: " + m.Printed[0] );
			var x = m.Effect.Layers[0].Extras;
			if ( x.CopyCount != PicassoFxCaps.MostCopies || x.Turns != 4 ) failures.Add( $"names: mirror with radial 8 draws {x.CopyCount} copies" );
			if ( x.Adds( false ) ) failures.Add( "names: Blend.Alpha still adds" );
			if ( m.Extras.Wearer.WantsAim ) failures.Add( "names: aim looked for without AimPoint" );
		}
		var aim = Machine( failures, library, "var p = Player.AimPoint;\n", "aim" );
		if ( aim is not null && !aim.Extras.Wearer.WantsAim ) failures.Add( "names: AimPoint didn't ask for the aim" );
		Faults( failures, library, "var l = Light();\nl.Mirror = true;\n", "a light mirrored" );
		Faults( failures, library, "var s = Sprite();\ns.Blend = 3;\n", "Blend from a number" );
		Faults( failures, library, "var d = Draw( Shapes.Circle );\nd.Blend = Blend.Alpha;\n", "a drawn shape blended" );
	}

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood && new PicassoFxMachine( library, program, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( $"{what}: built, but should have faulted" );
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( !m.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults at line {m.FaultLine}: {m.Fault}" );
			return null;
		}
		return m;
	}
}
