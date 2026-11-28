/// <summary>
/// Every emote and preset pose Picasso offers, the network's ids for them. The citizen's own sequences where it has them
/// (waves, the dab, flexing, looking yourself over, fidgets, the Dresser's poses and more held frames), and Picasso's
/// own recorded emotes (<see cref="PicassoEmote.Track"/>, played bone by bone on any rig its bones map to): dance,
/// salute, cheer, clap, point, laugh, shrug. A body without a sequence skips that emote (shown as not available).
/// Engine-free.
/// </summary>
public sealed class PicassoEmoteCatalog
{
	List<PicassoEmote> _all = new List<PicassoEmote>();

	public PicassoEmoteCatalog()
	{
		// Emotes: the citizen's own
		Emote( "wave", "Wave", PicassoEmoteKind.Once, "AvatarMenu_Entry_Wave_01", "hello hi greet" );
		Emote( "wave-big", "Big wave", PicassoEmoteKind.Once, "AvatarMenu_Entry_Wave_02", "hello hi greet" );
		Emote( "wave-hello", "Wave hello", PicassoEmoteKind.Once, "AvatarMenu_Entry_Wave_03", "hello hi greet" );
		Emote( "dab", "Dab", PicassoEmoteKind.Once, "Dab", "celebrate" );
		Emote( "flex", "Flex", PicassoEmoteKind.Once, "AvatarMenu_Entry_Flex", "strong muscles" );
		Emote( "hop", "Hop in", PicassoEmoteKind.Once, "AvatarMenu_Entry_Jump", "jump arrive" );
		Emote( "show-off", "Show off", PicassoEmoteKind.Once, "IdleMenu_Special", "spin" );
		Emote( "look-arms", "Look at your arms", PicassoEmoteKind.Once, "AvatarMenu_ExamineArms_01", "examine" );
		Emote( "look-body", "Look yourself over", PicassoEmoteKind.Once, "AvatarMenu_ExamineBody_01", "examine" );
		Emote( "look-shoes", "Check your shoes", PicassoEmoteKind.Once, "AvatarMenu_ExamineLegs_01", "examine feet" );
		Emote( "look-hair", "Fix your hair", PicassoEmoteKind.Once, "AvatarMenu_ExamineHead_01", "examine head" );
		Emote( "fidget", "Fidget", PicassoEmoteKind.Loop, "Idle_Fidget_Large_01", "idle bored" );
		Emote( "fists", "Fists up", PicassoEmoteKind.Loop, "Melee_Punch_Idle_Standing_01", "fight box" );
		// Emotes: Picasso's own recordings
		Track( "dance", "Dance", PicassoEmoteKind.Loop, "party groove" );
		Track( "salute", "Salute", PicassoEmoteKind.Once, "respect military" );
		Track( "cheer", "Cheer", PicassoEmoteKind.Once, "celebrate hooray" );
		Track( "clap", "Clap", PicassoEmoteKind.Loop, "applause" );
		Track( "point", "Point", PicassoEmoteKind.Once, "there look" );
		Track( "laugh", "Laugh", PicassoEmoteKind.Once, "funny lol" );
		Track( "shrug", "Shrug", PicassoEmoteKind.Once, "dunno whatever" );

		// Poses: the Dresser's, then more held frames
		Pose( "pose-default", "Default", "IdlePose_Default", 0f, false, "stand" );
		Pose( "pose-stance-1", "Stance 1", "IdlePose_01_R", 0f, false, "stand" );
		Pose( "pose-stance-2", "Stance 2", "IdlePose_02", 0f, false, "stand" );
		Pose( "pose-stance-3", "Stance 3", "IdlePose_03", 0f, false, "stand" );
		Pose( "pose-stance-4", "Stance 4", "IdlePose_04_R", 0f, false, "stand" );
		Pose( "pose-stance-5", "Stance 5", "IdlePose_05", 0f, false, "stand" );
		Pose( "pose-stance-6", "Stance 6", "IdlePose_06", 0f, false, "stand" );
		Pose( "pose-stance-7", "Stance 7", "IdlePose_07_R", 0f, false, "stand" );
		Pose( "pose-crouch", "Crouch", "CrouchIdlePose_Low", 0f, false, "duck" );
		Pose( "pose-kneel", "Kneel", "CrouchIdlePose_Default", 0f, false, "duck" );
		Pose( "pose-sit", "Sit", "SitPose_Default", 0f, false, "chair" );
		Pose( "pose-sit-arms", "Sit, arms up", "SitPose_RaiseArms", 0f, false, "chair" );
		Pose( "pose-sit-back", "Sit back", "SitPose_01", 0f, false, "chair relax" );
		Pose( "pose-sit-side", "Sit sideways", "SitPose_02_R", 0f, false, "chair" );
		Pose( "pose-floor", "Sit on the floor", "SitGroundPose_Default", 0f, false, "ground" );
		Pose( "pose-floor-2", "Sit on the floor 2", "SitGroundPose_01", 0f, false, "ground" );
		Pose( "pose-floor-3", "Sit on the floor 3", "SitGroundPose_02", 0f, false, "ground" );
		Pose( "pose-floor-4", "Sit on the floor 4", "SitGroundPose_03", 0f, false, "ground" );
		Pose( "pose-float", "Float", "Noclip_Idle", 0f, false, "fly" );
		Pose( "pose-airborne", "Mid-air", "Airborne_C", 0f, false, "jump fall" );
		Pose( "pose-hang", "Hang on", "LedgeGrab_Idle", 0f, false, "ledge climb" );
		Pose( "pose-guard", "Guard", "Melee_Punch_Pose_Standing_Block_01", 0f, false, "fight block" );
		Pose( "pose-carry", "Carry", "HoldItem_2H_Pose_Standing_01", 0f, false, "hold box" );
		Pose( "pose-hold", "Hold out", "HoldItem_RH_Pose_Standing_01", 0f, false, "hand" );
		Pose( "pose-pistol", "Aim a pistol", "Pistol_2H_Pose_Standing_01", 0f, false, "gun" );
		Pose( "pose-rifle", "Aim a rifle", "SMG_2H_Pose_Standing_01", 0f, false, "gun" );
		Pose( "pose-unicycle", "Unicycle", "Unicycle_Pose_Default", 0f, false, "ride" );
		Pose( "pose-roll", "Roll", "Roll_N", 0.4f, false, "tumble" );
		Pose( "pose-a", "A-pose", "bindPose", 0f, false, "model reference" );
		Pose( "pose-t", "T-pose", "bindPose", 0f, true, "model reference" );
	}

