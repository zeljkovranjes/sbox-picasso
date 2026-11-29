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

	/// <summary>The active scene's system; null when there is no scene. Look it up once per build or click, not per frame.</summary>
	public static PicassoMenuSystem Current()
	{
		var scene = Game.ActiveScene;
		return scene is null ? null : scene.GetSystem<PicassoMenuSystem>();
	}

	void Update()
	{
		// Every scene gets this system: only the game's scene has the menu
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;

		_sandboxEntry.Follow( Scene );

		// Keys typed into a text entry, chat included, go to the UI and never reach Input.Keyboard
		if ( !PicassoMenuKeyBinding.Pressed() ) return;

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

	// Gone (the scene or the scripts unloaded): Sandbox's C menu loses the entry
	public override void Dispose()
	{
		if ( _sandboxEntry is not null ) _sandboxEntry.Remove();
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
