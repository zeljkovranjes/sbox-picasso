/// <summary>
/// One bone of a saved pose: its name on the model it was made on, the citizen bone it plays (for other rigs, see
/// <see cref="PicassoArmature"/>), and its turn from the bind pose in model space (a quaternion: x, y, z, w).
/// </summary>
public sealed class PicassoPoseBone
{
	/// <summary>The bone's name on the model the pose was made on.</summary>
	public string B { get; set; } = "";
	/// <summary>The citizen bone it plays ("" when unknown).</summary>
	public string R { get; set; } = "";
	/// <summary>Model-space turn from the bind pose: x, y, z, w.</summary>
	public float[] Q { get; set; } = new float[] { 0f, 0f, 0f, 1f };

	public Rotation Turn() => Q is null || Q.Length != 4 ? Rotation.Identity : new Rotation( Q[0], Q[1], Q[2], Q[3] );

	public void SetTurn( Rotation q )
	{
		Q = new float[] { Round( q.x ), Round( q.y ), Round( q.z ), Round( q.w ) };
	}

	// Four decimals: about 0.01 degrees, and a third of the characters
	static float Round( float value ) => MathF.Round( value * 10000f ) / 10000f;
}
