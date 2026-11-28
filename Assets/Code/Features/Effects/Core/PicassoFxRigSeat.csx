/// <summary>
/// The seat anchors (<c>Joint.Seat</c>, <c>Joint.Vehicle</c>): where the seat the wearer sits in is and how it turns,
/// and the same for the vehicle that seat belongs to. Whoever runs the effect sets them each frame from the object the
/// wearer's body is parented to (the wearer's own seat only); <see cref="PicassoFxRunAnchors"/> asks it for these
/// joint values. Not seated (or not in a vehicle): not found, so the layer sits at the body's middle. Engine-free.
/// </summary>
public sealed class PicassoFxRigSeat : PicassoFxAnchors
{
	/// <summary>The seat's and the vehicle's joint values.</summary>
	public const int SeatJoint = 84;
	public const int VehicleJoint = 85;

	public bool HasSeat { get; set; }
	public Vector3 SeatAt { get; set; }
	public Rotation SeatTurn { get; set; } = Rotation.Identity;
	public bool HasVehicle { get; set; }
	public Vector3 VehicleAt { get; set; }
	public Rotation VehicleTurn { get; set; } = Rotation.Identity;

	/// <summary>Whether <paramref name="joint"/> is one of these.</summary>
	public static bool IsSeat( int joint ) => joint == SeatJoint || joint == VehicleJoint;

	public override bool Locate( int joint )
	{
		if ( joint == SeatJoint && HasSeat )
		{
			At = SeatAt;
			Turn = SeatTurn;
			return true;
		}
		if ( joint == VehicleJoint && HasVehicle )
		{
			At = VehicleAt;
			Turn = VehicleTurn;
			return true;
		}
		return false;
	}
}
