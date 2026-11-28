/// <summary>
/// Settings of one IK solve (Unreal PBIK's FPBIKSolverSettings and FRootPrePullSettings), read live by every solve.
/// The pose editor uses fewer iterations than a game rig: it solves only while you drag.
/// </summary>
public sealed class PicassoIkSolverSettings
{
	/// <summary>Constraint iterations (0 to 1000).</summary>
	public int Iterations { get; set; } = 12;
	/// <summary>Iterations on effectors' sub-chains first (0 to 1000).</summary>
	public int SubIterations { get; set; }
	/// <summary>Scales every body's mass; higher is stiffer and needs more iterations.</summary>
	public float MassMultiplier { get; set; } = 1f;
	/// <summary>Lets joints stretch apart to reach (cartoon stretch).</summary>
	public bool AllowStretch { get; set; }
	public PicassoIkRootMode RootMode { get; set; } = PicassoIkRootMode.PrePull;
	/// <summary>Multiplies every effector's pull chain alpha (0 to 1).</summary>
	public float GlobalPullChainAlpha { get; set; } = 1f;
	/// <summary>Most a joint turns per iteration, degrees (0 to 180).</summary>
	public float MaxAngle { get; set; } = 30f;
	/// <summary>1 to 2: pushes past each correction to converge faster.</summary>
	public float OverRelaxation { get; set; } = 1.3f;

	// Pre-pull (RootMode PrePull): how much of the effectors' best-fit motion moves and turns the whole body first
	public float PrePullRotationAlpha { get; set; }
	public float PrePullRotationX { get; set; } = 1f;
	public float PrePullRotationY { get; set; } = 1f;
	public float PrePullRotationZ { get; set; } = 1f;
	public float PrePullPositionAlpha { get; set; } = 1f;
	public float PrePullPositionX { get; set; } = 1f;
	public float PrePullPositionY { get; set; } = 1f;
	public float PrePullPositionZ { get; set; } = 1f;
}
