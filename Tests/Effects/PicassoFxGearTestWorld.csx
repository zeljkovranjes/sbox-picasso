/// <summary>A stand-in world for the engine-free tests: a probe hits a flat floor facing up (or nothing) and names its surface.</summary>
public sealed class PicassoFxGearTestWorld : PicassoFxWorld
{
	/// <summary>Whether a probe finds the floor; how many probes were made.</summary>
	public bool Floor { get; set; } = true;
	public int Probes { get; set; }

	public override bool CastSurface( float fromX, float fromY, float fromZ, float toX, float toY, float toZ )
	{
		Probes = Probes + 1;
		if ( !Floor ) return false;
		HitX = toX;
		HitY = toY;
		HitZ = toZ;
		NormalX = 0f;
		NormalY = 0f;
		NormalZ = 1f;
		HitSurface = "concrete";
		return true;
	}
}
