/// <summary>
/// Some triangles of one mesh (<see cref="Piece"/>) that follow one bone and lie in one small cube of its space, inside
/// a sphere in the bone's own space.
/// </summary>
public sealed class PicassoBodyMeshBucket
{
	public PicassoBodyMeshPiece Piece { get; set; }
	public int Bone { get; set; }
	public Vector3 Centre { get; set; }
	public float Radius { get; set; }

	/// <summary>Where it comes among all the pieces' buckets (its piece's place, then its own): hits sort ties by it.</summary>
	public int Order { get; set; }

	/// <summary>Each triangle by its first index in the model's index array.</summary>
	public List<int> Triangles { get; set; } = new List<int>();
}
