/// <summary>
/// Reads a model's armature (bone names, parents and bind positions, model space, Z up) and tells what it is
/// (<see cref="Kind"/>, with the reason in <see cref="Reason"/>) and which of its bones plays each part, by the
/// citizen's bone names (<see cref="Roles"/>, <see cref="BoneFor"/>), so Customize, the Dresser and Effects can put
/// citizen-made things on it. Knows Valve's biped (ValveBiped.Bip01_*), Mixamo (mixamorig:LeftUpLeg), Unreal's
/// mannequin (upperarm_l), the citizen (arm_upper_L), Blender's (.L/.R, DEF-) and common animal and bird rigs
/// (front/hind legs, FL/RR, wings, tails). Engine-free.
/// </summary>
public sealed class PicassoArmature
{
	/// <summary>Fewer bones than this is never a body.</summary>
	public const int LeastBones = 8;

	const int Left = 1;
	const int Right = 2;
	const int Front = 1;
	const int Hind = 2;

	/// <summary>What the armature makes the model.</summary>
	public PicassoModelKind Kind { get; private set; } = PicassoModelKind.NotBody;

	/// <summary>Why, in a few words ("Four legs and a tail").</summary>
	public string Reason { get; private set; } = "";

	/// <summary>How many bones it has.</summary>
	public int BoneCount { get; private set; }

	/// <summary>Whether the spine stands up (pelvis to head more vertical than not); false when it can't tell.</summary>
	public bool Upright { get; private set; }

	/// <summary>A citizen bone name ("head", "hand_R", "spine_2", or "tail_0", "wing_L" beyond the citizen's) to this model's bone that plays it.</summary>
	public Dictionary<string, string> Roles { get; set; } = new Dictionary<string, string>();

	/// <summary>Each bone's part (in the order given).</summary>
	public List<PicassoArmaturePart> Parts { get; set; } = new List<PicassoArmaturePart>();

	// Words in names, most specific first (instance fields: static arrays in script classes fail on hotload)
	string[] _machine = new string[] { "wheel", "door", "turret", "rotor", "piston", "suspension", "axle", "barrel", "trigger", "magazine", "propeller", "steering", "wiper", "chassis", "handle", "hatch", "lid", "thruster", "engine", "exhaust" };
	string[] _digits = new string[] { "finger", "thumb", "index", "middle", "ring", "pinky", "pinkie", "toe", "claw", "nail", "digit", "phalan", "ball" };
	string[] _forearm = new string[] { "forearm", "lowerarm", "armlower", "elbow", "ulna" };
	string[] _upperArm = new string[] { "upperarm", "armupper", "humerus", "bicep" };
	string[] _shoulder = new string[] { "clavicle", "shoulder", "collar", "scapula" };
	string[] _hand = new string[] { "hand", "wrist", "palm" };
	string[] _thigh = new string[] { "thigh", "upleg", "upperleg", "legupper", "femur" };
	string[] _calf = new string[] { "calf", "shin", "knee", "lowerleg", "leglower", "tibia" };
	string[] _foot = new string[] { "foot", "feet", "ankle", "heel", "hoof", "paw" };
	string[] _face = new string[] { "forehead", "jaw", "eye", "brow", "lip", "tongue", "teeth", "tooth", "nose", "cheek", "mouth", "ponytail", "hair" };
	// What a body wears: a skirt's front and back flaps ("Skirt_FL") are never legs
	string[] _garments = new string[] { "skirt", "cape", "cloak", "coat", "dress", "robe", "scarf", "sash", "strap", "belt", "apron", "cloth" };
	string[] _spine = new string[] { "spine", "chest", "torso", "abdomen", "belly", "ribcage", "body", "back", "waist" };
	// Helpers riding a limb (twist, IK, pole, end bones): never the limb itself
	string[] _helpers = new string[] { "helper", "twist", "pole", "target", "driver", "corrective", "jiggle", "dummy", "socket", "nub", "attach" };
	string[] _helperTokens = new string[] { "ik", "end", "hold", "roll", "weapon", "prop", "null", "goal", "ctrl", "control" };
	// Bones only a bird has (HL2's crow has talons, its seagull tarsi and primaries), whatever its wings are called
	string[] _birdBones = new string[] { "talon", "tarsus", "primaries", "secondaries", "remiges", "pinion" };
	// "hip" as a word of its own (a side letter stuck to it allowed)
	string[] _hipWords = new string[] { "hip", "hips", "lhip", "rhip", "hipl", "hipr" };

