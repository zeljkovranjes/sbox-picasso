/// <summary>
/// Engine-free checks of what keeps a skin's motion the same in first and third person and on every machine, and cheap
/// while a script drives it: <see cref="PicassoSkinAnimator.Banded"/> names exactly the motions whose colour depends on
/// the place along the item (the dresser gives those a surface a part, on the first-person model too), the shared clock
/// (<see cref="PicassoSkinAnimator.SharedSeconds"/>), and a script writing the same skin values every frame moving the
/// skin's version only when a value really changes (each version change dresses the weapon again). <see cref="Run"/>
/// returns the failures.
/// </summary>
public static class PicassoSkinRuntimeTests
{
	const string WeaponLine = "Effect.Joint = Joint.Muzzle; ";
	const int FrameBudget = 2000;
	const float Near = 0.001f;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Bands( failures );
		Clock( failures );
		Writes( failures );
		ScriptedWrites( failures );
		return failures;
	}

	// A motion is banded exactly when two places along the item show different colours at some moment
	static void Bands( List<string> failures )
	{
		var animator = new PicassoSkinAnimator();
		var back = new PicassoSkinFrame();
		var front = new PicassoSkinFrame();
		foreach ( var motion in animator.Motions )
		{
			animator.SetPalette( motion, "", back );
			animator.SetPalette( motion, "", front );
			var differs = false;
			for ( int step = 0; step < 200 && !differs; step++ )
			{
				var seconds = step * 0.037;
				animator.Run( motion, null, 1f, seconds, 0, 8, 0.05, back );
				animator.Run( motion, null, 1f, seconds, 7, 8, 0.95, front );
				differs = Differ( back, front );
			}
			if ( differs != PicassoSkinAnimator.Banded( motion ) )
				failures.Add( motion + ": Banded says " + PicassoSkinAnimator.Banded( motion ) + " but the colours along the item " + (differs ? "differ" : "are the same") );
		}
		if ( PicassoSkinAnimator.Banded( "" ) || PicassoSkinAnimator.Banded( "rainbow" ) ) failures.Add( "Banded: no motion, or a wrong case, isn't banded" );
	}

	static bool Differ( PicassoSkinFrame a, PicassoSkinFrame b )
	{
		return MathF.Abs( a.ColourR - b.ColourR ) > Near || MathF.Abs( a.ColourG - b.ColourG ) > Near || MathF.Abs( a.ColourB - b.ColourB ) > Near
			|| MathF.Abs( a.GlowR - b.GlowR ) > Near || MathF.Abs( a.GlowG - b.GlowG ) > Near || MathF.Abs( a.GlowB - b.GlowB ) > Near;
	}

	static void Clock( List<string> failures )
	{
		// 2026-12-03 12:00:00 UTC, in ticks
		var noon = new DateTime( 2026, 12, 3, 12, 0, 0 ).Ticks;
		var at = PicassoSkinAnimator.SharedSeconds( noon );
		if ( Math.Abs( at - 43200.0 ) > 0.0001 ) failures.Add( "SharedSeconds at noon UTC should be 43200, is " + at );
		var later = PicassoSkinAnimator.SharedSeconds( noon + 15000000L );
		if ( Math.Abs( later - at - 1.5 ) > 0.0001 ) failures.Add( "SharedSeconds 1.5 s later should be 1.5 more, is " + (later - at) );
		var midnight = new DateTime( 2026, 12, 4, 0, 0, 0 ).Ticks;
		if ( PicassoSkinAnimator.SharedSeconds( midnight ) != 0.0 ) failures.Add( "SharedSeconds starts again at UTC midnight" );
	}

	static void Writes( List<string> failures )
	{
		var skin = new PicassoFxSkin();
		var part = skin.Part( PicassoFxSkin.WholeWeapon );
		var blue = new Color( 0.1f, 0.3f, 1f, 1f );
		part.SetColour( blue );
		part.SetColour( blue );
		if ( skin.Version != 1 ) failures.Add( "the same colour twice should move the version once, moved " + skin.Version );
		part.SetColour( new Color( 0.1f, 0.3f, 0.9f, 1f ) );
		if ( skin.Version != 2 ) failures.Add( "a new colour should move the version" );
		part.SetFinish( "Gloss" );
		part.SetFinish( "Gloss" );
		if ( skin.Version != 3 ) failures.Add( "the same finish twice should move the version once" );
		part.SetPatternColour( blue );
		part.SetPatternColour( blue );
		if ( skin.Version != 4 ) failures.Add( "the same pattern colour twice should move the version once" );
		skin.Clear();
		part.SetColour( blue );
		if ( !part.HasColour || skin.Version != 6 ) failures.Add( "a colour set again after Clear should count (version " + skin.Version + ")" );
	}

	// Police lights writes both colours every frame but flips them three times a second: six seconds of play should
	// change the skin on about 18 frames, not all 360 (each change re-dresses the weapon, world and first-person models)
	static void ScriptedWrites( List<string> failures )
	{
		var preset = new PicassoItemPresets().Find( "Police lights" );
		if ( preset is null )
		{
			failures.Add( "the Police lights preset is gone: pick another scripted preset that writes the skin every frame" );
			return;
		}
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( WeaponLine + new PicassoItemSkinSource().ScriptOf( preset.Source ) );
		if ( !program.IsGood )
		{
			failures.Add( "Police lights doesn't compile" );
			return;
		}
		var effect = new PicassoFxEffect();
		var machine = new PicassoFxMachine( library, program, effect );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( "Police lights doesn't build: " + machine.Fault );
			return;
		}
		var update = machine.FunctionOf( "OnUpdate" );
		var changed = 0;
		var last = effect.Skin.Version;
		for ( var frame = 0; frame < 360; frame++ )
		{
			effect.T = frame / 60f;
			effect.Dt = 1f / 60f;
			effect.Step();
			machine.ArgumentNumber( 0, 1.0 / 60.0 );
			if ( !machine.Call( update, 1, FrameBudget ) )
			{
				failures.Add( "Police lights faults: " + machine.Fault );
				return;
			}
			if ( effect.Skin.Version != last ) changed++;
			last = effect.Skin.Version;
		}
		if ( changed > 24 ) failures.Add( "Police lights changed the skin on " + changed + " of 360 frames: writes of the same value should change nothing" );
		if ( changed < 12 ) failures.Add( "Police lights changed the skin on only " + changed + " frames: its flips should still count" );
	}
}
