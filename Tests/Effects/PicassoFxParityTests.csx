/// <summary>
/// Engine-free checks of beams, afterimages, rhythms, When, held keys, the face and the body overlay: the new names
/// compile and build, their defaults, their clamps (and the caps they're held to), the shows (presets) compile and
/// build, OnChat isn't offered (scripts can't hear chat), and the shared totals.
/// </summary>
public static class PicassoFxParityTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var library = new PicassoFxLibrary();
		var compiler = new PicassoFxCompiler( library );

		// Names compile and build, with the layers they make
		var effect = Build( compiler, library, failures, "names",
			"var b = Beam();\nb.ToJoint = Joint.RightHand;\nvar g = Ghost();\ng.Every = 0.2;\nvar s = Sprite();\ns.Rhythm = Rhythm.Pulse;\ns.ColorMode = ColorMode.Mix;\ns.Palette = new[] { Color.Red, Color.Blue };\ns.Align = Align.Ground;\ns.When = When.OnJump;\ns.Burst = 10;\ns.ShowFor = 1;\ns.Picture = Shapes.Slash( 120, 0.3 );\nFace.Set( \"smile\", 1 );\nBody.Overlay = \"rim\";\nvoid OnHurt( Hurt h ) { }\nvoid OnLand( Land l ) { }\nvoid OnFootstep( Step s ) { }\nvoid OnKeyUp( string k ) { }\nvoid OnIdle( float seconds ) { }" );
		if ( effect is not null )
		{
			if ( effect.Layers.Count != 3 ) failures.Add( "Beam, Ghost and Sprite didn't make three layers" );
			else
			{
				if ( effect.Layers[0].Kind != PicassoFxLayer.KindBeam || effect.Layers[1].Kind != PicassoFxLayer.KindGhost ) failures.Add( "Beam or Ghost made the wrong kind" );
				if ( effect.Layers[0].ToJointId != PicassoFxJoints.RightHand ) failures.Add( "ToJoint wasn't kept" );
				var s = effect.Layers[2];
				if ( s.RhythmId != PicassoFxLibrary.RhythmPulse || s.ColourMode != PicassoFxLibrary.ColorModeMix || s.PaletteCount != 2 ) failures.Add( "Rhythm, ColorMode or Palette wasn't kept" );
				if ( s.AlignId != PicassoFxLibrary.AlignGround || s.WhenId != PicassoFxWhen.OnJump || s.Burst != 10 ) failures.Add( "Align, When or Burst wasn't kept" );
				if ( s.Picture != PicassoFxLibrary.PictureOfShape || s.PictureShape is null ) failures.Add( "A shape didn't become the picture" );
			}
			if ( effect.Face.Get( "smile" ) != 1f ) failures.Add( "Face.Set wasn't kept" );
			if ( effect.Overlay.Look != PicassoFxOverlay.Rim ) failures.Add( "Body.Overlay wasn't kept" );
		}

		var program = compiler.Compile( "void OnHurt( Hurt h ) { }\nvoid OnLand( Land l ) { }\nvar g = Sprite();" );
		if ( !program.ObjectEvents.Contains( "OnHurt" ) || !program.ObjectEvents.Contains( "OnLand" ) ) failures.Add( "Typed event forms weren't recorded" );
		if ( compiler.Compile( "void OnHurt( string part, float damage ) { }\nvar g = Sprite();" ).ObjectEvents.Count != 0 ) failures.Add( "The old OnHurt form was taken as typed" );

		// OnChat isn't offered: scripts can't hear the game's chat
		if ( library.Events.ContainsKey( "OnChat" ) ) failures.Add( "OnChat is offered, but nothing can call it" );

		// Defaults
		var beam = new PicassoFxLayer( PicassoFxLayer.KindBeam );
		if ( beam.Keep != PicassoFxLayer.BeamPoints || beam.ComesFrom != PicassoFxLibrary.ComesFromLine ) failures.Add( "A beam's defaults are wrong" );
		var ghost = new PicassoFxLayer( PicassoFxLayer.KindGhost );
		if ( ghost.Copies != PicassoFxCaps.GhostCopiesPerEffect || !ghost.OnlyWhenMoving ) failures.Add( "A ghost's defaults are wrong" );
		var sprite = new PicassoFxLayer( PicassoFxLayer.KindSprite );
		if ( sprite.RhythmId != PicassoFxLibrary.RhythmSteady || sprite.WhenId != PicassoFxWhen.Always || sprite.AlignId != PicassoFxLibrary.AlignCamera ) failures.Add( "A sprite's new fields aren't off by default" );

		// Clamps
		beam.SetSize( 100f );
		if ( beam.Size > PicassoFxCaps.BeamMostWidth ) failures.Add( "A beam got wider than its cap" );
		beam.SetKeep( 1000f );
		if ( beam.Keep > PicassoFxCaps.BeamMostSegments + 1 ) failures.Add( "A beam got more points than its cap" );
		ghost.SetLifetime( 60f );
		if ( ghost.Lifetime > PicassoFxCaps.GhostMostSeconds ) failures.Add( "An afterimage lived past its cap" );
		ghost.SetCopies( 99f );
		if ( ghost.Copies > PicassoFxCaps.GhostCopiesPerEffect ) failures.Add( "Too many afterimage copies" );
		ghost.SetEvery( 0f );
		if ( ghost.Every < 1f / PicassoFxCaps.GhostsMadePerSecond ) failures.Add( "Afterimages could come faster than their cap" );
		sprite.SetRhythmSpeed( 100f );
		if ( sprite.RhythmSpeed > PicassoFxCaps.MostRhythmSpeed ) failures.Add( "A rhythm ran faster than 300 a minute" );
		sprite.SetRhythmSpeed( float.NaN );
		if ( !float.IsFinite( sprite.RhythmSpeed ) ) failures.Add( "A NaN rhythm speed got through" );
		sprite.SetBurst( 9999f );
		if ( sprite.Burst > PicassoFxLayer.MaxBurst ) failures.Add( "A burst passed its cap" );

		// Five beams and two ghost layers are refused
		Refused( compiler, library, failures, "five beams", "var a = Beam();\nvar b = Beam();\nvar c = Beam();\nvar d = Beam();\nvar e = Beam();" );
		Refused( compiler, library, failures, "two ghosts", "var a = Ghost();\nvar b = Ghost();" );

		// A pulse never swings brightness faster than 3 times a second, however fast its beat
		sprite.RhythmId = PicassoFxLibrary.RhythmPulse;
		sprite.SetRhythmSpeed( PicassoFxCaps.MostRhythmSpeed );
		var swings = 0;
		var rising = false;
		var last = -1f;
		for ( int i = 0; i <= 1000; i++ )
		{
			PicassoFxLook.Rhythm( sprite, i / 1000f );
			var up = sprite.LookBright > last;
			if ( i > 0 && up && !rising ) swings++;
			rising = up;
			last = sprite.LookBright;
		}
		if ( swings > PicassoFxCaps.MostFlashesPerSecond + 1 ) failures.Add( $"A pulse swung {swings} times in a second" );

		// When: a moment shows the layer for ShowFor, a state while it holds
		var e = new PicassoFxEffect();
		var shown = new PicassoFxLayer( PicassoFxLayer.KindLight );
		shown.WhenId = PicassoFxWhen.OnJump;
		shown.SetShowFor( 1f );
		e.T = 5f;
		PicassoFxLook.Show( shown, e, 0, Vector3.Zero, 0.016f );
		if ( shown.Shown != 0f ) failures.Add( "A moment layer showed before its moment" );
		e.Happened( PicassoFxWhen.OnJump );
		PicassoFxLook.Show( shown, e, 0, Vector3.Zero, 0.016f );
		e.Moments = 0;
		e.T = 5.5f;
		PicassoFxLook.Show( shown, e, 0, Vector3.Zero, 0.016f );
		if ( shown.Shown != 1f ) failures.Add( "A moment layer didn't show for its ShowFor" );
		e.T = 6.5f;
		PicassoFxLook.Show( shown, e, 0, Vector3.Zero, 0.016f );
		if ( shown.Shown != 0f ) failures.Add( "A moment layer showed past its ShowFor" );
		e.Feet = PicassoFxWhen.LeftFoot;
		e.Happened( PicassoFxWhen.OnFootstep );
		if ( !PicassoFxWhen.Happened( PicassoFxWhen.OnFootstep, e, PicassoFxJoints.LeftFoot ) || PicassoFxWhen.Happened( PicassoFxWhen.OnFootstep, e, PicassoFxJoints.RightFoot ) ) failures.Add( "A step counted on the wrong foot" );

		// Held keys: down, held for, let go; no news for 10 s lets go by itself; only a to z and 0 to 9
		var keys = new PicassoFxKeys();
		keys.Down( "G", 1f );
		if ( !keys.Held( "g" ) || keys.HeldFor( "g", 3f ) != 2f ) failures.Add( "A held key wasn't held for its time" );
		keys.Expire( 1f + PicassoFxKeys.ReleaseSeconds - 0.5f );
		if ( !keys.Held( "g" ) ) failures.Add( "A held key let go too soon" );
		keys.Expire( 1f + PicassoFxKeys.ReleaseSeconds + 0.5f );
		if ( keys.Held( "g" ) || keys.AnyHeld ) failures.Add( "A key with no news didn't let go after 10 seconds" );
		keys.Down( "5", 0f );
		keys.Up( "5" );
		if ( keys.Held( "5" ) ) failures.Add( "A key let go was still held" );
		if ( PicassoFxKeys.SlotOf( "shift" ) >= 0 || PicassoFxKeys.SlotOf( "" ) >= 0 || PicassoFxKeys.SlotOf( null ) >= 0 ) failures.Add( "A key that isn't a letter or number had a slot" );

		// Face: 8 shapes at most, eased (no jump), back to 0 on Reset
		var face = new PicassoFxFace();
		for ( int i = 0; i < PicassoFxFace.Most; i++ )
			if ( !face.Set( "shape" + i, 1f ) ) failures.Add( "A face shape within the cap was refused" );
		if ( face.Set( "one too many", 1f ) ) failures.Add( "A ninth face shape was taken" );
		face.Step( 0.016f );
		if ( face.Shown[0] <= 0f || face.Shown[0] > PicassoFxFace.MostChange * 0.016f + 0.0001f ) failures.Add( "A face shape jumped instead of easing" );
		face.Reset();
		if ( face.Get( "shape0" ) != 0f ) failures.Add( "Face.Reset didn't clear the targets" );

		// Overlay: off by default, eased, a bad colour turns it off
		var overlay = new PicassoFxOverlay();
		if ( overlay.Drawn ) failures.Add( "An overlay drew before it was set" );
		overlay.SetLook( PicassoFxOverlay.LookNamed( "hologram" ) );
		overlay.Step( 0.016f );
		if ( !overlay.Drawn || overlay.Shown >= 1f ) failures.Add( "An overlay didn't ease in" );
		overlay.SetColour( new Color( float.NaN, 0f, 0f, 1f ) );
		if ( overlay.Look != PicassoFxOverlay.Off ) failures.Add( "A NaN overlay colour didn't turn it off" );

		// The remote totals: beams, afterimages and overlays, scaled by the host's level, refilled each frame
		var caps = new PicassoFxCaps();
		caps.Reset();
		var overlays = 0;
		while ( caps.TakeOverlay() && overlays < 1000 ) overlays++;
		if ( overlays != PicassoFxCaps.RemoteOverlays ) failures.Add( $"{overlays} remote overlays drew, not {PicassoFxCaps.RemoteOverlays}" );
		var beams = 0;
		while ( caps.TakeBeam() && beams < 1000 ) beams++;
		if ( beams != PicassoFxCaps.RemoteBeams ) failures.Add( $"{beams} remote beams drew, not {PicassoFxCaps.RemoteBeams}" );
		if ( caps.TakeGhosts( 1000 ) != PicassoFxCaps.RemoteGhosts ) failures.Add( "Remote afterimages passed their total" );
		caps.Use( 2f );
		caps.Reset();
		if ( caps.TakeGhosts( 1000 ) != PicassoFxCaps.RemoteGhosts * 2 ) failures.Add( "The host's level didn't scale the afterimage total" );

		// Surfaces: words only, never a path
		if ( PicassoFxStep.SurfaceOf( "surfaces/grass_dirt.surface" ) != "dirt" && PicassoFxStep.SurfaceOf( "surfaces/grass_dirt.surface" ) != "grass" ) failures.Add( "A grass surface wasn't a word from the list" );
		if ( PicassoFxStep.SurfaceOf( "materials/x/y.surface" ) != "other" || PicassoFxStep.SurfaceOf( "" ) != "" ) failures.Add( "An unknown surface wasn't other" );

		// The showpieces compile and build
		var presets = new PicassoEffectPresets();
		var shows = 0;
		foreach ( var preset in presets.All )
		{
			if ( preset.Category != "Showpieces" ) continue;
			shows++;
			Build( compiler, library, failures, preset.Name, preset.Source );
		}
		if ( shows < 15 ) failures.Add( $"Only {shows} showpieces" );

		return failures;
	}

	static PicassoFxEffect Build( PicassoFxCompiler compiler, PicassoFxLibrary library, List<string> failures, string what, string source )
	{
		var program = compiler.Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}

		var effect = new PicassoFxEffect();
		var machine = new PicassoFxMachine( library, program, effect );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults at line {machine.FaultLine}: {machine.Fault}" );
			return null;
		}
		return effect;
	}

	static void Refused( PicassoFxCompiler compiler, PicassoFxLibrary library, List<string> failures, string what, string source )
	{
		var program = compiler.Compile( source );
		if ( !program.IsGood ) return;
		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( machine.Build( 30000 ) ) failures.Add( $"{what} weren't refused" );
	}
}