	// One name's reading (set by Analyse)
	PicassoArmaturePart _part;
	bool _hip;
	int _side;
	int _end;

	List<int> _parents;
	List<int> _sides = new List<int>();
	List<int> _ends = new List<int>();
	List<int> _depths = new List<int>();
	List<string> _names;

	/// <summary>
	/// Reads the armature. <paramref name="names"/> and <paramref name="parents"/> (index of each bone's parent, -1 for
	/// a root) list the bones; <paramref name="xs"/>, <paramref name="ys"/>, <paramref name="zs"/> their bind positions
	/// (null when unknown: then whether it stands up isn't checked).
	/// </summary>
	public static PicassoArmature Read( List<string> names, List<int> parents, List<float> xs, List<float> ys, List<float> zs )
	{
		var armature = new PicassoArmature();
		armature.Classify( names, parents, xs, ys, zs );
		return armature;
	}

	/// <summary>
	/// This model's bone for the citizen bone <paramref name="citizenBone"/>: the one that plays it, else the one that
	/// plays its nearest citizen parent that this model has (a citizen's "hold_R" finds the right hand, "spine_1" the
	/// spine). "" when nothing up the citizen's chain is here.
	/// </summary>
	public string BoneFor( string citizenBone )
	{
		var name = citizenBone ?? "";
		for ( int guard = 0; guard < 12 && name != ""; guard++ )
		{
			if ( Roles.ContainsKey( name ) ) return Roles[name];
			name = CitizenParent( name );
		}
		return "";
	}

	/// <summary><paramref name="kind"/>'s name ("Human", "Animal", "Bird", "NotBody"), as saved and sent.</summary>
	public static string NameOf( PicassoModelKind kind )
	{
		if ( kind == PicassoModelKind.Human ) return "Human";
		if ( kind == PicassoModelKind.Animal ) return "Animal";
		if ( kind == PicassoModelKind.Bird ) return "Bird";
		return "NotBody";
	}

	/// <summary>Whether the model has a bone that plays <paramref name="role"/> itself (no stand-in up the chain).</summary>
	public bool Has( string role ) => Roles.ContainsKey( role ?? "" );

	/// <summary>The citizen bone the citizen hangs <paramref name="bone"/> from, for <see cref="BoneFor"/>; "" past the pelvis.</summary>
	public static string CitizenParent( string bone )
	{
		var b = bone ?? "";
		if ( b.StartsWith( "finger_" ) || b.StartsWith( "hold_" ) || b.StartsWith( "weapon_" ) )
			return b.EndsWith( "_L" ) || b.EndsWith( "_l" ) ? "hand_L" : "hand_R";
		if ( b.StartsWith( "face_" ) || b.StartsWith( "eye" ) || b.StartsWith( "jaw" ) || b.StartsWith( "head_" ) ) return "head";
		switch ( b )
		{
			case "head": return "neck_0";
			case "neck_1": return "neck_0";
			case "neck_0": return "spine_2";
			case "spine_2": return "spine_1";
			case "spine_1": return "spine_0";
			case "spine_0": return "pelvis";
			case "clavicle_L": return "spine_2";
			case "clavicle_R": return "spine_2";
			case "arm_upper_L": return "clavicle_L";
			case "arm_upper_R": return "clavicle_R";
			case "arm_lower_L": return "arm_upper_L";
			case "arm_lower_R": return "arm_upper_R";
			case "hand_L": return "arm_lower_L";
			case "hand_R": return "arm_lower_R";
			case "leg_upper_L": return "pelvis";
			case "leg_upper_R": return "pelvis";
			case "leg_lower_L": return "leg_upper_L";
			case "leg_lower_R": return "leg_upper_R";
			case "ankle_L": return "leg_lower_L";
			case "ankle_R": return "leg_lower_R";
			case "ball_L": return "ankle_L";
			case "ball_R": return "ankle_R";
			case "tail_0": return "pelvis";
			case "wing_L": return "spine_2";
			case "wing_R": return "spine_2";
		}
		return "";
	}

