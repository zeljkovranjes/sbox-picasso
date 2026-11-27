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

	public int Kind { get; set; }

	/// <summary>A weapon's name (shot, weapon change), a body part (hit, hurt; "" for something not a body), a key.</summary>
	public string Text { get; set; } = "";

	/// <summary>The damage taken (hurt).</summary>
	public float Number { get; set; }

	/// <summary>A shot's muzzle and where it ended (its hit, or as far as it went), and whether it hit something.</summary>
	public Vector3 From { get; set; }
	public Vector3 To { get; set; }
	public bool Struck { get; set; }

	/// <summary>The body part a shot hit ("" for something not a body).</summary>
	public string Part { get; set; } = "";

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
		}
		return "";
	}
}
