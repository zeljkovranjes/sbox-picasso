/// <summary>
/// One run's <see cref="PicassoFxAnchors"/>: its chains' tips (<c>tail.Tip</c>) and its wearer's gear (<see cref="Gear"/>).
/// The run hands it to the body each frame before placing its layers.
/// </summary>
public sealed class PicassoFxRunAnchors : PicassoFxAnchors
{
	/// <summary>The run's chains (the machine's).</summary>
	public List<PicassoFxChain> Chains { get; set; }

	/// <summary>Batch 6: the seat and vehicle the wearer sits in (<c>Joint.Seat</c>, <c>Joint.Vehicle</c>), set by the run.</summary>
	public PicassoFxAnchors Seat { get; set; }

	/// <summary>The body's facing this frame (what an anchor without its own turn turns with).</summary>
	public Rotation Facing { get; set; } = Rotation.Identity;

	/// <summary>Batch 5: the wearer's held weapon's parts and worn cosmetics (<c>Weapon.Part</c>, <c>Wear.Anchor</c>), found by whoever runs the effect; null when the script names none.</summary>
	public PicassoFxAnchors Gear { get; set; }

	public override bool Locate( int joint )
	{
		if ( Seat is not null && PicassoFxRigSeat.IsSeat( joint ) )
		{
			if ( !Seat.Locate( joint ) ) return false;
			At = Seat.At;
			Turn = Seat.Turn;
			return true;
		}
		var chain = joint - ChainTip;
		if ( Chains is not null && chain >= 0 && chain < Chains.Count )
		{
			At = Chains[chain].End;
			Turn = Facing;
			return true;
		}
		if ( Gear is null || !(PicassoFxGearCalls.IsPart( joint ) || PicassoFxGearCalls.IsWorn( joint )) || !Gear.Locate( joint ) ) return false;
		At = Gear.At;
		Turn = Gear.Turn;
		return true;
	}
}