	void Classify( List<string> names, List<int> parents, List<float> xs, List<float> ys, List<float> zs )
	{
		_names = names ?? new List<string>();
		_parents = parents ?? new List<int>();
		var count = _names.Count;
		BoneCount = count;
		Parts.Clear();
		_sides.Clear();
		_ends.Clear();
		_depths.Clear();
		Roles.Clear();

		for ( int i = 0; i < count; i++ )
		{
			Analyse( _names[i] );
			Parts.Add( _part );
			_sides.Add( _side );
			_ends.Add( _end );
			_depths.Add( DepthOf( i ) );
		}

		if ( count < LeastBones )
		{
			Decide( PicassoModelKind.NotBody, "Only " + count + " bones: a prop or a rigid model" );
			return;
		}

		// Which sides have arms, legs (plain, front, hind) and wings; each plain limb's upper and lower part; tails, heads,
		// necks, spines; machine parts; bird bones (talons, feathers) whatever their limbs are called
		int arms = 0, legs = 0, fronts = 0, hinds = 0, wings = 0, machines = 0, legRoots = 0;
		int armUpper = 0, armLower = 0, legUpper = 0, legLower = 0;
		bool tail = false, head = false, neck = false, spine = false, pelvis = false, hips = false, birdy = false;
		for ( int i = 0; i < count; i++ )
		{
			var part = Parts[i];
			int side = _sides[i];
			int end = _ends[i];
			var parent = _parents.Count > i ? _parents[i] : -1;
			var parentPart = parent >= 0 && parent < count ? Parts[parent] : PicassoArmaturePart.Other;
			if ( Any( _names[i].ToLowerInvariant(), _birdBones ) ) birdy = true;
			if ( part == PicassoArmaturePart.Machine ) machines++;
			else if ( part == PicassoArmaturePart.Tail ) tail = true;
			else if ( part == PicassoArmaturePart.Head ) head = true;
			else if ( part == PicassoArmaturePart.Neck ) neck = true;
			else if ( part == PicassoArmaturePart.Spine ) spine = true;
			else if ( part == PicassoArmaturePart.Pelvis ) pelvis = true;
			else if ( part == PicassoArmaturePart.Wing ) wings |= side;
			else if ( IsArm( part ) )
			{
				if ( end == Hind ) hinds |= side;
				else if ( end == Front ) fronts |= side;
				else
				{
					arms |= side;
					var lower = part == PicassoArmaturePart.Forearm || part == PicassoArmaturePart.Hand || (part == PicassoArmaturePart.Arm && IsArm( parentPart ));
					if ( lower ) armLower |= side;
					else armUpper |= side;
				}
			}
			else if ( IsLeg( part ) )
			{
				if ( end == Front ) fronts |= side;
				else if ( end == Hind ) hinds |= side;
				else
				{
					legs |= side;
					var lower = part == PicassoArmaturePart.Calf || part == PicassoArmaturePart.Foot || (part == PicassoArmaturePart.Leg && IsLeg( parentPart ));
					if ( lower ) legLower |= side;
					else legUpper |= side;
				}
				if ( !IsLeg( parentPart ) )
				{
					legRoots++;
					// The legs hang from the pelvis, or from the spine's lowest bone when nothing is called a pelvis
					if ( parentPart == PicassoArmaturePart.Pelvis || parentPart == PicassoArmaturePart.Spine ) hips = true;
				}
			}
		}

		Upright = false;
		var known = UprightKnown( xs, ys, zs );
		var armSides = Bits( arms );
		var legSides = Bits( legs );
		var limbs = armSides + legSides + Bits( fronts ) + Bits( hinds );

		if ( machines >= 2 && limbs < 2 )
		{
			Decide( PicassoModelKind.NotBody, "Machine parts (wheels, doors, a turret), no limbs" );
			return;
		}
		// A craft: engine parts and nothing to see with (HL2's dropship has legs and arms, thrusters and no head)
		if ( machines >= 2 && !head && !neck )
		{
			Decide( PicassoModelKind.NotBody, "A machine: thrusters, rotors or wheels and no head" );
			return;
		}

		// A human is the whole set: a pelvis, a spine and a head, both arms (upper and lower) and both legs (upper and
		// lower), standing up. Hands or arms alone, a torso or a bust are parts, never a body. Read before four legs: bones
		// only marked front or back (a skirt's, a cape's) don't make a standing human an animal
		var standing = !known || Upright;
		var wholeArms = Bits( armUpper & armLower ) == 2;
		var wholeLegs = Bits( legUpper & legLower ) == 2;
		if ( wholeArms && wholeLegs && head && spine && (pelvis || hips) && standing && !birdy )
		{
			Decide( PicassoModelKind.Human, wings != 0 ? "A human with wings" : tail ? "A human with a tail" : "Arms, legs, a spine and a head" );
			MapHuman();
			return;
		}

		if ( fronts != 0 && (hinds != 0 || legs != 0) )
		{
			Decide( PicassoModelKind.Animal, tail ? "Four legs and a tail" : "Four legs" );
			MapAnimal();
			return;
		}

		if ( (wings != 0 || birdy) && (legSides > 0 || hinds != 0 || head) )
		{
			Decide( PicassoModelKind.Bird, legSides > 0 ? "Wings and legs" : "Wings" );
			MapAnimal();
			return;
		}

		if ( armSides >= 1 && legSides >= 1 && head && standing )
		{
			Decide( PicassoModelKind.NotBody, "Part of a body: a human needs a pelvis, a spine, a head, both arms and both legs" );
			return;
		}

		if ( armSides >= 1 && legSides >= 1 && known && !Upright )
		{
			Decide( PicassoModelKind.Animal, "Four legs on a level body" );
			MapAnimal();
			return;
		}

		if ( (legSides == 2 || Bits( hinds ) == 2) && (tail || neck) )
		{
			Decide( PicassoModelKind.Animal, "Two legs with a " + (tail ? "tail" : "neck") );
			MapAnimal();
			return;
		}

		if ( legRoots >= 4 && (head || spine || pelvis) )
		{
			Decide( PicassoModelKind.Animal, legRoots + " legs" );
			MapAnimal();
			return;
		}

		Decide( PicassoModelKind.NotBody, "No limbs to walk on" );
	}

