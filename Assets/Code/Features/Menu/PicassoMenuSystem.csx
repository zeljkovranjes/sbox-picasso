/// <summary>
/// Opens the Picasso menu with P. The menu is a screen of this client's own, made the first time it opens. While it is
/// open it has the keyboard, so it closes itself on P (see <see cref="PicassoMenuViewport"/>); this toggles only as a
/// fallback for when it has lost the keyboard.
/// </summary>
public sealed class PicassoMenuSystem : GameObjectSystem
{
	// shortcut: a raw key until the menu has a place in Sandbox's own menus, then this goes
	const string ToggleKey = "p";

	public PicassoMenuSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Update, "PicassoMenu" );
	}

	void Update()
	{
		// Every scene gets this system: only the game's scene has the menu
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		// Keys typed into a text entry, chat included, go to the UI and never reach Input.Keyboard
		if ( !Input.Keyboard.Pressed( ToggleKey ) ) return;

		var screen = FindScreen();
		if ( !screen.IsValid() )
		{
			CreateScreen();
			return;
		}

		screen.Enabled = !screen.Enabled;
	}

	/// <summary>Opens the menu (made the first time) and returns it; null outside the game's scene.</summary>
	public PicassoMenu OpenMenu()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return null;

		var screen = FindScreen();
		if ( !screen.IsValid() ) return CreateScreen();
		screen.Enabled = true;
		return screen.GetComponent<PicassoMenu>( true );
	}

	// Looked up rather than kept: a script hotload replaces this system and would forget a kept one, and a second
	// screen would then stay open after the first closed
	GameObject FindScreen()
	{
		GameObject found = null;
		foreach ( var go in Scene.GetAllObjects( false ) )
		{
			if ( go.GetComponent<PicassoMenu>( true ) is null ) continue;

			if ( found is null ) found = go;
			else go.Destroy();
		}
		return found;
	}

	PicassoMenu CreateScreen()
	{
		var screen = new GameObject( true, "Picasso Menu" );
		screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		screen.NetworkMode = NetworkMode.Never;
		screen.AddComponent<ScreenPanel>();
		return screen.AddComponent<PicassoMenu>();
	}
}
