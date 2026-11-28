/// <summary>
/// Where a drawing over a layer's triangles has got (a part mask or a shade, a share a frame; see
/// <see cref="PicassoBodyMesh.DrawParts"/>): what it draws, its pass, its piece and its next triangle.
/// </summary>
public sealed class PicassoBodyMeshDraw
{
	/// <summary>What is being drawn (the layer, and for a shade the part kept); "" for nothing yet.</summary>
	public string Key { get; set; } = "";
	public int Pass { get; set; }
	public int Piece { get; set; }
	public int At { get; set; } = -1;

	/// <summary>Starts drawing <paramref name="key"/> from its first triangle.</summary>
	public void Start( string key )
	{
		Key = key;
		Pass = 0;
		Piece = 0;
		At = -1;
	}
}
