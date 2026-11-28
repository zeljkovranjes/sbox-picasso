/// <summary>How one IK effector pulls its bone (Unreal PBIK's FEffectorSettings); copied into the solver per solve.</summary>
public sealed class PicassoIkEffectorSettings
{
	/// <summary>0 to 1: the goal position, from the input bone's (0) to the effector's (1).</summary>
	public float PositionAlpha { get; set; } = 1f;
	/// <summary>0 to 1: the goal rotation, from the input bone's (0) to the effector's (1).</summary>
	public float RotationAlpha { get; set; } = 1f;
	/// <summary>0 to 1: how hard it pulls; 0 only steadies the chain (a pin that lets go).</summary>
	public float StrengthAlpha { get; set; } = 1f;
	/// <summary>Bones up its chain; 0 runs to the nearest branch, effector or root.</summary>
	public int ChainDepth { get; set; }
	/// <summary>0 to 1: how much the chain turns and stretches as a whole towards the goal first.</summary>
	public float PullChainAlpha { get; set; } = 1f;
	/// <summary>0 to 1: the bone's final rotation, from its input one under its solved parent (0) to the goal's (1).</summary>
	public float PinRotation { get; set; } = 1f;

	public void CopyFrom( PicassoIkEffectorSettings other )
	{
		PositionAlpha = other.PositionAlpha;
		RotationAlpha = other.RotationAlpha;
		StrengthAlpha = other.StrengthAlpha;
		ChainDepth = other.ChainDepth;
		PullChainAlpha = other.PullChainAlpha;
		PinRotation = other.PinRotation;
	}
}
