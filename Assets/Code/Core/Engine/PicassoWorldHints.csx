/// <summary>
/// When Picasso may put hints and chips in the world over players and props (the effect-sound chip, "Modify with
/// Picasso"): while you are alive and hold one of the game's tools, never a gun, whether the menu is open or not. A tool
/// is the Sandbox game's <c>ScreenWeapon</c> kind (the physgun and the toolgun, and any tool the game adds the same
/// way: weapons that fire nothing). Where there are no such tools (a server or mode without them, a game without the
/// Sandbox player) holding <see cref="FallbackKey"/> allows them instead. Asked every frame: it allocates nothing
/// unless the fallback key is down.
/// </summary>
public sealed class PicassoWorldHints
{
	/// <summary>The key that allows hints where there are no tools, as the engine names it and as hints say it.</summary>
	public const string FallbackKey = "alt";
	public const string FallbackWords = "Alt";

	/// <summary>Whether world hints may show in <paramref name="scene"/>.</summary>
	public static bool Allowed( Scene scene )
	{
		var player = Player.FindLocalPlayer();
		var mine = player is not null && player.IsValid() && player.Scene == scene;
		if ( mine && player.Health <= 0f ) return false;
		var inventory = mine ? player.GameObject.Components.Get<PlayerInventory>() : null;
		var held = inventory is null ? null : inventory.ActiveWeapon;
		if ( held is not null && held.IsValid() && held is ScreenWeapon ) return true;
		if ( !Input.Keyboard.Down( FallbackKey ) ) return false;
		// The key only stands in for tools when there are none to hold
		return !HasTools( inventory );
	}

	/// <summary>Whether the player can hold a tool here (one is in their inventory).</summary>
	public static bool HasTools( PlayerInventory inventory )
	{
		if ( inventory is null ) return false;
		foreach ( var weapon in inventory.Weapons )
		{
			if ( weapon is ScreenWeapon ) return true;
		}
		return false;
	}
}
