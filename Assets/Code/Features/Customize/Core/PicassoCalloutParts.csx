/// <summary>
/// The callouts Customize shows: Head, Torso, Hands and Feet start in the right column, Face, Arms and Legs in the
/// left, so neither side crowds. Point names cover the citizen first, then common names on other player models.
/// Each part also says what its panel edits and how near the camera comes. Also names the spine's ends (pelvis,
/// head), the middle line a label picks its side by.
/// </summary>
public sealed class PicassoCalloutParts
{
	List<PicassoCalloutPart> _parts = new List<PicassoCalloutPart>();

	/// <summary>The spine's lower end on the citizen and other common skeletons.</summary>
	public List<string> PelvisPoints { get; set; } = new List<string> { "pelvis", "Hips", "hips", "spine_0", "Spine" };

	/// <summary>The spine's upper end.</summary>
	public List<string> HeadPoints { get; set; } = new List<string> { "head", "Head", "neck_0", "Neck" };

	public PicassoCalloutParts()
	{
		var head = Add( "Head", 1, 0f, -1f, new string[] { "hat", "head", "Head" }, new string[0] );
		head.BodyGroups.AddRange( new string[] { "head", "hair", "hat", "helmet", "beard", "eyebrows" } );
		head.FocusDistance = 30f;
		// The camera looks straight at the face; the panel stands beside it
		head.LooksStraight = true;
		head.Paint = "face";
		head.FocusPoints.AddRange( new string[] { "eyes", "head", "Head" } );

		var face = Add( "Face", -1, 1.5f, -1.5f, new string[] { "eyes", "head", "Head" }, new string[0] );
		face.FrontOnly = true;
		// Opens as the face itself to shape, with a drawn head beside it; the panel only for a model without its features
		face.Sculpts = true;
		face.EditsFace = true;
		face.FocusDistance = 26f;
		face.FocusPoints.AddRange( new string[] { "eyes", "head", "Head" } );

		var torso = Add( "Torso", 1, 4f, 0f, new string[] { "spine_2", "spine_1", "chest", "Chest", "spine", "Spine" }, new string[0] );
		torso.FrontOnly = true;
		torso.EditsSkin = true;
		torso.BodyGroups.AddRange( new string[] { "chest", "torso", "body", "shirt", "jacket" } );
		torso.TakesOtherGroups = true;
		// On the middle line: its label stays right
		torso.KeepsColumn = true;
		torso.FocusDistance = 60f;
		torso.LooksStraight = true;
		torso.Paint = "chest";
		torso.FocusPoints.AddRange( new string[] { "spine_2", "spine_1", "chest", "Chest", "spine", "Spine" } );

		var arms = Add( "Arms", -1, 0f, 0f,
			new string[] { "arm_lower_L", "forearm_L", "lowerarm_l", "LeftForeArm" },
			new string[] { "arm_lower_R", "forearm_R", "lowerarm_r", "RightForeArm" } );
		arms.BodyGroups.AddRange( new string[] { "arms", "sleeves" } );
		arms.FocusDistance = 70f;
		// The citizen's arms are part of its chest piece, so they share the torso's paint
		Limb( arms, "chest", 4f );

		var hands = Add( "Hands", 1, 0f, 0f,
			new string[] { "hand_R", "hand_r", "RightHand" },
			new string[] { "hand_L", "hand_l", "LeftHand" } );
		hands.BodyGroups.AddRange( new string[] { "hands", "gloves" } );
		hands.FocusDistance = 45f;
		Limb( hands, "hands", 6f );

		var legs = Add( "Legs", -1, 1f, 0f,
			new string[] { "leg_lower_L", "calf_l", "shin_L", "LeftLeg" },
			new string[] { "leg_lower_R", "calf_r", "shin_R", "RightLeg" } );
		legs.BodyGroups.AddRange( new string[] { "legs", "pants", "trousers" } );
		legs.FocusDistance = 64f;
		Limb( legs, "legs", 12f );

		var feet = Add( "Feet", 1, 2f, 0f,
			new string[] { "ankle_R", "foot_R", "foot_r", "RightFoot" },
			new string[] { "ankle_L", "foot_L", "foot_l", "LeftFoot" } );
		feet.BodyGroups.AddRange( new string[] { "feet", "shoes" } );
		feet.FocusDistance = 42f;
		Limb( feet, "feet", 22f );
	}

	// Arms, hands, legs and feet: the camera looks at the pair together, from <paramref name="down"/> degrees above level
	static void Limb( PicassoCalloutPart part, string piece, float down )
	{
		part.LooksStraight = true;
		part.Paint = piece;
		part.FocusDown = down;
	}

	/// <summary>
	/// Customize's Eyes: on the eyes, in the right column (the Face stands left of the same point), a front-only part
	/// the camera comes close and straight on to. Shown only on a model whose eyes can be changed. The Dresser's shelves
	/// don't have it.
	/// </summary>
	public void AddEyes()
	{
		var eyes = Add( "Eyes", 1, 2f, 0.5f, new string[] { "eyes" }, new string[0] );
		eyes.FrontOnly = true;
		eyes.EditsEyes = true;
		eyes.LooksStraight = true;
		// Between the eyes, on the middle line: its label stays right
		eyes.KeepsColumn = true;
		eyes.FocusDistance = 16f;
		eyes.FocusPoints.Add( "eyes" );
	}

	/// <summary>
	/// The Dresser's extra part, for its accessories shelf: at the neck, in the left column (balancing Face, Arms and Legs
	/// against Head, Torso, Hands and Feet). Customize doesn't show it.
	/// </summary>
	public void AddAccessories()
	{
		Add( "Accessories", -1, 2f, 0f, new string[] { "neck_0", "neck_1", "neck", "Neck", "spine_2" }, new string[0] );
	}

	public List<PicassoCalloutPart> All => _parts;

	/// <summary>
	/// The name of the part whose panel a body group belongs in: the part naming it (any case), else the part that
	/// takes the rest; "" if none does.
	/// </summary>
	public string OwnerOf( string group )
	{
		var name = group.ToLowerInvariant();
		var rest = "";
		foreach ( var part in _parts )
		{
			if ( part.BodyGroups.Contains( name ) ) return part.Name;
			if ( part.TakesOtherGroups ) rest = part.Name;
		}
		return rest;
	}

	PicassoCalloutPart Add( string name, int column, float anchorForward, float anchorUp, string[] points, string[] mirrorPoints )
	{
		var part = new PicassoCalloutPart();
		part.Name = name;
		part.Column = column;
		part.AnchorForward = anchorForward;
		part.AnchorUp = anchorUp;
		part.Points.AddRange( points );
		part.MirrorPoints.AddRange( mirrorPoints );
		_parts.Add( part );
		return part;
	}
}
