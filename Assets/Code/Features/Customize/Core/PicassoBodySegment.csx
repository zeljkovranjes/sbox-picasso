/// <summary>
/// Which stretch of a skeleton a bone belongs to, read from its name and place (see <see cref="PicassoBodyDials.SegmentsOf"/>):
/// what the body dials (<see cref="PicassoBodyDial"/>) size. Twist and helper bones of a limb take their limb's.
/// </summary>
public enum PicassoBodySegment
{
	Other,
	Root,
	Pelvis,
	Waist,
	Chest,
	Neck,
	Head,
	Clavicle,
	UpperArm,
	LowerArm,
	Hand,
	Finger,
	UpperLeg,
	LowerLeg,
	Foot,
	Toe
}
