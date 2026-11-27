/// <summary>
/// The Dresser's preset poses, the default first: the citizen's own still sequences (standing idles, crouching,
/// sitting, floating) and the two modelling poses, A-pose (its bind pose) and T-pose (the bind pose, arms raised level).
/// A pose a model lacks is skipped where it is shown.
/// </summary>
public sealed class PicassoPoses
{
	List<PicassoPose> _all = new List<PicassoPose>();

	public PicassoPoses()
	{
		Add( "Default", "IdlePose_Default", false );
		Add( "Stance 1", "IdlePose_01_R", false );
		Add( "Stance 2", "IdlePose_02", false );
		Add( "Stance 3", "IdlePose_03", false );
		Add( "Stance 4", "IdlePose_04_R", false );
		Add( "Stance 5", "IdlePose_05", false );
		Add( "Stance 6", "IdlePose_06", false );
		Add( "Stance 7", "IdlePose_07_R", false );
		Add( "Crouch", "CrouchIdlePose_Low", false );
		Add( "Sit", "SitPose_Default", false );
		Add( "Sit, arms up", "SitPose_RaiseArms", false );
		Add( "Sit on the floor", "SitGroundPose_Default", false );
		Add( "Float", "Noclip_Idle", false );
		Add( "A-pose", "bindPose", false );
		Add( "T-pose", "bindPose", true );
	}

	public List<PicassoPose> All => _all;

	/// <summary>The pose the Dresser opens in.</summary>
	public PicassoPose Default => _all[0];

	void Add( string name, string sequence, bool armsLevel )
	{
		var pose = new PicassoPose();
		pose.Name = name;
		pose.Sequence = sequence;
		pose.ArmsLevel = armsLevel;
		_all.Add( pose );
	}
}
