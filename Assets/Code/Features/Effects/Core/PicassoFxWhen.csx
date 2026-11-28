/// <summary>
/// When a layer shows (<c>layer.When = When.Moving;</c>): always; while its wearer moves, stands on the ground, is in the
/// air, crouches, runs or holds a weapon; or for a moment when something happens (the same events the script's event
/// functions get, plus a footstep and an impact): then its <c>Burst</c> comes at once and it shows for <c>ShowFor</c>
/// seconds. The run marks each frame's moments on the effect (<see cref="PicassoFxEffect.Moments"/>, one bit each) and
/// which feet stepped (<see cref="PicassoFxEffect.Feet"/>).
/// </summary>
public static class PicassoFxWhen
{
	public const int Always = 0;
	public const int Moving = 1;
	public const int Grounded = 2;
	public const int InAir = 3;
	public const int Crouching = 4;
	public const int Sprinting = 5;
	public const int HoldingWeapon = 6;
	/// <summary>The first moment; every value from here is one.</summary>
	public const int FirstMoment = 7;
	public const int OnJump = 7;
	public const int OnLand = 8;
	public const int OnHurt = 9;
	public const int OnStartMoving = 10;
	public const int OnStopMoving = 11;
	public const int OnCrouch = 12;
	public const int OnUncrouch = 13;
	public const int OnSprint = 14;
	public const int OnShoot = 15;
	public const int OnImpact = 16;
	public const int OnReload = 17;
	public const int OnEquip = 18;
	public const int OnHolster = 19;
	public const int OnHit = 20;
	public const int OnDeath = 21;
	public const int OnRespawn = 22;
	public const int OnFootstep = 23;
	public const int OnKill = 24;
	public const int OnKey = 25;

	/// <summary>Bits of <see cref="PicassoFxEffect.Feet"/>: which foot stepped this frame.</summary>
	public const int LeftFoot = 1;
	public const int RightFoot = 2;

	/// <summary>How long a moment layer shows when it has neither a <c>Burst</c> nor a <c>ShowFor</c>, seconds.</summary>
	public const float MomentSeconds = 0.5f;

	/// <summary>The choices' names, in value order (<c>When.Always</c> …).</summary>
	public static List<string> Names() => new List<string>
	{
		"Always", "Moving", "Grounded", "InAir", "Crouching", "Sprinting", "HoldingWeapon",
		"OnJump", "OnLand", "OnHurt", "OnStartMoving", "OnStopMoving", "OnCrouch", "OnUncrouch", "OnSprint", "OnShoot",
		"OnImpact", "OnReload", "OnEquip", "OnHolster", "OnHit", "OnDeath", "OnRespawn", "OnFootstep", "OnKill", "OnKey",
	};

	/// <summary>The bit moment <paramref name="when"/> sets in <see cref="PicassoFxEffect.Moments"/>.</summary>
	public static int Bit( int when ) => when < FirstMoment ? 0 : 1 << (when - FirstMoment);

	/// <summary>Whether the state <paramref name="when"/> (below <see cref="FirstMoment"/>) holds for <paramref name="e"/> now.</summary>
	public static bool Holds( int when, PicassoFxEffect e )
	{
		switch ( when )
		{
			case Moving: return e.Moving;
			case Grounded: return e.Grounded;
			case InAir: return !e.Grounded;
			case Crouching: return e.Crouching;
			case Sprinting: return e.Sprinting;
			case HoldingWeapon: return e.Weapon is not null && e.Weapon.Name != "";
		}

		return true;
	}

	/// <summary>
	/// Whether moment <paramref name="when"/> happened this frame for a layer on <paramref name="joint"/>: a footstep
	/// counts on a foot only for that foot.
	/// </summary>
	public static bool Happened( int when, PicassoFxEffect e, int joint )
	{
		if ( (e.Moments & Bit( when )) == 0 ) return false;
		if ( when != OnFootstep ) return true;
		if ( joint == PicassoFxJoints.LeftFoot ) return (e.Feet & LeftFoot) != 0;
		if ( joint == PicassoFxJoints.RightFoot ) return (e.Feet & RightFoot) != 0;
		return true;
	}
}
