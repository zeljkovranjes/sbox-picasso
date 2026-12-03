/// <summary>
/// Opens the Picasso menu with its key (P unless changed in Menu settings; there is always one, see
/// <see cref="PicassoMenuKeyBinding"/>). The menu is a screen of this client's own, made the first time it opens.
/// While it is open it has the keyboard, so it closes itself on the key (see <see cref="PicassoMenuViewport"/>); this
/// toggles only as a fallback for when it has lost the keyboard. Owns Picasso's entry in Sandbox's C menu
/// (<see cref="PicassoMenuSandboxEntry"/>).
/// </summary>
public sealed class PicassoMenuSystem : GameObjectSystem
{
	PicassoMenuSandboxEntry _sandboxEntry;

	public PicassoMenuSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		System.Action open = () => { OpenMenu(); };
		System.Action settings = () =>
		{
			var menu = OpenMenu();
			if ( menu is not null ) menu.OpenMenuSettings();
		};
		_sandboxEntry = new PicassoMenuSandboxEntry( open, settings );
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Update, "PicassoMenu" );
	}

	/// <summary>Picasso's entry in Sandbox's C menu (probes); null in the editor's scene.</summary>
	public PicassoMenuSandboxEntry SandboxEntry => _sandboxEntry;

	// Picasso's state shared across the game's UI, kept here because script classes can't keep mutable statics. Set
	// by initializers: the constructor stops early in the editor's scene. A script hotload makes a fresh system.

	/// <summary>What the menu's pages remember between plays (<see cref="PicassoUiMemory"/>).</summary>
	public PicassoUiMemory UiMemory { get; private set; } = new PicassoUiMemory();
	/// <summary>The menu's sounds (<see cref="PicassoUiSound"/>).</summary>
	public PicassoUiSound UiSound { get; private set; } = new PicassoUiSound();
	/// <summary>One animator for every cosmetic paint: it keeps no state of its own between calls.</summary>
	public PicassoSkinAnimator PaintAnimator { get; private set; } = new PicassoSkinAnimator();
	/// <summary>What each page keeps clear of popovers (<see cref="PicassoKeepClear"/>).</summary>
	public Dictionary<Sandbox.UI.Panel, System.Func<Rect>> KeepClearOwners { get; private set; } = new Dictionary<Sandbox.UI.Panel, System.Func<Rect>>();
	/// <summary>Where each host's windows may stand (<see cref="PicassoWindowArea"/>).</summary>
	public Dictionary<Sandbox.UI.Panel, System.Func<float>> WindowHosts { get; private set; } = new Dictionary<Sandbox.UI.Panel, System.Func<float>>();
	/// <summary>Pose shares' own pictures, by share id (null when one has none): only those the Workshop window shows (<see cref="PicassoWorkshopCard.ReleasePosePictures"/>).</summary>
	public Dictionary<string, Texture> PosePictures { get; private set; } = new Dictionary<string, Texture>();
	/// <summary>The code editor's folded regions, by document.</summary>
	public Dictionary<string, HashSet<string>> FoldedKeys { get; private set; } = new Dictionary<string, HashSet<string>>();
	/// <summary>The code editor's opened data regions, by document.</summary>
	public Dictionary<string, HashSet<string>> OpenedKeys { get; private set; } = new Dictionary<string, HashSet<string>>();
	/// <summary>The design the Stickers tool last offered to publish: its name ("" for none).</summary>
	public string OfferedStickerName { get; set; } = "";
	/// <summary>The design the Stickers tool last offered to publish: its code ("" for none).</summary>
	public string OfferedStickerCode { get; set; } = "";
	/// <summary>Whether the menu's camera is in free flight now (Scenes: the right button held over the 3D view); set by the menu every frame.</summary>
	public bool Flying { get; set; }

	/// <summary>The active scene's system; null when there is no scene. Look it up once per build or click, not per frame.</summary>
	public static PicassoMenuSystem Current()
	{
		var scene = Game.ActiveScene;
		return scene is null ? null : scene.GetSystem<PicassoMenuSystem>();
	}

	// Frames and time after the menu opened or closed in which the menu key is not taken again: the one press can reach
	// both the menu (a typed key) and Input.Keyboard (a frame later, after a long frame), and would open what it closed
	const int GuardFrames = 2;
	const float GuardSeconds = 0.3f;
	int _guardFrames;
	float _guardUntil;

	/// <summary>The game's HUD, hidden while the menu or photo mode asks (<see cref="PicassoMenuHud"/>): the one owner of that state.</summary>
	public PicassoMenuHud Hud { get; private set; } = new PicassoMenuHud();

	/// <summary>Told by the menu as it opens or closes: the menu key rests for a moment.</summary>
	public void MenuChanged()
	{
		_guardFrames = GuardFrames;
		_guardUntil = RealTime.Now + GuardSeconds;
	}

	/// <summary>Whether the menu key rests now (the menu just opened or closed).</summary>
	public bool KeyGuarded => _guardFrames > 0 || RealTime.Now < _guardUntil;

	void Update()
	{
		// Every scene gets this system: only the game's scene has the menu
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var guarded = KeyGuarded;
		if ( _guardFrames > 0 ) _guardFrames--;
		Hud.Update( Scene );

		_sandboxEntry.Follow( Scene );

		// Keys typed into a text entry, chat included, go to the UI and never reach Input.Keyboard
		if ( !PicassoMenuKeyBinding.Pressed() || guarded ) return;

		var screen = FindScreen();
		// In photo mode the key leaves photo mode and the menu together: nothing of either stays on screen
		if ( PicassoPhotoMode.IsOpen( Scene ) )
		{
			PicassoPhotoMode.Close( Scene );
			if ( screen.IsValid() )
			{
				Reason( screen, "the menu key, leaving photo mode" );
				screen.Enabled = false;
			}
			return;
		}
		if ( !screen.IsValid() )
		{
			CreateScreen();
			return;
		}

		if ( screen.Enabled ) Reason( screen, "the menu key (Input.Keyboard, outside the menu's keys)" );
		screen.Enabled = !screen.Enabled;
	}

	static void Reason( GameObject screen, string reason )
	{
		var menu = screen.GetComponent<PicassoMenu>( true );
		if ( menu is not null ) menu.LastCloseReason = reason;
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

	/// <summary>Flies the open menu's camera to look at <paramref name="target"/> from <paramref name="distance"/> (Scenes: frame the picked object); nothing while the menu is closed.</summary>
	public void FrameWorld( Vector3 target, float distance )
	{
		var screen = FindScreen();
		if ( !screen.IsValid() || !screen.Enabled ) return;
		var menu = screen.GetComponent<PicassoMenu>( true );
		if ( menu is not null ) menu.FrameWorld( target, distance );
	}

	// Gone (the scene or the scripts unloaded): Sandbox's C menu loses the entry
	public override void Dispose()
	{
		if ( _sandboxEntry is not null ) _sandboxEntry.Remove();
		// A hotload replaces this system: the HUD goes back, and the menu asks the new one to hide it again
		Hud.Restore();
		base.Dispose();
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
