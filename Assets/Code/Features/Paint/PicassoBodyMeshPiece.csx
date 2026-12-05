/// <summary>
/// One mesh of the body model at full detail (the citizen's chest, hands, legs, feet, each head, its eyes and jaw):
/// where its triangles and vertices sit in the model's arrays, the body groups that show it, the part its group is
/// named for, and the layer it paints on ("" for one that takes no paint, like the eyes, which still hide what is
/// behind them). Its triangles are bucketed by the bone they follow once its vertices are bound.
/// </summary>
public sealed class PicassoBodyMeshPiece
{
	public string Name { get; set; } = "";

	/// <summary>Its place among the model's pieces.</summary>
	public int Index { get; set; }
	public ulong GroupMask { get; set; }
	public int GroupPart { get; set; }
	public string Layer { get; set; } = "";

	/// <summary>The material target its layer's paint is put on: "skin" or "face".</summary>
	public string Target { get; set; } = "";

	/// <summary>Whether its material is body skin (<see cref="PicassoPaintOverlay.IsSkin"/>): on clothing, the bare skin it brings (a shirt's arms).</summary>
	public bool Skin { get; set; }

	/// <summary>
	/// Whether some of its triangles lie one texture width to the left (the right side reusing the left side's texture),
	/// painted on its layer's mirrored side (<see cref="PicassoBodyMesh.MirrorSuffix"/>). Known once it is bucketed.
	/// </summary>
	public bool Mirrored { get; set; }

	public int IndexStart { get; set; }
	public int IndexCount { get; set; }
	public int VertexStart { get; set; }
	public int VertexCount { get; set; }

	/// <summary>Whether its vertices are bound to bones and its triangles bucketed: it can be hit and masked.</summary>
	public bool Ready { get; set; }

	public List<PicassoBodyMeshBucket> Buckets { get; set; } = new List<PicassoBodyMeshBucket>();

	/// <summary>Its buckets again, by the bone they follow, each bone's inside one sphere.</summary>
	public List<PicassoBodyMeshBoneGroup> Bones { get; set; } = new List<PicassoBodyMeshBoneGroup>();

	/// <summary>Whether a renderer showing <paramref name="mask"/> (its BodyGroups) draws it.</summary>
	public bool ShownBy( ulong mask ) => (GroupMask & mask) != 0UL;
}
