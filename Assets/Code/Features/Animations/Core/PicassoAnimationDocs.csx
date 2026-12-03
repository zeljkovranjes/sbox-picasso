/// <summary>
/// The animation code's reference in the IDE (F1, completion, hover help): a guide, how to bring in mocap, each
/// setting, the move and every bone, each with a whole small animation to read or try on your character. Also the
/// code a new animation starts with (<see cref="Starter"/>). Engine-free.
/// </summary>
public sealed class PicassoAnimationDocs
{
	public const string Home = "Animation code";
	const string Category = "Animations";

	public List<PicassoFxDoc> Entries { get; private set; } = new List<PicassoFxDoc>();

	public PicassoAnimationDocs()
	{
		Add( Home, Home, PicassoFxDoc.KindGuide, "Animation \"Name\"",
			"An animation is a name, a few settings, then bones and their keys. A key is a time in seconds and the bone's turn in degrees: pitch (nod forward), yaw (turn left), roll (tilt sideways), from where the bone rests on its parent. Between keys the bone blends. It shows on your character as you type; Save keeps it in your animations, and the Poses window plays it.",
			Starter( "Wave" ) );
		Add( "Pasting mocap", "Pasting mocap", PicassoFxDoc.KindGuide, "Paste a BVH or a .gltf",
			"Paste a whole BVH or .gltf file (data embedded) over the code and it becomes animation code for Picasso's bones. Mixamo: download FBX, open it in Blender, export BVH or glTF (embedded). ActorCore and CMU give BVH. Unreal's mannequin: export the animation as FBX, then the same in Blender. Unity humanoid, VRM and Character Creator skeletons work too. Takes over 30 frames a second are thinned, and anything past 30 seconds is cut. MMD motions (.vmd) come in as base64: see MMD motions.",
			Starter( "Wave" ) );
		Add( "MMD motions", "MMD motions", PicassoFxDoc.KindGuide, "An MMD motion (.vmd) as base64",
			"A MikuMikuDance motion (.vmd) is a binary file, so Picasso takes it as base64 text. In Windows PowerShell: [Convert]::ToBase64String([IO.File]::ReadAllBytes(\"dance.vmd\")) > dance.txt. Paste the text in Import mocap, or put dance.txt in the game's data folder (or its picasso/animations/import folder) and type its name there. The body bones of a standard MMD model play: center, groove, waist, upper and lower body, neck, head, shoulders, arms, elbows, wrists and legs, with leg IK solved as MMD does and each key's curve kept. Its face morphs become face tracks: blinks and winks, the vowels あ い う え お for lip sync, smiles and brows. Fingers, eye turns, hair, skirts, the camera and lights are left out. Anything past 30 seconds is cut, so export the part you want from MMD.",
			Starter( "Wave" ) );
		Add( "Animation", "Animation", PicassoFxDoc.KindKeyword, "Animation \"Name\"",
			"The first line: the animation's name, at most " + PicassoAnimationLimits.MostName + " characters.",
			Starter( "Wave" ) );
		Add( "length", "length", PicassoFxDoc.KindKeyword, "length seconds",
			"How long it lasts, at most " + (int)PicassoAnimationLimits.MostSeconds + " seconds. Without it, it lasts until its last key.",
			Example( "length 3", "head\n\t0 0 -30 0\n\t1.5 0 30 0\n\t3 0 -30 0" ) );
		Add( "loop", "loop", PicassoFxDoc.KindKeyword, "loop yes",
			"yes: it plays round and round until you stop it. no: it plays once and you go back to what you were doing.",
			Example( "loop no", "spine_2\n\t0 0 0 0\n\t0.6 30 0 0\n\t1.2 0 0 0" ) );
		Add( "speed", "speed", PicassoFxDoc.KindKeyword, "speed 1",
			"How fast it plays: from " + PicassoAnimationNumbers.Write( PicassoAnimationLimits.LeastSpeed, 1 ) + " (ten times slower) to " + (int)PicassoAnimationLimits.MostSpeed + " (four times faster).",
			Example( "speed 2", "head\n\t0 0 -30 0\n\t1 0 30 0\n\t2 0 -30 0" ) );
		Add( "smooth", "smooth", PicassoFxDoc.KindKeyword, "smooth yes",
			"yes: each key eases in and out, good for keys written by hand. no: even blends between keys, as mocap wants.",
			Example( "smooth yes", "spine_2\n\t0 0 -20 0\n\t1 0 20 0\n\t2 0 -20 0" ) );
		Add( "travel", "travel", PicassoFxDoc.KindKeyword, "travel no",
			"yes: the move carries the body away and back each loop. no: it plays on the spot (the drift over the whole animation is taken out; bobbing up and down stays).",
			Example( "travel no", "pelvis\n\t0 0 0 0\nmove\n\t0 0 0 0\n\t0.5 0 0 -6\n\t1 0 0 0" ) );
		Add( "move", "move", PicassoFxDoc.KindKeyword, "move",
			"The pelvis's travel: keys of a time, then forward, left and up in inches from where it stands (at most " + PicassoAnimationCode.Thousands( (int)PicassoAnimationLimits.MostMove ) + "). Scaled to each character's height.",
			Example( "travel no", "move\n\t0 0 0 0\n\t0.5 0 0 -12\n\t1 0 0 0" ) );
		Add( "face", "face", PicassoFxDoc.KindKeyword, "face shape\n\ttime amount",
			"A face shape over time: keys of a time, then how far from 0 (none) to 1 (all the way). It shows on the citizen's face. Shapes: blink, blink_L and blink_R close the eyes; a, i, u, e and o shape the mouth for lip sync; smile, frown, surprise, angry, sad, wince, pout, kiss, puff and open are moods. MMD motions bring their blinks, vowels and smiles as face tracks.",
			Example( "", "face blink\n\t0 0\n\t1.8 0\n\t1.9 1\n\t2 0\nface a\n\t0 0\n\t0.3 0.8\n\t0.6 0\n\t0.9 0.6\n\t1.2 0" ) );
		Add( "eye", "eye", PicassoFxDoc.KindKeyword, "eye field\n\ttime value",
			"Any part of the eye drawing over time, by its name: keys of a time, then its value (a colour as #rrggbb). For example turn (the whole drawing, degrees: keys that rise spin it), pupil.size, iris.inner, glow.color, glow.strength, layer1.spin, layer2.turn, layer3.morph, and right. before any of them for the right eye alone. It shows on eyes Picasso can draw (the citizen's). Fields: " + string.Join( ", ", PicassoEyeFields.Names() ) + ".",
			Example( "length 2", "eye turn ease linear\n\t0 0\n\t2 720\neye glow.strength\n\t0 0\n\t1 1\n\t2 0" ) );
		Add( "eye blend", "eye blend", PicassoFxDoc.KindKeyword, "eye blend \"Design\"\n\ttime amount",
			"Blends the eyes towards a built-in eye design: keys of a time, then how far, 0 to 1. Several blends may follow each other, so one design turns into the next. Designs: " + string.Join( ", ", PicassoEyeDesigns.Names() ) + ".",
			Example( "length 3", "eye blend \"" + FirstDesign() + "\" ease smooth\n\t0 0\n\t3 1" ) );
		Add( "eye look", "eye look", PicassoFxDoc.KindKeyword, "eye look\n\ttime left up",
			"Where the eyes look: keys of a time, then degrees to the left and up from where the head faces (at most " + (int)PicassoAnimationLimits.MostLook + " each way). It turns the eyes of any model with eye bones, and its look shapes when it has them.",
			Example( "length 2", "eye look\n\t0 0 0\n\t0.5 25 0\n\t1.5 -25 10\n\t2 0 0" ) );
		Add( "ease", "ease", PicassoFxDoc.KindKeyword, "ease linear|smooth|in|out|step",
			"At the end of a face or eye line: how it moves between keys. linear: evenly. smooth: easing in and out. in: starting slow. out: ending slow. step: holding each key until the next. Without it, the animation's smooth setting decides.",
			Example( "length 2", "face blink ease step\n\t0 0\n\t1.8 1\n\t1.9 0" ) );
		Add( "repeat", "repeat", PicassoFxDoc.KindKeyword, "repeat seconds",
			"At the end of a face or eye line: the track starts over on its own every so many seconds, whatever the animation does. A tomoe spinning once a second: eye turn repeat 1 ease linear, keys 0 0 and 1 360.",
			Example( "length 4", "eye turn repeat 1 ease linear\n\t0 0\n\t1 360\nface blink repeat 3 ease step\n\t0 0\n\t2.9 1" ) );
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var name = PicassoAnimationBones.NameOf( b );
			var parent = PicassoAnimationBones.ParentOf( b );
			Add( name, name, PicassoFxDoc.KindConstant, name + "\n\ttime pitch yaw roll",
				What( b ) + (parent < 0 ? " It carries the whole body." : " It rides on " + PicassoAnimationBones.NameOf( parent ) + "."),
				Example( "", name + "\n\t0 0 0 0\n\t1 20 0 0\n\t2 0 0 0" ) );
		}
	}

	/// <summary>The code a new animation starts with: a wave, named <paramref name="name"/>.</summary>
	public static string Starter( string name )
	{
		return PicassoAnimationCode.Head + " \"" + name + "\"\n"
			+ "// Times in seconds; turns in degrees (pitch, yaw, roll) from where each bone rests on its parent.\n"
			+ "// Paste a whole BVH or glTF here (Mixamo, ActorCore, Unreal, CMU) and it becomes this code. F1: the reference.\n"
			+ "length 2\nloop yes\nspeed 1\nsmooth yes\ntravel no\n\n"
			+ "arm_upper_R\n\t0 0 0 -100\n"
			+ "arm_lower_R\n\t0 0 0 -30\n\t0.5 0 0 20\n\t1 0 0 -30\n\t1.5 0 0 20\n\t2 0 0 -30\n"
			+ "head\n\t0 0 -10 0\n\t1 0 10 0\n\t2 0 -10 0\n";
	}

	static string FirstDesign()
	{
		var names = PicassoEyeDesigns.Names();
		return names.Count == 0 ? "Design" : names[0];
	}

	static string Example( string setting, string keys )
	{
		return PicassoAnimationCode.Head + " \"Example\"\nloop yes\n" + (setting == "" ? "" : setting + "\n") + "\n" + keys + "\n";
	}

	static string What( int bone )
	{
		var name = PicassoAnimationBones.NameOf( bone );
		var side = name.EndsWith( "_L" ) ? "The left " : name.EndsWith( "_R" ) ? "The right " : "The ";
		if ( bone == PicassoAnimationBones.Pelvis ) return "The hips.";
		if ( bone >= 1 && bone <= 3 ) return "The spine, " + (bone == 1 ? "lowest" : bone == 2 ? "middle" : "chest") + " part.";
		if ( bone == PicassoAnimationBones.Neck ) return "The neck.";
		if ( bone == PicassoAnimationBones.Head ) return "The head.";
		if ( name.StartsWith( "clavicle" ) ) return side + "shoulder.";
		if ( name.StartsWith( "arm_upper" ) ) return side + "upper arm.";
		if ( name.StartsWith( "arm_lower" ) ) return side + "forearm.";
		if ( name.StartsWith( "hand" ) ) return side + "hand.";
		if ( name.StartsWith( "leg_upper" ) ) return side + "thigh.";
		if ( name.StartsWith( "leg_lower" ) ) return side + "shin.";
		if ( name.StartsWith( "ankle" ) ) return side + "foot.";
		return side + "toes.";
	}

	void Add( string key, string name, int kind, string signature, string summary, string example )
	{
		var doc = new PicassoFxDoc();
		doc.Key = key;
		doc.Name = name;
		doc.Category = Category;
		doc.Kind = kind;
		doc.Signature = signature;
		doc.Summary = summary;
		doc.Example = example;
		Entries.Add( doc );
	}
}
