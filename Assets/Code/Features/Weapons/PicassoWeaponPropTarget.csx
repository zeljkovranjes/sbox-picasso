/// <summary>
/// A part's prop for the Weapons window's gizmo: its frame is the prop's pivot on the held weapon with the weapon
/// model's axes, its pose the part's PropOffset, PropAngles and PropScale (written back held to the skin language's
/// ranges); G back to the part's middle, R unturned, S fitted.
/// </summary>
public sealed class PicassoWeaponPropTarget
{
	PicassoWeaponSystem _system;

	public PicassoWeaponPropTarget( PicassoWeaponSystem system, PicassoItemPaint paint )
	{
		_system = system;
		Paint = paint;
	}

	/// <summary>The part whose prop it places (its paint in the look being edited).</summary>
	public PicassoItemPaint Paint { get; private set; }

	public string Key() => "prop#" + Paint.Name;

	public bool Frame( PicassoGizmoFrame frame )
	{
		if ( Paint.Prop == "" ) return false;
		var dresser = _system.HeldDresser;
		if ( dresser is null ) return false;
		var joint = dresser.Props.FrameOf( Paint.Name );
		var place = dresser.Props.PlaceOf( Paint.Name );
		if ( joint is null || place is null || !joint.Active ) return false;
		frame.Pivot = place.WorldPosition;
		frame.Axes = joint.WorldRotation;
		frame.Scale = MathF.Max( joint.WorldScale.x, 0.01f );
		return true;
	}

	public PicassoGizmoPose Pose()
	{
		var pose = new PicassoGizmoPose();
		pose.Offset = new Vector3( Paint.PropX, Paint.PropY, Paint.PropZ );
		pose.Turn = Rotation.From( Paint.PropPitch, Paint.PropYaw, Paint.PropRoll );
		pose.Size = Paint.PropScale > 0f ? Paint.PropScale : 1f;
		return pose;
	}

	public void Write( PicassoGizmoPose pose )
	{
		var most = PicassoItemSkinSource.MaxPropOffset;
		Paint.PropX = Math.Clamp( PicassoWeaponGizmoNumbers.Round( pose.Offset.x ), -most, most );
		Paint.PropY = Math.Clamp( PicassoWeaponGizmoNumbers.Round( pose.Offset.y ), -most, most );
		Paint.PropZ = Math.Clamp( PicassoWeaponGizmoNumbers.Round( pose.Offset.z ), -most, most );
		var angles = pose.Turn.Angles();
		Paint.PropPitch = PicassoWeaponGizmoNumbers.Round( PicassoItemSkinSource.Degrees( angles.pitch ) );
		Paint.PropYaw = PicassoWeaponGizmoNumbers.Round( PicassoItemSkinSource.Degrees( angles.yaw ) );
		Paint.PropRoll = PicassoWeaponGizmoNumbers.Round( PicassoItemSkinSource.Degrees( angles.roll ) );
		var size = Math.Clamp( pose.Size, PicassoItemSkinSource.MinPropScale, PicassoItemSkinSource.MaxPropScale );
		Paint.PropScale = MathF.Abs( size - 1f ) < 0.001f ? 0f : PicassoWeaponGizmoNumbers.Round( size );
	}

	public void Reset( string what )
	{
		if ( what == "g" || what == "" )
		{
			Paint.PropX = 0f;
			Paint.PropY = 0f;
			Paint.PropZ = 0f;
		}
		if ( what == "r" || what == "" )
		{
			Paint.PropPitch = 0f;
			Paint.PropYaw = 0f;
			Paint.PropRoll = 0f;
		}
		if ( what == "s" || what == "" ) Paint.PropScale = 0f;
	}

	public float[] Save() => new float[] { Paint.PropX, Paint.PropY, Paint.PropZ, Paint.PropPitch, Paint.PropYaw, Paint.PropRoll, Paint.PropScale };

	public void Load( float[] saved )
	{
		if ( saved is null || saved.Length != 7 ) return;
		Paint.PropX = saved[0];
		Paint.PropY = saved[1];
		Paint.PropZ = saved[2];
		Paint.PropPitch = saved[3];
		Paint.PropYaw = saved[4];
		Paint.PropRoll = saved[5];
		Paint.PropScale = saved[6];
	}
}
