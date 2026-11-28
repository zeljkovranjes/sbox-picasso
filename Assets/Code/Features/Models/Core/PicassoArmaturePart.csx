/// <summary>What one bone of an armature is, read from its name (see <see cref="PicassoArmature"/>).</summary>
public enum PicassoArmaturePart
{
	/// <summary>Nothing known (a helper, a twist bone, a face bone, a generic name).</summary>
	Other,
	Pelvis,
	Spine,
	Neck,
	Head,
	Shoulder,
	UpperArm,
	Forearm,
	Hand,
	/// <summary>"arm" alone: an upper arm on a human rig (Mixamo's LeftArm), a front leg on some animal rigs.</summary>
	Arm,
	Thigh,
	Calf,
	Foot,
	/// <summary>"leg" alone: a lower leg on a human rig (Mixamo's LeftLeg), any leg on an animal rig.</summary>
	Leg,
	Tail,
	Wing,
	/// <summary>Fingers and toes.</summary>
	Digit,
	/// <summary>Wheels, doors, turrets: a machine's parts.</summary>
	Machine
}
