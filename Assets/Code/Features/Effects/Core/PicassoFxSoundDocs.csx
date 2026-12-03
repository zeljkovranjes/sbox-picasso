/// <summary>
/// The reference entries (<see cref="PicassoFxDocs"/>) for sound: a guide, <c>Sound.Play</c>, <c>Sound.Tone</c>,
/// <c>Sound.Noise</c>, <c>Sound.Sweep</c> and a layer's <c>Sound</c>, and the sounds' names for completion inside the
/// quotes. Each has a whole example script (the docs tests compile and build every one).
/// </summary>
public sealed class PicassoFxSoundDocs
{
	/// <summary>Adds every entry to <paramref name="d"/>.</summary>
	public static void Add( PicassoFxDocs d )
	{
		var c = "Sound";
		E( d, PicassoFxDoc.KindType, c, "Sound", "layer.Sound = \"zap\";  Sound.Play( \"zap\" );",
			"An effect can play short sounds where it is, heard by everyone near you: a layer's Sound plays when the layer starts showing (so a layer that shows OnShoot plays it at each shot), and Sound.Play, Sound.Tone, Sound.Noise and Sound.Sweep play one from code (in an event, a timer, OnUse on a prop). Each player hears at most a few sounds a second from you, only within about 125 feet, and can turn you down or mute you.",
			"var flash = Sprite();\nflash.When = When.OnShoot;\nflash.Sound = \"zap\";\nflash.Color = Color.Cyan;\n\nvoid OnJump()\n{\n\tSound.Sweep( 300, 900, 0.3 );\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Sound.Play", "Sound.Play( name[, volume[, pitch]] )",
			"Plays one of Picasso's sounds by name (zap, laser, pop, chime, whoosh, sparkle, thump, buzz, coin, power up, power down, boom, click, heartbeat, magic, bell) on the effect's joint. Volume 0 to 1 (1), pitch 0.5 to 2 (1: as made).",
			"void OnLand( float speed )\n{\n\tSound.Play( \"thump\", Math.Min( 1, speed / 600 ) );\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Sound.Tone", "Sound.Tone( hz, seconds[, volume] )",
			"Plays a pure tone: hz 110 to 1760 (rounded to 5), seconds 0.02 to 1.5, fading out; volume 0 to 1.",
			"var n = 0;\n\nvoid OnFootstep( Step step )\n{\n\tSound.Tone( 500 + (n % 3) * 150, 0.15, 0.5 );\n\tn = n + 1;\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Sound.Noise", "Sound.Noise( seconds[, volume] )",
			"Plays a burst of soft noise (a hiss or puff), seconds 0.02 to 1.5, fading out; volume 0 to 1.",
			"void OnSprint()\n{\n\tSound.Noise( 0.4, 0.6 );\n}" );
		E( d, PicassoFxDoc.KindFunction, c, "Sound.Sweep", "Sound.Sweep( fromHz, toHz, seconds[, volume] )",
			"Plays a tone sliding from one pitch to another (110 to 1760 hz) over seconds (0.02 to 1.5): up for a power-up, down for a fall.",
			"void OnJump()\n{\n\tSound.Sweep( 220, 880, 0.25 );\n}" );
		E( d, PicassoFxDoc.KindProperty, c, ".Sound", "layer.Sound = \"zap\";",
			"The sound a layer plays when it starts showing: at its When's event for an event When (OnShoot, OnJump, ...), otherwise each time it comes on. \"\" for none.",
			"var burst = Sprite();\nburst.When = When.OnJump;\nburst.Sound = \"whoosh\";" );

		var v = d.Values;
		v.Put( "sounds", PicassoFxSounds.Names(), PicassoFxSounds.Summaries() );
		v.ForCall( "Sound.Play", 0, "sounds" );
		v.ForMember( ".Sound", "sounds" );
	}

	static void E( PicassoFxDocs d, int kind, string category, string key, string signature, string summary, string example )
	{
		var dot = key.LastIndexOf( '.' );
		var name = dot >= 0 && dot < key.Length - 1 ? key.Substring( dot + 1 ) : key;
		d.Add( kind, category, key, name, signature, summary, example );
	}
}
