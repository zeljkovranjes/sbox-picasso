/// <summary>
/// The buckets of one piece (<see cref="PicassoBodyMeshPiece"/>) that follow one bone, inside a sphere in the bone's own
/// space that holds every bucket's sphere: a ray that misses it misses all of them, so a hit tests a few bones' buckets
/// instead of every bucket.
/// </summary>
public sealed class PicassoBodyMeshBoneGroup
{
	public int Bone { get; set; }
	public Vector3 Centre { get; set; }
	public float Radius { get; set; }
	public List<PicassoBodyMeshBucket> Buckets { get; set; } = new List<PicassoBodyMeshBucket>();
}
