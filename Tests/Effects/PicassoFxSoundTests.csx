/// <summary>
/// Engine-free checks of effect sounds: the bundled names resolve (any case, spaces optional) to Picasso's own paths
/// only; <c>Sound.Play</c>, <c>Sound.Tone</c>, <c>Sound.Noise</c> and <c>Sound.Sweep</c> queue cleaned calls (an unknown
/// name says so and plays nothing; past four a frame are dropped); a layer's <c>Sound</c> plays when it comes on, or at
/// its event for an event When; the listener's limits (each owner's rate, everyone's, the reach, the loudness cap on
/// others) hold; and a sweep's pitch glides in octaves. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxSoundTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Names( failures );
		Calls( failures );
		Layers( failures );
		Gate( failures );
		Made( failures );
		return failures;
	}

	static void Names( List<string> failures )
	{
		if ( PicassoFxSounds.Names().Count != PicassoFxSounds.Count || PicassoFxSounds.Summaries().Count != PicassoFxSounds.Count ) failures.Add( "every sound should have a name and a summary" );
		var up = PicassoFxSounds.Find( "Power Up" );
		if ( up < 0 || PicassoFxSounds.Find( "powerup" ) != up || PicassoFxSounds.Find( "power-up" ) != up ) failures.Add( "\"Power Up\", \"powerup\" and \"power-up\" should be the same sound" );
		if ( PicassoFxSounds.PathOf( up ) != "sounds/picasso/fx/powerup.sound" ) failures.Add( "power up's path should be sounds/picasso/fx/powerup.sound, was " + PicassoFxSounds.PathOf( up ) );
		if ( PicassoFxSounds.ShortName( "POWER UP" ) != "Power up" ) failures.Add( "ShortName should give \"Power up\", gave " + PicassoFxSounds.ShortName( "POWER UP" ) );
		if ( PicassoFxSounds.Find( "sounds/weapons/rust_pistol/shoot.sound" ) >= 0 || PicassoFxSounds.Find( "../zap" ) >= 0 ) failures.Add( "a path that isn't one of Picasso's names should never resolve" );
		if ( PicassoFxSounds.PathOf( -1 ) != "" || PicassoFxSounds.PathOf( PicassoFxSounds.Count ) != "" ) failures.Add( "an id out of range should have no path" );
	}

	static void Calls( List<string> failures )
	{
		var machine = Built( failures, "Sound.Play( \"zap\", 0.5, 1.5 );\nSound.Tone( 9999, 5, 2 );\nSound.Play( \"zapp\" );\nSound.Noise( 0.3 );\nSound.Sweep( 220, 880, 0.5 );\nSound.Play( \"pop\" );" );
		if ( machine is null ) return;
		var sounds = machine.Extras.Sounds;
		if ( sounds.Pending != PicassoFxSoundCalls.MostPending || sounds.Dropped != 1 ) failures.Add( "five good calls should queue four and drop one: pending " + sounds.Pending + ", dropped " + sounds.Dropped );
		var zap = sounds.PendingAt( 0 );
		if ( zap.Kind != PicassoFxSoundCall.KindBundled || zap.Sound != PicassoFxSounds.Find( "zap" ) || zap.Volume != 0.5f || zap.Pitch != 1.5f || zap.Layer != -1 ) failures.Add( "Sound.Play( \"zap\", 0.5, 1.5 ) should queue zap at half volume, pitch 1.5" );
		var tone = sounds.PendingAt( 1 );
		if ( tone.Kind != PicassoFxSoundCall.KindTone || tone.Hz != PicassoFxSynth.MostHz || tone.Seconds != PicassoFxSynth.MostSeconds || tone.Volume != 1f ) failures.Add( "Sound.Tone( 9999, 5, 2 ) should be held to " + PicassoFxSynth.MostHz + " hz, " + PicassoFxSynth.MostSeconds + " s, volume 1: " + tone.Hz + ", " + tone.Seconds + ", " + tone.Volume );
		if ( sounds.PendingAt( 2 ).Kind != PicassoFxSoundCall.KindNoise || sounds.PendingAt( 3 ).Kind != PicassoFxSoundCall.KindSweep ) failures.Add( "the unknown name should queue nothing, so noise and the sweep come third and fourth" );
		var said = string.Join( "\n", machine.Printed );
		if ( said.IndexOf( "No sound called \"zapp\"" ) < 0 || said.IndexOf( "Did you mean zap?" ) < 0 ) failures.Add( "an unknown sound should be said with a suggestion: " + said );
		sounds.Clear();
		if ( sounds.Pending != 0 || sounds.Dropped != 0 ) failures.Add( "Clear should empty the queue" );

		var bad = Compiled( "Sound.Play( 5 );" );
		if ( bad is not null && bad.Build( 30000 ) ) failures.Add( "Sound.Play with a number should fault" );
	}

	static void Layers( List<string> failures )
	{
		var machine = Built( failures, "var glow = Sprite();\nglow.Sound = \"Chime\";\nvar shot = Sprite();\nshot.When = When.OnShoot;\nshot.Sound = \"zap\";\nvar quiet = Light();\nquiet.Sound = \"nothing\";\nvar back = glow.Sound;\nPrint( back );" );
		if ( machine is null ) return;
		var e = machine.Effect;
		var glow = e.Layers[0];
		var shot = e.Layers[1];
		var quiet = e.Layers[2];
		if ( glow.Extras.SoundId != PicassoFxSounds.Find( "chime" ) || shot.Extras.SoundId != PicassoFxSounds.Find( "zap" ) || quiet.Extras.SoundId != -1 ) failures.Add( "layers' Sound should be chime, zap and none" );
		if ( machine.Printed.Count == 0 || machine.Printed[machine.Printed.Count - 1] != "chime" ) failures.Add( "reading a layer's Sound should give its name" );

		// Always on: once as it comes on, again only after it went off
		if ( !PicassoFxSoundCalls.LayerStarts( glow, e, 0, true ) ) failures.Add( "a layer coming on should play its sound" );
		if ( PicassoFxSoundCalls.LayerStarts( glow, e, 0, true ) ) failures.Add( "a layer staying on shouldn't play again" );
		PicassoFxSoundCalls.LayerStarts( glow, e, 0, false );
		if ( !PicassoFxSoundCalls.LayerStarts( glow, e, 0, true ) ) failures.Add( "a layer coming back on should play again" );
		// An event When: at each of its events, whatever it showed
		if ( PicassoFxSoundCalls.LayerStarts( shot, e, 0, true ) ) failures.Add( "an OnShoot layer shouldn't play without a shot" );
		e.Happened( PicassoFxWhen.OnShoot );
		if ( !PicassoFxSoundCalls.LayerStarts( shot, e, 0, true ) ) failures.Add( "an OnShoot layer should play at the shot" );
		if ( PicassoFxSoundCalls.LayerStarts( quiet, e, 0, true ) ) failures.Add( "a layer without a sound never plays" );

		var sounds = machine.Extras.Sounds;
		sounds.Clear();
		if ( !sounds.QueueLayer( shot, 1 ) || sounds.Pending != 1 || sounds.PendingAt( 0 ).Layer != 1 || sounds.PendingAt( 0 ).Sound != shot.Extras.SoundId ) failures.Add( "QueueLayer should queue the layer's sound on that layer" );
		if ( sounds.QueueLayer( quiet, 2 ) ) failures.Add( "QueueLayer for a layer without a sound should queue nothing" );
	}

	static void Gate( List<string> failures )
	{
		var gate = new PicassoFxSoundGate();
		var taken = 0;
		for ( int i = 0; i < 10; i++ )
		{
			if ( gate.Take( "spammer", 100f ) ) taken++;
		}
		if ( taken != (int)PicassoFxSoundGate.Burst ) failures.Add( "one owner should play " + PicassoFxSoundGate.Burst + " at once, played " + taken );
		if ( gate.Take( "spammer", 100.1f ) ) failures.Add( "a tenth of a second later there shouldn't be room yet" );
		if ( !gate.Take( "spammer", 100.35f ) ) failures.Add( "a quarter second later (4 a second) there should be room for one" );
		if ( !gate.Take( "quiet", 100.35f ) ) failures.Add( "another owner shouldn't be held by the spammer" );

		var crowd = new PicassoFxSoundGate();
		var all = 0;
		for ( int i = 0; i < 40; i++ )
		{
			if ( crowd.Take( "player" + i, 50f ) ) all++;
		}
		if ( all != (int)PicassoFxSoundGate.AllBurst ) failures.Add( "everyone together should play " + PicassoFxSoundGate.AllBurst + " at once, played " + all );

		if ( PicassoFxSoundGate.Volume( 1f, false, 1f, 100f ) != PicassoFxSoundGate.OthersLoudest ) failures.Add( "another player's full sound should be capped at " + PicassoFxSoundGate.OthersLoudest );
		if ( PicassoFxSoundGate.Volume( 1f, true, 1f, 100f ) != 1f ) failures.Add( "your own sound isn't capped" );
		if ( PicassoFxSoundGate.Volume( 0.4f, false, 0.5f, 100f ) != 0.2f ) failures.Add( "a quiet sound at half your volume for them should be 0.2" );
		if ( PicassoFxSoundGate.Volume( 1f, false, 0f, 100f ) != 0f ) failures.Add( "a muted player should be silent" );
		if ( PicassoFxSoundGate.Volume( 1f, true, 1f, PicassoFxSoundGate.Reach + 1f ) != 0f ) failures.Add( "past the reach nothing plays" );
		if ( PicassoFxSoundGate.Volume( float.NaN, false, 1f, 10f ) != 0f ) failures.Add( "a volume that isn't a number should be silent" );
		if ( PicassoFxSoundGate.CleanPitch( 9f ) != 2f || PicassoFxSoundGate.CleanPitch( float.NaN ) != 1f ) failures.Add( "pitch should be held to 0.5..2, 1 for not a number" );
	}

	static void Made( List<string> failures )
	{
		var sweep = new PicassoFxSoundCall();
		sweep.Made( PicassoFxSoundCall.KindSweep, 220f, 880f, 1f, 1f );
		if ( MathF.Abs( PicassoFxSynth.PitchAt( sweep, 0f ) - 0.5f ) > 0.001f ) failures.Add( "a sweep from 220 hz should start at pitch 0.5" );
		if ( MathF.Abs( PicassoFxSynth.PitchAt( sweep, 0.5f ) - 1f ) > 0.001f ) failures.Add( "220 to 880 hz halfway (in octaves) should be 440 hz, pitch 1: " + PicassoFxSynth.PitchAt( sweep, 0.5f ) );
		if ( MathF.Abs( PicassoFxSynth.PitchAt( sweep, 3f ) - 2f ) > 0.001f ) failures.Add( "past its end a sweep should hold its last pitch" );
		var noise = new PicassoFxSoundCall();
		noise.Made( PicassoFxSoundCall.KindNoise, 0f, 0f, 0.3f, 1f );
		if ( PicassoFxSynth.PitchAt( noise, 0.1f ) != 1f || PicassoFxSynth.PathOf( PicassoFxSoundCall.KindNoise ) != PicassoFxSynth.NoisePath ) failures.Add( "noise plays its bed at pitch 1" );
		if ( PicassoFxSynth.CleanHz( 443f ) != 445f || PicassoFxSynth.CleanHz( float.NaN ) != PicassoFxSynth.BaseHz ) failures.Add( "hz should round to 5 and be 440 for not a number" );
		if ( PicassoFxSynth.StopAt( 1.5f ) + PicassoFxSynth.FadeOf( 1.5f ) != 1.5f || PicassoFxSynth.FadeOf( 0.03f ) > 0.011f ) failures.Add( "a made sound's fade should end at its seconds and be short for a short sound" );
	}

	static PicassoFxMachine Compiled( string source )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		return program.IsGood ? new PicassoFxMachine( library, program, new PicassoFxEffect() ) : null;
	}

	static PicassoFxMachine Built( List<string> failures, string source )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( "doesn't compile: " + program.Errors[0].Message + " (" + source + ")" );
			return null;
		}
		var machine = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( "faults while building: " + machine.Fault );
			return null;
		}
		return machine;
	}
}
