/// <summary>
/// Workspace mode: an editor that takes the whole screen (Paint, Effects, Dresser, Scenes, Customize). A top bar in
/// the window family (<see cref="PicassoWindow"/>'s title bar: its height, mono capitals, icon buttons) holds the title
/// at the left, the page's mode tools (<see cref="BarTools"/>) and the close icon at the right. Compact glass docks
/// stand at the left, right and bottom edges, each hidden while it holds nothing; the middle (<see cref="Stage"/>) is
/// clear and lets the mouse through to the 3D view. It enters as the window does: the bar's hairline draws in, then
/// the docks fade in from their edges (at most 300ms).
/// A page derives from it, sets <see cref="Title"/> in its constructor (a script base class takes no constructor
/// arguments) and fills the docks. The menu hides its section rail, wordmark and back arrow while one is open.
/// Toasts stand above its bottom: the bottom dock, and any strip a page keeps along the bottom of the stage (added to
/// <see cref="BottomStrips"/>), whichever reaches higher (<see cref="BottomTaken"/>).
/// Members name engine types only: a script base class whose members name script types fails to load.
/// </summary>
public class PicassoWorkspace : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Core/Controls/PicassoWorkspace.scss";

	// Breen: a private member of a script base class can't be read or written through a derived page ("SetMember 'x'
	// is unavailable on <Page>"); a public property with a private setter works, so the base keeps its state in those
	/// <summary>The title label in the bar.</summary>
	public Sandbox.UI.Label WorkspaceTitle { get; private set; }
	/// <summary>The row holding the docks and the stage.</summary>
	public Sandbox.UI.Panel WorkspaceMain { get; private set; }
	// Each dock's "empty" state as last shown, so a frame with nothing changed sets nothing
	public bool WorkspaceLeftShown { get; private set; }
	public bool WorkspaceRightShown { get; private set; }
	public bool WorkspaceBottomShown { get; private set; }
	public bool WorkspaceToolsShown { get; private set; }

	/// <summary>The top bar: the title at its left.</summary>
	public Sandbox.UI.Panel Bar { get; private set; }

	/// <summary>The bar's right side, before the close icon: the page's mode switches and tools.</summary>
	public Sandbox.UI.Panel BarTools { get; private set; }

	/// <summary>The tool column at the left edge (hidden while empty).</summary>
	public Sandbox.UI.Panel LeftDock { get; private set; }

	/// <summary>The properties column at the right edge (hidden while empty).</summary>
	public Sandbox.UI.Panel RightDock { get; private set; }

	/// <summary>The strip along the bottom: layers, a timeline (hidden while empty).</summary>
	public Sandbox.UI.Panel BottomDock { get; private set; }

	/// <summary>The middle: clear, the mouse goes through to the 3D view; a child that takes the mouse keeps it.</summary>
	public Sandbox.UI.Panel Stage { get; private set; }

	/// <summary>A page's own strips along the bottom of the stage (a how-to line): toasts keep above them while they show.</summary>
	public List<Sandbox.UI.Panel> BottomStrips { get; private set; } = new List<Sandbox.UI.Panel>();

	/// <summary>How much of its bottom (screen pixels, from its bottom edge up) the bottom dock and the shown <see cref="BottomStrips"/> take; 0 for none.</summary>
	public float BottomTaken
	{
		get
		{
			var bottom = Box.Rect.Bottom;
			var top = bottom;
			if ( WorkspaceBottomShown && BottomDock.IsVisible ) top = MathF.Min( top, BottomDock.Box.Rect.Top );
			foreach ( var strip in BottomStrips )
			{
				if ( strip is null || !strip.IsValid() || !strip.IsVisible || strip.Box.Rect.Height <= 0f ) continue;
				top = MathF.Min( top, strip.Box.Rect.Top );
			}
			return MathF.Max( bottom - top, 0f );
		}
	}

	/// <summary>How the menu's camera looks while the workspace is open: 0 the studio orbit, 1 through your character's eyes, 2 over its shoulder.</summary>
	public int CameraView { get; set; }

	/// <summary>What the close icon (and <see cref="Leave"/>) does instead of folding the menu's section; null folds it (a workspace outside the menu, photo mode, sets it).</summary>
	public System.Action Closing { get; set; }

	public PicassoWorkspace()
	{
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-workspace" );

		Bar = AddChild<Sandbox.UI.Panel>( "workspace-bar" );
		WorkspaceTitle = Bar.AddChild( new Sandbox.UI.Label( "" ) );
		WorkspaceTitle.AddClass( "workspace-title" );
		PicassoText.Clip( WorkspaceTitle );
		Bar.AddChild<Sandbox.UI.Panel>( "workspace-spacer" );
		BarTools = Bar.AddChild<Sandbox.UI.Panel>( "workspace-tools" );
		System.Action leave = Leave;
		Bar.AddChild( new PicassoIconButton( "close", "Close", "Esc", leave ) ).AddClass( "workspace-close" );
		Bar.AddChild<Sandbox.UI.Panel>( "workspace-bar-line" );

		WorkspaceMain = AddChild<Sandbox.UI.Panel>( "workspace-main" );
		LeftDock = WorkspaceMain.AddChild<Sandbox.UI.Panel>( "workspace-dock" );
		LeftDock.AddClass( "left" );
		LeftDock.AddClass( "picasso-scroll" );
		Stage = WorkspaceMain.AddChild<Sandbox.UI.Panel>( "workspace-stage" );
		RightDock = WorkspaceMain.AddChild<Sandbox.UI.Panel>( "workspace-dock" );
		RightDock.AddClass( "right" );
		RightDock.AddClass( "picasso-scroll" );
		BottomDock = AddChild<Sandbox.UI.Panel>( "workspace-dock" );
		BottomDock.AddClass( "bottom" );
	}

	/// <summary>The title in the bar (shown in mono capitals).</summary>
	public string Title
	{
		get => WorkspaceTitle.Text;
		set => WorkspaceTitle.Text = value ?? "";
	}

	/// <summary>The dock (or the bar, a stage child that takes the mouse, or a dock's side tools) under the mouse, or null: then the mouse is the 3D view's.</summary>
	public Sandbox.UI.Panel MouseOwner
	{
		get
		{
			if ( Bar.HasHovered ) return Bar;
			if ( LeftDock.HasHovered ) return LeftDock;
			if ( RightDock.HasHovered ) return RightDock;
			if ( BottomDock.HasHovered ) return BottomDock;
			if ( Stage.HasHovered ) return Stage;
			// A dock's side tools (PicassoSideTools.Beside) stand in the docks' row
			if ( WorkspaceMain.HasHovered ) return WorkspaceMain;
			return null;
		}
	}

	/// <summary>Leaves the workspace: folds the section (the close icon, and Escape once nothing inside is open).</summary>
	public void Leave()
	{
		var closing = Closing;
		if ( closing is not null ) closing();
		else PicassoMenuSection.Fold( this );
	}

	public override void Tick()
	{
		base.Tick();
		WorkspaceLeftShown = ShowDock( LeftDock, WorkspaceLeftShown );
		WorkspaceRightShown = ShowDock( RightDock, WorkspaceRightShown );
		WorkspaceBottomShown = ShowDock( BottomDock, WorkspaceBottomShown );
		WorkspaceToolsShown = ShowDock( BarTools, WorkspaceToolsShown );
		PicassoToasts.KeepClear( this, BottomTaken );
	}

	// A dock shows once it holds something (it fades in from its edge) and hides again when emptied; unseen by default,
	// so an empty one never draws its frame
	public static bool ShowDock( Sandbox.UI.Panel dock, bool shown )
	{
		var has = dock.HasChildren;
		if ( has == shown && dock.HasClass( "shown" ) == has ) return shown;
		dock.SetClass( "shown", has );
		return has;
	}
}