	public List<PicassoEmote> All => _all;

	/// <summary>The emote with <paramref name="id"/>, or null.</summary>
	public PicassoEmote Find( string id )
	{
		foreach ( var emote in _all )
			if ( emote.Id == id ) return emote;
		return null;
	}

	/// <summary>Emotes (not poses), or poses, matching <paramref name="search"/> (any word in the name or words; "" for all).</summary>
	public List<PicassoEmote> Matching( bool poses, string search )
	{
		var found = new List<PicassoEmote>();
		var wanted = (search ?? "").Trim().ToLowerInvariant();
		foreach ( var emote in _all )
		{
			if ( emote.IsPose != poses ) continue;
			if ( wanted != "" && !(emote.Name + " " + emote.Words).ToLowerInvariant().Contains( wanted ) ) continue;
			found.Add( emote );
		}
		return found;
	}

	void Emote( string id, string name, PicassoEmoteKind kind, string sequence, string words )
	{
		var emote = new PicassoEmote();
		emote.Id = id;
		emote.Name = name;
		emote.Kind = kind;
		emote.Sequence = sequence;
		emote.Words = words;
		_all.Add( emote );
	}

	void Track( string id, string name, PicassoEmoteKind kind, string words )
	{
		Emote( id, name, kind, "", words );
		_all[_all.Count - 1].Track = id;
	}

	void Pose( string id, string name, string sequence, float frame, bool armsLevel, string words )
	{
		Emote( id, name, PicassoEmoteKind.Pose, sequence, words );
		var pose = _all[_all.Count - 1];
		pose.Frame = frame;
		pose.ArmsLevel = armsLevel;
	}
}
