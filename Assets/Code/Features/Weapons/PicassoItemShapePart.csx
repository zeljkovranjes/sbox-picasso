/// <summary>
/// One part of an item's shape (<see cref="PicassoItemShape"/>): its name, its triangles (indices into the shape's
/// triangles), the body groups that show it, its bounds in the model's space, and a model of just this part, with
/// its own materials, made once.
/// </summary>
public sealed class PicassoItemShapePart
{
	public string Name { get; set; } = "";
	public List<int> Triangles { get; set; } = new List<int>();

	/// <summary>
	/// The bounds of each run of <see cref="PicassoItemShape.ChunkSize"/> triangles in <see cref="Triangles"/> (min x, y,
	/// z, max x, y, z: six numbers a run): a ray tests these first, then only the triangles of runs it passes through.
	/// </summary>
	public List<float> Chunks { get; set; } = new List<float>();

	/// <summary>The body-group bits that show it: shown when this shares a bit with the renderer's BodyGroups.</summary>
	public ulong Mask { get; set; }

	public Vector3 Min { get; set; }
	public Vector3 Max { get; set; }

	/// <summary>Just this part, in the model's space, with its own materials; null until built.</summary>
	public Model Model { get; set; }

	/// <summary>The material most of it is drawn with, as made (its bumps go under a finish).</summary>
	public Material Material { get; set; }

	/// <summary>Whether a renderer showing <paramref name="bodyGroups"/> draws it.</summary>
	public bool ShowsWith( ulong bodyGroups ) => (Mask & bodyGroups) != 0;
}
