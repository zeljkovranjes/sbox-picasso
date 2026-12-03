/// <summary>
/// What playing an animation needs of one model, read once per model (<see cref="PicassoAnimationSystem.RigOf"/>):
/// posing's skeleton and roles (<see cref="PicassoPoseBody"/>), which of its bones plays each of the 22 humanoid
/// bones, the turns that line its limbs' rest up with the citizen's (a T-pose model plays citizen-made animations
/// right), and how its hips' height compares (the pelvis's move is scaled by it).
/// </summary>
public sealed class PicassoAnimationRig
{
	public PicassoPoseBody Body { get; private set; }
	/// <summary>The skeleton's bone playing each humanoid bone (-1 for none).</summary>
	public int[] Bones { get; private set; } = new int[PicassoAnimationBones.Count];
	public Rotation[] Align { get; private set; } = new Rotation[PicassoAnimationBones.Count];
	public float HeightScale { get; private set; } = 1f;
	/// <summary>The bone the pelvis's move carries (-1: none).</summary>
	public int RootBone { get; private set; } = -1;
	/// <summary>Why animations can't play on it ("" when they can).</summary>
	public string Why { get; private set; } = "";
	/// <summary>This rig's rest, model space.</summary>
	public PicassoAnimationRest Rest { get; private set; } = new PicassoAnimationRest();

	/// <summary>Reads <paramref name="body"/> against <paramref name="citizen"/> (the citizen's rest; null: this is the citizen).</summary>
	public static PicassoAnimationRig Read( PicassoPoseBody body, PicassoAnimationRest citizen )
	{
		var rig = new PicassoAnimationRig();
		rig.Body = body;
		if ( body is null || !body.TakesPoses )
		{
			rig.Why = "This character has no human skeleton to play it on";
			return rig;
		}
		var skeleton = body.Skeleton;
		var found = 0;
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var name = body.BoneForRole.Invoke( PicassoAnimationBones.NameOf( b ) );
			var at = string.IsNullOrEmpty( name ) ? -1 : skeleton.IndexOf( name );
			rig.Bones[b] = at;
			if ( at < 0 ) continue;
			found++;
			rig.Rest.Set( b, skeleton.BindPositions[at] );
		}
		if ( rig.Bones[PicassoAnimationBones.Pelvis] < 0 || found < 10 )
		{
			rig.Why = "This character's skeleton has too few of the bones animations move";
			return rig;
		}
		rig.RootBone = skeleton.RootBone( body.BoneForRole );
		var onto = citizen ?? rig.Rest;
		rig.Rest.Align( onto, rig.Align );
		var mine = rig.Rest.Height;
		var theirs = onto.Height;
		rig.HeightScale = mine > 0f && theirs > 0f ? mine / theirs : 1f;
		return rig;
	}
}
