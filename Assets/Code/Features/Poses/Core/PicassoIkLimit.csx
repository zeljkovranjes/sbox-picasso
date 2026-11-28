/// <summary>How a bone may turn about one of its axes in the pose editor's full body IK (Unreal PBIK's ELimitType).</summary>
public enum PicassoIkLimit
{
	/// <summary>Turns freely about this axis.</summary>
	Free,
	/// <summary>Clamped between the axis' min and max angles, measured from the input pose.</summary>
	Limited,
	/// <summary>No turning about this axis.</summary>
	Locked
}