	void Decide( PicassoModelKind kind, string reason )
	{
		Kind = kind;
		Reason = reason;
	}

	static bool IsArm( PicassoArmaturePart part ) => part == PicassoArmaturePart.Shoulder || part == PicassoArmaturePart.UpperArm
		|| part == PicassoArmaturePart.Forearm || part == PicassoArmaturePart.Hand || part == PicassoArmaturePart.Arm;

	static bool IsLeg( PicassoArmaturePart part ) => part == PicassoArmaturePart.Thigh || part == PicassoArmaturePart.Calf
		|| part == PicassoArmaturePart.Foot || part == PicassoArmaturePart.Leg;

	static int Bits( int mask ) => ((mask & Left) != 0 ? 1 : 0) + ((mask & Right) != 0 ? 1 : 0);

	int DepthOf( int index )
	{
		var depth = 0;
		var at = index;
		while ( depth < 512 )
		{
			var parent = at >= 0 && at < _parents.Count ? _parents[at] : -1;
			if ( parent < 0 || parent >= _names.Count || parent == at ) break;
			at = parent;
			depth++;
		}
		return depth;
	}

	// Whether the bind positions tell: sets Upright from the pelvis (or the spine's lowest) to the head (or the neck)
	bool UprightKnown( List<float> xs, List<float> ys, List<float> zs )
	{
		if ( xs is null || ys is null || zs is null || xs.Count != BoneCount || ys.Count != BoneCount || zs.Count != BoneCount ) return false;
		var bottom = RootMost( PicassoArmaturePart.Pelvis, 0, 0 );
		if ( bottom < 0 ) bottom = RootMost( PicassoArmaturePart.Spine, 0, 0 );
		var top = RootMost( PicassoArmaturePart.Head, 0, 0 );
		if ( top < 0 ) top = RootMost( PicassoArmaturePart.Neck, 0, 0 );
		if ( bottom < 0 || top < 0 || bottom == top ) return false;
		var dx = xs[top] - xs[bottom];
		var dy = ys[top] - ys[bottom];
		var dz = zs[top] - zs[bottom];
		if ( dx * dx + dy * dy + dz * dz < 0.0001f ) return false;
		Upright = dz > 0f && dz * dz > dx * dx + dy * dy;
		return true;
	}

