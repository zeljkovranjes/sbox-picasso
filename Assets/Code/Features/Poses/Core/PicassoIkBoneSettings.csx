/// <summary>
/// Stiffness, rotation limits and preferred angles of one bone the pose editor's IK solves (Unreal PBIK's
/// FBoneSettings). Angles in degrees, about the bone's own axes in the reference pose.
/// </summary>
public sealed class PicassoIkBoneSettings
{
	/// <summary>0 to 1: higher resists turning, so other bones make up for it.</summary>
	public float RotationStiffness { get; set; }
	/// <summary>0 to 1: higher resists moving.</summary>
	public float PositionStiffness { get; set; }
	public PicassoIkLimit X { get; set; } = PicassoIkLimit.Free;
	public float MinX { get; set; }
	public float MaxX { get; set; }
	public PicassoIkLimit Y { get; set; } = PicassoIkLimit.Free;
	public float MinY { get; set; }
	public float MaxY { get; set; }
	public PicassoIkLimit Z { get; set; } = PicassoIkLimit.Free;
	public float MinZ { get; set; }
	public float MaxZ { get; set; }
	/// <summary>Bends towards <see cref="PreferredAngles"/> as its chain gets squashed (knees, elbows).</summary>
	public bool UsePreferredAngles { get; set; }
	public Angles PreferredAngles { get; set; }

	public void CopyFrom( PicassoIkBoneSettings other )
	{
		RotationStiffness = other.RotationStiffness;
		PositionStiffness = other.PositionStiffness;
		X = other.X;
		MinX = other.MinX;
		MaxX = other.MaxX;
		Y = other.Y;
		MinY = other.MinY;
		MaxY = other.MaxY;
		Z = other.Z;
		MinZ = other.MinZ;
		MaxZ = other.MaxZ;
		UsePreferredAngles = other.UsePreferredAngles;
		PreferredAngles = other.PreferredAngles;
	}
}
