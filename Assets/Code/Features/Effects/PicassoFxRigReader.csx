/// <summary>
/// Fills a run's <see cref="PicassoFxRigState"/> and seat anchors (<see cref="PicassoFxRigSeat"/>) from what this
/// machine already has of the wearer: the Sandbox game's <c>Physgun</c> (its synced grab state: whether it holds
/// something, where the beam ends, the held thing's bounds radius; never which thing), its <c>Toolgun</c> (the current
/// tool's class name, looked at every <see cref="PicassoFxCaps.ToolModeSeconds"/>), and the <c>BaseChair</c> and
/// <c>FourWheelVehicle</c> above the wearer's body when it is parented to a seat. Another player's proxy shows the same
/// (their beam, seat and tool), so nothing is sent for it. Only the wearer's own tools and seat are read, and only
/// while a script uses them.
/// </summary>
public sealed class PicassoFxRigReader
{
	// The thing last measured (its size is measured once a grab), the tool last named, the seat found under the last parent
	GameObject _grabbed;
	float _grabbedSize;
	ToolMode _mode;
	string _modeName = "";
	float _toolAt = -100f;
	GameObject _parent;
	bool _parentKnown;
	BaseChair _chair;
	FourWheelVehicle _vehicle;

	/// <summary>The wearer's physgun and toolgun into <paramref name="s"/>.</summary>
	public void Tools( PicassoFxActor actor, PicassoFxRigState s )
	{
		var held = actor.Held;
		var valid = actor.Alive && held is not null && held.IsValid();
		var muzzle = actor.Weapon.Muzzle;
		var physgun = valid ? held as Physgun : null;
		if ( physgun is null ) s.Grab( false, muzzle, 0f );
		else
		{
			var state = physgun._state;
			var grabbing = state.Active && state.IsValid();
			var end = grabbing ? state.EndPoint : muzzle;
			// A beam end out of the physgun's reach (or not a place) is the muzzle
			if ( !PicassoFxCaps.Finite( end ) || !PicassoFxCaps.Within( end, muzzle, PicassoFxCaps.MostReach ) ) end = muzzle;
			s.Grab( grabbing, end, grabbing ? SizeOf( state.GameObject ) : 0f );
		}

		var toolgun = valid ? held as Toolgun : null;
		if ( toolgun is null )
		{
			_mode = null;
			_modeName = "";
			s.ToolMode = "";
			return;
		}
		var now = Time.Now;
		if ( now - _toolAt < PicassoFxCaps.ToolModeSeconds && now >= _toolAt ) return;
		_toolAt = now;
		var mode = toolgun.GetCurrentMode();
		if ( mode != _mode )
		{
			_mode = mode;
			var type = mode is not null && mode.IsValid() ? mode.TypeDescription : null;
			_modeName = type is null ? "" : PicassoFxRigState.ToolName( type.ClassName );
		}
		s.ToolMode = _modeName;
	}

	// The held thing's bounds radius, measured once a grab
	float SizeOf( GameObject held )
	{
		if ( held is null || !held.IsValid() ) return 0f;
		if ( held == _grabbed ) return _grabbedSize;
		_grabbed = held;
		var bounds = held.GetBounds();
		_grabbedSize = bounds.Size.Length * 0.5f;
		return _grabbedSize;
	}

	/// <summary>The seat the wearer's body is parented to, and the vehicle it belongs to, into <paramref name="s"/> and <paramref name="seat"/>.</summary>
	public void Seat( PicassoFxActor actor, PicassoFxRigState s, PicassoFxRigSeat seat )
	{
		var player = actor.Controller;
		var parent = player.IsValid() ? player.GameObject.Parent : null;
		if ( !_parentKnown || parent != _parent )
		{
			_parentKnown = true;
			_parent = parent;
			_chair = player.IsValid() ? player.GameObject.Components.GetInAncestorsOrSelf<BaseChair>() : null;
			_vehicle = _chair.IsValid() ? _chair.GameObject.Components.GetInAncestorsOrSelf<FourWheelVehicle>() : null;
		}

		var seated = actor.Alive && _chair.IsValid();
		s.Seated = seated;
		seat.HasSeat = seated;
		if ( seated )
		{
			var place = _chair.SeatPosition.IsValid() ? _chair.SeatPosition : _chair.GameObject;
			seat.SeatAt = place.WorldPosition;
			seat.SeatTurn = place.WorldRotation;
		}

		var driving = seated && _vehicle.IsValid();
		s.InVehicle = driving;
		seat.HasVehicle = driving;
		if ( driving )
		{
			seat.VehicleAt = _vehicle.WorldPosition;
			seat.VehicleTurn = _vehicle.WorldRotation;
		}
	}
}
