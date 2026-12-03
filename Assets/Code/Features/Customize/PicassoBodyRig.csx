/// <summary>
/// A player model's skeleton as the morpher needs it, read once per model: each bone's name, parent, stretch
/// (<see cref="PicassoBodySegment"/>) and side, its bind pose (model space), the order to pose bones in (parents
/// first), its main child (the next bone along its line: the forearm after the upper arm, the neck after the chest) and
/// the axis of its own space that line runs along (what <c>Length</c> stretches and <c>Girth</c> leaves alone).
/// </summary>
public sealed class PicassoBodyRig
{
	/// <summary>The model's path, as it was read for.</summary>
	public string Path { get; private set; } = "";

	public int Count { get; private set; }
	public string[] Names { get; private set; }
	public int[] Parents { get; private set; }
	public PicassoBodySegment[] Segments { get; private set; }
	public int[] Sides { get; private set; }
	public Vector3[] BindPositions { get; private set; }
	public Rotation[] BindRotations { get; private set; }

	/// <summary>Bone indices, every parent before its children.</summary>
	public int[] Order { get; private set; }

	/// <summary>Each bone's next bone along its line, or -1 at the end of a line.</summary>
	public int[] Main { get; private set; }

	/// <summary>Which axis of the bone's own space (0 x, 1 y, 2 z) its line runs along.</summary>
	public int[] Axes { get; private set; }

	/// <summary>The top of the model's mesh at rest (model space z, the feet at about 0).</summary>
	public float Top { get; private set; }

	/// <summary>Whether any dial has a stretch to size on this model.</summary>
	public bool HasSegments { get; private set; }

	public PicassoBodyRig( Model model, PicassoBodyDials dials )
	{
		Path = model.ResourcePath ?? "";
		Top = model.Bounds.Maxs.z;
		var count = model.BoneCount;
		Count = count;
		Names = new string[count];
		Parents = new int[count];
		Segments = new PicassoBodySegment[count];
		Sides = new int[count];
		BindPositions = new Vector3[count];
		BindRotations = new Rotation[count];
		Main = new int[count];
		Axes = new int[count];

		for ( int i = 0; i < count; i++ )
		{
			Names[i] = model.GetBoneName( i );
			Parents[i] = model.GetBoneParent( i );
			Sides[i] = dials.SideOf( Names[i] );
			var bind = model.GetBoneTransform( i );
			BindPositions[i] = bind.Position;
			BindRotations[i] = bind.Rotation;
		}
		dials.SegmentsOf( Names, Parents, Segments );
		for ( int i = 0; i < count; i++ )
			if ( Segments[i] != PicassoBodySegment.Other && Segments[i] != PicassoBodySegment.Root ) HasSegments = true;

		Order = ParentsFirst();
		FindLines();
	}

	// Bones in an order where each comes after its parent (models list them so already; kept safe for any that don't)
	int[] ParentsFirst()
	{
		var count = Count;
		var order = new int[count];
		var placed = new bool[count];
		var at = 0;
		while ( at < count )
		{
			var progressed = false;
			for ( int i = 0; i < count; i++ )
			{
				if ( placed[i] ) continue;
				var parent = Parents[i];
				if ( parent >= 0 && parent < count && !placed[parent] ) continue;
				placed[i] = true;
				order[at++] = i;
				progressed = true;
			}
			// A loop (a broken skeleton): the rest go as they are
			if ( !progressed )
				for ( int i = 0; i < count; i++ )
					if ( !placed[i] )
					{
						placed[i] = true;
						order[at++] = i;
					}
		}
		return order;
	}

	// Each bone's main child (among children carrying more bones, the one running on most in the line the bone came
	// in on) and the axis of its own space that line takes
	void FindLines()
	{
		var count = Count;
		var carried = new int[count];
		for ( int k = count - 1; k >= 0; k-- )
		{
			var i = Order[k];
			var parent = Parents[i];
			if ( parent >= 0 ) carried[parent] += carried[i] + 1;
		}

		for ( int i = 0; i < count; i++ )
		{
			var parent = Parents[i];
			var incoming = parent >= 0 ? BindPositions[i] - BindPositions[parent] : Vector3.Up;
			if ( incoming.LengthSquared < 0.0001f ) incoming = Vector3.Up;
			var inward = incoming.Normal;

			var main = -1;
			var best = float.MinValue;
			var bestCarries = false;
			for ( int c = 0; c < count; c++ )
			{
				if ( Parents[c] != i ) continue;
				var offset = BindPositions[c] - BindPositions[i];
				if ( offset.LengthSquared < 0.0001f ) continue;
				var carries = carried[c] > 0;
				var along = Vector3.Dot( offset.Normal, inward );
				if ( main >= 0 && bestCarries && !carries ) continue;
				if ( main >= 0 && carries == bestCarries && along <= best ) continue;
				main = c;
				best = along;
				bestCarries = carries;
			}
			Main[i] = main;

			var line = main >= 0 ? BindPositions[main] - BindPositions[i] : incoming;
			var local = BindRotations[i].Inverse * line;
			var x = MathF.Abs( local.x );
			var y = MathF.Abs( local.y );
			var z = MathF.Abs( local.z );
			Axes[i] = x >= y && x >= z ? 0 : y >= z ? 1 : 2;
		}
	}

	/// <summary>
	/// The first bone of a stretch in <paramref name="segments"/> on <paramref name="side"/> (0: either), from the top:
	/// one whose parent isn't in it; -1 for none.
	/// </summary>
	public int TopOf( List<PicassoBodySegment> segments, int side )
	{
		for ( int k = 0; k < Count; k++ )
		{
			var i = Order[k];
			if ( !segments.Contains( Segments[i] ) ) continue;
			if ( side != 0 && Sides[i] != 0 && Sides[i] != side ) continue;
			var parent = Parents[i];
			if ( parent >= 0 && segments.Contains( Segments[parent] ) ) continue;
			return i;
		}
		return -1;
	}

	/// <summary>Where the stretch starting at <paramref name="top"/> ends: the first bone along its line past it, or its last bone.</summary>
	public int EndOf( int top, List<PicassoBodySegment> segments )
	{
		var at = top;
		for ( int steps = 0; steps < Count; steps++ )
		{
			var next = Main[at];
			if ( next < 0 ) return at;
			if ( !segments.Contains( Segments[next] ) ) return next;
			at = next;
		}
		return at;
	}
}