	// ------------------------------------------------------------------ roles

	void MapHuman()
	{
		MapTrunk();
		MapSide( Left, "_L" );
		MapSide( Right, "_R" );
		var tail = RootMost( PicassoArmaturePart.Tail, 0, 0 );
		if ( tail >= 0 ) Roles["tail_0"] = _names[tail];
		MapWings();
	}

	void MapAnimal()
	{
		MapTrunk();
		var tail = RootMost( PicassoArmaturePart.Tail, 0, 0 );
		if ( tail >= 0 ) Roles["tail_0"] = _names[tail];
		MapWings();
		// Feet: front ones stand for the citizen's hands, hind (or plain) ones for its ankles
		MapFoot( Left, "_L" );
		MapFoot( Right, "_R" );
	}

	void MapTrunk()
	{
		var head = RootMost( PicassoArmaturePart.Head, 0, 0 );
		if ( head >= 0 ) Roles["head"] = _names[head];
		var pelvis = RootMost( PicassoArmaturePart.Pelvis, 0, 0 );

		// The spine bones on the way from the head down (root first); without a head, every spine bone
		var spine = new List<int>();
		var neck = -1;
		var at = head >= 0 ? _parents[head] : -1;
		for ( int guard = 0; guard < 512 && at >= 0 && at < _names.Count; guard++ )
		{
			var part = Parts[at];
			if ( part == PicassoArmaturePart.Neck ) neck = at;
			else if ( part == PicassoArmaturePart.Spine ) spine.Insert( 0, at );
			else if ( part == PicassoArmaturePart.Pelvis && pelvis < 0 ) pelvis = at;
			at = _parents[at];
		}
		if ( spine.Count == 0 )
			for ( int i = 0; i < Parts.Count; i++ )
				if ( Parts[i] == PicassoArmaturePart.Spine ) spine.Add( i );
		if ( neck < 0 ) neck = RootMost( PicassoArmaturePart.Neck, 0, 0 );

		if ( pelvis < 0 && spine.Count > 0 && _parents[spine[0]] >= 0 ) pelvis = _parents[spine[0]];
		if ( pelvis >= 0 ) Roles["pelvis"] = _names[pelvis];
		if ( spine.Count > 0 )
		{
			Roles["spine_0"] = _names[spine[0]];
			Roles["spine_1"] = _names[spine[spine.Count / 2]];
			Roles["spine_2"] = _names[spine[spine.Count - 1]];
		}
		if ( neck >= 0 ) Roles["neck_0"] = _names[neck];
	}

	void MapSide( int side, string suffix )
	{
		Put( "clavicle" + suffix, RootMost( PicassoArmaturePart.Shoulder, side, 0 ) );
		var upper = RootMost( PicassoArmaturePart.UpperArm, side, 0 );
		var arm = RootMost( PicassoArmaturePart.Arm, side, 0 );
		if ( upper < 0 ) upper = arm;
		Put( "arm_upper" + suffix, upper );
		var lower = RootMost( PicassoArmaturePart.Forearm, side, 0 );
		if ( lower < 0 && upper >= 0 ) lower = ChildOf( upper );
		Put( "arm_lower" + suffix, lower );
		Put( "hand" + suffix, RootMost( PicassoArmaturePart.Hand, side, 0 ) );
		Put( "leg_upper" + suffix, RootMost( PicassoArmaturePart.Thigh, side, 0 ) );
		var calf = RootMost( PicassoArmaturePart.Calf, side, 0 );
		if ( calf < 0 ) calf = RootMost( PicassoArmaturePart.Leg, side, 0 );
		Put( "leg_lower" + suffix, calf );
		var foot = RootMost( PicassoArmaturePart.Foot, side, 0 );
		Put( "ankle" + suffix, foot );
		if ( foot >= 0 ) Put( "ball" + suffix, DigitUnder( foot ) );
	}

