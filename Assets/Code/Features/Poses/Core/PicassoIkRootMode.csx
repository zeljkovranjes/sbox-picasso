/// <summary>What the IK solver's root bone does during a solve (Unreal PBIK's EPBIKRootBehavior).</summary>
public enum PicassoIkRootMode
{
	/// <summary>The root and every body under it first move with the effectors' average motion (faster far reaches).</summary>
	PrePull,
	/// <summary>The root keeps its input place: for posing with the pelvis where it is.</summary>
	PinToInput,
	/// <summary>The root is solved like any other bone.</summary>
	Free
}
