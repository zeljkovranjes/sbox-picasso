/// <summary>
/// One prop in a pose's scene: the model (a stock path, a mounted game's <c>mount://</c> path, or a package's), what it
/// is attached to (a bone of the character by citizen name, "" for the character's feet), where (inches and degrees
/// from that), its size, and for props with a skeleton a sequence frame and bone turns. Engine-free.
/// </summary>
public sealed class PicassoPoseProp
{
	public string Model { get; set; } = "";
	/// <summary>The mounted game it comes from ("hl2"), "" for none.</summary>
	public string Mount { get; set; } = "";
	/// <summary>The sbox.game package it comes from ("facepunch.chair"), "" for none.</summary>
	public string Package { get; set; } = "";
	/// <summary>The character bone it rides (citizen name, "hand_R"), "" for the character's root.</summary>
	public string Bone { get; set; } = "";
	public float[] Position { get; set; } = new float[] { 0f, 0f, 0f };
	/// <summary>Pitch, yaw, roll in degrees.</summary>
	public float[] Angles { get; set; } = new float[] { 0f, 0f, 0f };
	public float Scale { get; set; } = 1f;
	/// <summary>A sequence held on the prop (skeletal props), "" for none.</summary>
	public string Sequence { get; set; } = "";
	public float Frame { get; set; }
	/// <summary>Bone turns of a skeletal prop (as a character's pose).</summary>
	public List<PicassoPoseBone> Bones { get; set; } = new List<PicassoPoseBone>();

	public Vector3 At() => Position is null || Position.Length != 3 ? Vector3.Zero : new Vector3( Position[0], Position[1], Position[2] );

	public Angles Turn() => Angles is null || Angles.Length != 3 ? new Angles( 0f, 0f, 0f ) : new Angles( Angles[0], Angles[1], Angles[2] );

	public void Place( Vector3 at, Angles turn )
	{
		Position = new float[] { Round( at.x ), Round( at.y ), Round( at.z ) };
		Angles = new float[] { Round( turn.pitch ), Round( turn.yaw ), Round( turn.roll ) };
	}

	static float Round( float value ) => MathF.Round( value * 100f ) / 100f;
}
