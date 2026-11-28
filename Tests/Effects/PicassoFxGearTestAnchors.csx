/// <summary>A stand-in for the engine's gear finder in the engine-free tests: every weapon part and worn cosmetic sits at a place of its own, or nowhere.</summary>
public sealed class PicassoFxGearTestAnchors : PicassoFxAnchors
{
	/// <summary>Whether anything is found; where weapon parts and cosmetics sit (the slot added along x).</summary>
	public bool Found { get; set; } = true;
	public Vector3 PartAt { get; set; } = new Vector3( 10f, 0f, 50f );
	public Vector3 WornAt { get; set; } = new Vector3( 0f, 0f, 70f );

	public override bool Locate( int joint )
	{
		if ( !Found ) return false;
		var part = PicassoFxGearCalls.IsPart( joint );
		var slot = part ? joint - PicassoFxGearCalls.FirstPart : joint - PicassoFxGearCalls.FirstWorn;
		At = (part ? PartAt : WornAt) + new Vector3( slot, 0f, 0f );
		Turn = Rotation.Identity;
		return true;
	}
}
