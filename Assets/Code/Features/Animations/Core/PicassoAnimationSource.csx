/// <summary>
/// A pasted mocap clip as read (<see cref="PicassoAnimationBvh"/>, <see cref="PicassoAnimationGltf"/>) before it is
/// made Picasso's: its skeleton (names, parents first, each joint's rest offset, rotation and scale on its parent, in
/// the file's own axes and units) and, at <see cref="Fps"/>, every frame's local rotation and offset per joint.
/// <see cref="Solve"/> works out where joints are and how they are turned in the file's world. Engine-free.
/// </summary>
public sealed class PicassoAnimationSource
{
	/// <summary>What it was read from ("BVH", "glTF").</summary>
	public string Format { get; set; } = "";
	public List<string> Names { get; set; } = new List<string>();
	/// <summary>Each joint's parent (-1 for a root); always before the joint.</summary>
	public List<int> Parents { get; set; } = new List<int>();
	public List<Vector3> RestOffsets { get; set; } = new List<Vector3>();
	public List<Rotation> RestRotations { get; set; } = new List<Rotation>();
	public List<float> RestScales { get; set; } = new List<float>();

	public float Fps { get; set; } = 30f;
	public int Frames { get; private set; }
	/// <summary>Frame × joint local rotations and offsets.</summary>
	public Rotation[] Rotations { get; private set; } = new Rotation[0];
	public Vector3[] Offsets { get; private set; } = new Vector3[0];
	/// <summary>Frame × face shape amounts (<see cref="PicassoAnimationFaces"/>), empty when the take has no face (see <see cref="AllocateFaces"/>).</summary>
	public float[] Faces { get; private set; } = new float[0];
	public bool HasFaces => Faces.Length > 0;
	/// <summary>A note on what was done reading it ("Cut to the first 30 seconds"), "" for none.</summary>
	public string Note { get; set; } = "";

	public int Count => Names.Count;

	/// <summary>Adds a joint resting at <paramref name="offset"/>, turned <paramref name="rotation"/>, scaled <paramref name="scale"/> on <paramref name="parent"/>; returns its index.</summary>
	public int Add( string name, int parent, Vector3 offset, Rotation rotation, float scale )
	{
		Names.Add( name ?? "" );
		Parents.Add( parent );
		RestOffsets.Add( offset );
		RestRotations.Add( rotation );
		RestScales.Add( scale );
		return Names.Count - 1;
	}

	/// <summary>Makes room for <paramref name="frames"/> frames, each starting at the rest pose.</summary>
	public void Allocate( int frames )
	{
		Frames = Math.Max( frames, 0 );
		var count = Names.Count;
		Rotations = new Rotation[Frames * count];
		Offsets = new Vector3[Frames * count];
		for ( int f = 0; f < Frames; f++ )
			for ( int j = 0; j < count; j++ )
			{
				Rotations[f * count + j] = RestRotations[j];
				Offsets[f * count + j] = RestOffsets[j];
			}
	}

	/// <summary>Makes room for every frame's face (all 0), after <see cref="Allocate"/>.</summary>
	public void AllocateFaces() => Faces = new float[Frames * PicassoAnimationFaces.Count];

	public float Seconds => Frames <= 1 || Fps <= 0f ? 0f : (Frames - 1) / Fps;

	/// <summary>
	/// Frame <paramref name="frame"/>'s (-1: the rest pose) world rotation and position of every joint whose
	/// <paramref name="needed"/> is set (null: all), into <paramref name="rotations"/> and <paramref name="positions"/>.
	/// </summary>
	public void Solve( int frame, bool[] needed, Rotation[] rotations, Vector3[] positions, float[] scales )
	{
		var count = Names.Count;
		var at = frame < 0 ? -1 : frame * count;
		for ( int j = 0; j < count; j++ )
		{
			if ( needed is not null && !needed[j] ) continue;
			var local = at < 0 ? RestRotations[j] : Rotations[at + j];
			var offset = at < 0 ? RestOffsets[j] : Offsets[at + j];
			var parent = Parents[j];
			if ( parent < 0 )
			{
				rotations[j] = local;
				positions[j] = offset;
				scales[j] = RestScales[j];
				continue;
			}
			rotations[j] = rotations[parent] * local;
			positions[j] = positions[parent] + rotations[parent] * (offset * scales[parent]);
			scales[j] = scales[parent] * RestScales[j];
		}
	}
}
