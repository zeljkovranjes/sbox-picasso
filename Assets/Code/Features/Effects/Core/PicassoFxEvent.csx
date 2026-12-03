/// <summary>
/// Something that happened to a player whose effects run here, waiting for their effects' event functions: a death,
/// a respawn, a shot (with where it went), a reload, another weapon, a hit, being hurt, a kill, a key. Made by whoever
/// watches the player (see the engine's <c>PicassoFxActor</c>), handed to each of their runs the same frame, then
/// reused.
/// </summary>
public sealed class PicassoFxEvent
{
	public const int Death = 1;
	public const int Respawn = 2;
	public const int Shoot = 3;
	public const int Reload = 4;
	public const int WeaponChange = 5;
	public const int Hit = 6;
	public const int Hurt = 7;
	public const int Kill = 8;
	public const int Key = 9;
	/// <summary>A held key let go (<c>OnKeyUp</c>); a key's press is <see cref="Key"/> (<c>OnKey</c> and <c>OnKeyDown</c>).</summary>
	public const int KeyUp = 10;
	/// <summary>A scene object's events (<c>OnUse</c>, <c>OnTouch</c>, <c>OnShot</c>, each with who did it), heard only by effects run on that object.</summary>
	public const int Use = 11;
	public const int Touch = 12;
	public const int Shot = 13;
	/// <summary>How many kinds there are (kinds run 1 to Kinds - 1).</summary>
	public const int Kinds = 14;

	public int Kind { get; set; }

	/// <summary>A weapon's name (shot, weapon change), a body part (hit, hurt; "" for something not a body), a key.</summary>
	public string Text { get; set; } = "";

	/// <summary>The damage taken (hurt).</summary>
	public float Number { get; set; }

	/// <summary>A shot's muzzle and where it ended (its hit, or as far as it went), and whether it hit something; for a hurt, where the damage came from and where it struck (both zero when the source isn't known).</summary>
	public Vector3 From { get; set; }
	public Vector3 To { get; set; }
	public bool Struck { get; set; }

	/// <summary>The body part a shot hit ("" for something not a body).</summary>
	public string Part { get; set; } = "";

	/// <summary>A shot's hit, when traced here: the surface's way out where it struck (zero when not known) and what it struck (<see cref="PicassoFxShot.HitNone"/> when not known).</summary>
	public Vector3 Normal { get; set; }
	public int HitKind { get; set; }

	/// <summary>The event function each kind runs.</summary>
	public static string FunctionOf( int kind )
	{
		switch ( kind )
		{
			case Death: return "OnDeath";
			case Respawn: return "OnRespawn";
			case Shoot: return "OnShoot";
			case Reload: return "OnReload";
			case WeaponChange: return "OnWeaponChange";
			case Hit: return "OnHit";
			case Hurt: return "OnHurt";
			case Kill: return "OnKill";
			case Key: return "OnKey";
			case KeyUp: return "OnKeyUp";
			case Use: return "OnUse";
			case Touch: return "OnTouch";
			case Shot: return "OnShot";
		}
		return "";
	}
}