	void MapWings()
	{
		Put( "wing_L", RootMost( PicassoArmaturePart.Wing, Left, 0 ) );
		Put( "wing_R", RootMost( PicassoArmaturePart.Wing, Right, 0 ) );
	}

	void MapFoot( int side, string suffix )
	{
		var front = DeepestLeg( side, Front );
		var hind = DeepestLeg( side, Hind );
		if ( hind < 0 ) hind = DeepestLeg( side, 0 );
		Put( "hand" + suffix, front );
		Put( "ankle" + suffix, hind );
	}

	// The foot (or the deepest leg bone) on one side and end
	int DeepestLeg( int side, int end )
	{
		var foot = RootMost( PicassoArmaturePart.Foot, side, end );
		if ( foot >= 0 ) return foot;
		var best = -1;
		for ( int i = 0; i < Parts.Count; i++ )
		{
			var part = Parts[i];
			var isEnd = end == Front ? (IsLeg( part ) || IsArm( part )) && (_ends[i] == Front || (_ends[i] == 0 && IsArm( part ))) : IsLeg( part ) && _ends[i] == end;
			if ( !isEnd || _sides[i] != side ) continue;
			if ( best < 0 || _depths[i] > _depths[best] ) best = i;
		}
		return best;
	}

	void Put( string role, int bone )
	{
		if ( bone >= 0 && bone < _names.Count ) Roles[role] = _names[bone];
	}

	// The shallowest bone of a part (on a side, at an end; 0 for any), first in order on a tie; -1 for none
	int RootMost( PicassoArmaturePart part, int side, int end )
	{
		var best = -1;
		for ( int i = 0; i < Parts.Count; i++ )
		{
			if ( Parts[i] != part ) continue;
			if ( side != 0 && _sides[i] != side ) continue;
			if ( end != 0 && _ends[i] != end ) continue;
			if ( best < 0 || _depths[i] < _depths[best] ) best = i;
		}
		return best;
	}

	int ChildOf( int bone )
	{
		for ( int i = 0; i < _parents.Count; i++ )
			if ( _parents[i] == bone && i < Parts.Count && Parts[i] != PicassoArmaturePart.Other ) return i;
		for ( int i = 0; i < _parents.Count; i++ )
			if ( _parents[i] == bone ) return i;
		return -1;
	}

	int DigitUnder( int bone )
	{
		for ( int i = 0; i < _parents.Count; i++ )
			if ( _parents[i] == bone && i < Parts.Count && Parts[i] == PicassoArmaturePart.Digit ) return i;
		return -1;
	}

	// ------------------------------------------------------------------ names

	/// <summary>Reads one bone name: sets the part, the side (1 left, 2 right, 0 none) and the end (1 front, 2 hind, 0 none).</summary>
	void Analyse( string name )
	{
		_part = PicassoArmaturePart.Other;
		_side = 0;
		_end = 0;

		var text = (name ?? "").ToLowerInvariant().Replace( '.', '_' ).Replace( ':', '_' ).Replace( '-', '_' ).Replace( ' ', '_' ).Replace( '|', '_' ).Replace( '/', '_' );
		if ( text.Contains( "left" ) )
		{
			_side = Left;
			text = text.Replace( "left", "_" );
		}
		else if ( text.Contains( "right" ) )
		{
			_side = Right;
			text = text.Replace( "right", "_" );
		}

		// Side and end tokens ("l", "r", "fl", "rr"...) come out; what is left is read as one word. "hip" counts only as a
		// word of its own ("Hips", "L_Hip"): inside another ("D_ship") it is nothing
		var core = "";
		var helper = false;
		_hip = false;
		foreach ( var token in text.Split( '_' ) )
		{
			if ( token == "" ) continue;
			if ( IsWord( token, _helperTokens ) ) helper = true;
			if ( IsWord( token, _hipWords ) ) _hip = true;
			var kept = Token( token );
			core += kept;
		}

		// Front and hind marks, never read inside "forearm" (it holds "fore" and "rear": every Valve biped's forearm read
		// as a hind leg, so HL2's zombie torsos were animals) or "forehead"
		var marks = core.Replace( "forearm", "" ).Replace( "forehead", "" );
		if ( marks.Contains( "front" ) || marks.Contains( "fore" ) ) _end = Front;
		else if ( marks.Contains( "hind" ) || marks.Contains( "rear" ) || marks.Contains( "backleg" ) || marks.Contains( "backfoot" ) || marks.Contains( "backpaw" ) ) _end = Hind;

		if ( helper || Any( core, _helpers ) )
		{
			_part = PicassoArmaturePart.Other;
			return;
		}
		_part = PartOf( core );
		// "Horse_FL_Upper": a bone marked front or hind and nothing else is a leg's
		if ( _part == PicassoArmaturePart.Other && _end != 0 && !Any( core, _face ) && !Any( core, _garments ) ) _part = PicassoArmaturePart.Leg;
		// A sided "hip" is the thigh's joint; a centred one the pelvis
		if ( _part == PicassoArmaturePart.Pelvis && _side != 0 ) _part = PicassoArmaturePart.Thigh;
	}

