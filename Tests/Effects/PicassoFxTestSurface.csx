/// <summary>A surface for the tests: every pick on the body is the same point, facing up; nothing else is picked.</summary>
public sealed class PicassoFxTestSurface : PicassoFxSurfacePort
{
	public override bool Pick( int which, float u, float v )
	{
		X = 10f;
		Y = 20f;
		Z = 30f;
		NX = 0f;
		NY = 0f;
		NZ = 1f;
		return which == PicassoFxSurfacePort.Body;
	}
}
