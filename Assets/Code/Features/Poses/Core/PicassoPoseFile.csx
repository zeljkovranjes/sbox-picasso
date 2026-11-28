/// <summary>
/// A saved pose (<c>picasso/characters/&lt;md5&gt;/poses.json</c>, and the item of a "pose" workshop share): every bone's
/// turn from the bind pose in model space (so it applies to any model with the same bone names, and through the
/// armature mapping to other rigs), the pelvis's move, a face expression, an optional scene of props, the mounted
/// games those need, and a small picture. Engine-free.
/// </summary>
public sealed class PicassoPoseFile
{
	public int Format { get; set; } = 1;
	public string Name { get; set; } = "";
	/// <summary>The model it was made on.</summary>
	public string Model { get; set; } = "";
	/// <summary>The emote or preset it started from ("" for none), and the frame.</summary>
	public string Base { get; set; } = "";
	public float BaseFrame { get; set; }
	public List<PicassoPoseBone> Bones { get; set; } = new List<PicassoPoseBone>();
	/// <summary>The root bone's move from the bind pose (model space, inches).</summary>
	public float[] Root { get; set; } = new float[] { 0f, 0f, 0f };
	public List<PicassoPoseMorph> Face { get; set; } = new List<PicassoPoseMorph>();
	public List<PicassoPoseProp> Props { get; set; } = new List<PicassoPoseProp>();
	/// <summary>The mounted games its props or model need ("hl2").</summary>
	public List<string> Mounts { get; set; } = new List<string>();
	/// <summary>A PNG picture of it (at most <see cref="PicassoPoseLimits.MostPicture"/> bytes), or null.</summary>
	public byte[] Picture { get; set; }

	public Vector3 RootMove() => Root is null || Root.Length != 3 ? Vector3.Zero : new Vector3( Root[0], Root[1], Root[2] );

	public void SetRootMove( Vector3 move )
	{
		Root = new float[] { MathF.Round( move.x * 100f ) / 100f, MathF.Round( move.y * 100f ) / 100f, MathF.Round( move.z * 100f ) / 100f };
	}

	/// <summary>The bone named <paramref name="name"/>, or null.</summary>
	public PicassoPoseBone Find( string name )
	{
		foreach ( var bone in Bones )
			if ( bone.B == name ) return bone;
		return null;
	}

	/// <summary>The mounts its props need, sorted and without repeats (kept in <see cref="Mounts"/>).</summary>
	public void CollectMounts()
	{
		var found = new List<string>();
		foreach ( var prop in Props )
			if ( prop.Mount != "" && !found.Contains( prop.Mount ) ) found.Add( prop.Mount );
		foreach ( var mount in Mounts )
			if ( mount != "" && !found.Contains( mount ) && Model.StartsWith( "mount://" + mount + "/" ) ) found.Add( mount );
		var fromModel = PicassoPoseLimits.MountOfPath( Model );
		if ( fromModel != "" && !found.Contains( fromModel ) ) found.Add( fromModel );
		found.Sort( string.CompareOrdinal );
		Mounts = found;
	}
}