	// A token without its side or end marks (setting them); "" when the token was only that
	string Token( string token )
	{
		switch ( token )
		{
			case "l":
			case "lft":
				_side = Left;
				return "";
			case "r":
			case "rt":
			case "rgt":
				_side = Right;
				return "";
			case "fl":
			case "lf":
				_side = Left;
				_end = Front;
				return "front";
			case "fr":
			case "rf":
				_side = Right;
				_end = Front;
				return "front";
			case "bl":
			case "lb":
			case "hl":
			case "lh":
			case "rl":
				_side = Left;
				_end = Hind;
				return "hind";
			case "br":
			case "rb":
			case "hr":
			case "rh":
			case "rr":
				_side = Right;
				_end = Hind;
				return "hind";
		}
		return token;
	}

	PicassoArmaturePart PartOf( string core )
	{
		if ( core == "" ) return PicassoArmaturePart.Other;
		if ( Any( core, _machine ) ) return PicassoArmaturePart.Machine;
		if ( core.Contains( "wing" ) ) return PicassoArmaturePart.Wing;
		if ( core.Contains( "ponytail" ) ) return PicassoArmaturePart.Other;
		if ( core.Contains( "tail" ) ) return PicassoArmaturePart.Tail;
		if ( Any( core, _digits ) && !core.Contains( "hand" ) && !core.Contains( "foot" ) ) return PicassoArmaturePart.Digit;
		if ( Any( core, _forearm ) ) return PicassoArmaturePart.Forearm;
		if ( Any( core, _upperArm ) ) return PicassoArmaturePart.UpperArm;
		if ( Any( core, _shoulder ) ) return PicassoArmaturePart.Shoulder;
		if ( Any( core, _hand ) ) return PicassoArmaturePart.Hand;
		if ( Any( core, _thigh ) ) return PicassoArmaturePart.Thigh;
		if ( Any( core, _calf ) ) return PicassoArmaturePart.Calf;
		if ( Any( core, _foot ) ) return PicassoArmaturePart.Foot;
		if ( core.Contains( "leg" ) ) return PicassoArmaturePart.Leg;
		if ( core.Contains( "arm" ) && !core.Contains( "armo" ) ) return PicassoArmaturePart.Arm;
		if ( Any( core, _face ) ) return PicassoArmaturePart.Other;
		if ( core.Contains( "neck" ) ) return PicassoArmaturePart.Neck;
		if ( core.Contains( "head" ) || core.Contains( "skull" ) || core.Contains( "cranium" ) ) return PicassoArmaturePart.Head;
		if ( core.Contains( "pelvis" ) || _hip ) return PicassoArmaturePart.Pelvis;
		if ( Any( core, _spine ) ) return PicassoArmaturePart.Spine;
		return PicassoArmaturePart.Other;
	}

	// Whether the token is one of the words, digits after it aside ("end1", "ik2")
	static bool IsWord( string token, string[] words )
	{
		var bare = token.TrimEnd( '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' );
		foreach ( var word in words )
			if ( bare == word ) return true;
		return false;
	}

	static bool Any( string text, string[] words )
	{
		foreach ( var word in words )
			if ( text.Contains( word ) ) return true;
		return false;
	}
}
