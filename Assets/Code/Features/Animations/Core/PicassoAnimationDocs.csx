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
			"Paste a whole BVH or .gltf file (data embedded) over the code and it becomes animation code for Picasso's bones. Mixamo: download FBX, open it in Blender, export BVH or glTF (embedded). ActorCore and CMU give BVH. Unreal's mannequin: export the animation as FBX, then the same in Blender. Unity humanoid, VRM and Character Creator skeletons work too. Takes over 30 frames a second are thinned, and anything past 30 seconds is cut.",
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
