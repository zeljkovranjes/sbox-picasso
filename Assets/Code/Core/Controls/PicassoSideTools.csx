/// <summary>
/// A panel's side tools: a slim column of icon buttons just outside the panel's edge, for the helpers that aren't the
/// panel's content (frame your character, a view toggle, the drawing as code), so the panel holds only what it edits.
/// No frame and no fill: icons at 60% at rest and full on hover (<see cref="PicassoIconButton"/>), 4px apart, each with
/// a tooltip naming it and its key; a toggle shows its state with <see cref="PicassoIconButton.Active"/>. Keys stay
/// their owner's: a button only names its key.
/// Two ways to stand:
/// - <see cref="Beside"/> a workspace dock (or any panel in a flex row): a column next to it in the row, 4px from it on
///   the side given, taking no room from its neighbours; it shows only while the dock does.
/// - <see cref="On"/> a floating panel (a window, a part's panel): a child of the panel, so it moves, sizes and hides
///   with it (the panel must not clip its overflow). Each frame it takes the side facing the screen's middle (or the
///   side <see cref="Prefer"/> names) when there is room for it there, else the other side; never over what the host
///   keeps clear (<see cref="PicassoWindowArea"/>: the menu's section rail). With room on neither side (a maximised
///   window) it stands inside the panel's right edge, under its title bar.
/// Hidden while none of its buttons shows (<see cref="Show"/>).
/// </summary>
public sealed class PicassoSideTools : Sandbox.UI.Panel
{
	// Its column's width and its gap from the panel (UI units): the room a side needs
	const float Reach = 41f;

	// The dock it stands beside (null: on its parent)
	Sandbox.UI.Panel _dock;
	List<PicassoIconButton> _buttons = new List<PicassoIconButton>();
	// How many buttons show (-1: count again), whether the column shows, and the side it stands on now
	int _count = -1;
	bool _shown;
	string _side = "";
	// What its host keeps clear (PicassoWindowArea), found once
	System.Func<float> _area;
	bool _areaLooked;

	/// <param name="dock">The panel it stands beside in a row, or null to stand on its parent.</param>
	/// <param name="side">Beside a dock: "left" or "right" of it. On a panel: "" (it picks a side each frame).</param>
	public PicassoSideTools( Sandbox.UI.Panel dock, string side )
	{
		_dock = dock;
		AddClass( "picasso-side-tools" );
		AddClass( "empty" );
		AddClass( dock is null ? "attached" : "docked" );
		if ( dock is not null )
		{
			_side = side;
			AddClass( side );
		}
	}

	/// <summary>
	/// Side tools beside <paramref name="dock"/> in its row: left of it when <paramref name="onLeft"/> (a right dock's,
	/// facing the stage), else right of it (a left dock's).
	/// </summary>
	public static PicassoSideTools Beside( Sandbox.UI.Panel dock, bool onLeft )
	{
		var row = dock.Parent;
		var tools = row.AddChild( new PicassoSideTools( dock, onLeft ? "left" : "right" ) );
		var at = row.GetChildIndex( dock );
		row.SetChildIndex( tools, onLeft ? at : at + 1 );
		return tools;
	}

	/// <summary>Side tools on <paramref name="panel"/>, outside its edge (the panel must not clip its overflow).</summary>
	public static PicassoSideTools On( Sandbox.UI.Panel panel )
	{
		return panel.AddChild( new PicassoSideTools( null, "" ) );
	}

	/// <summary>
	/// On a panel: the side it stands on when there is room, "left" or "right"; "" (the default) for the side facing the
	/// screen's middle. A part's panel names the side away from the body, so its leader line stays clear.
	/// </summary>
	public string Prefer { get; set; } = "";

	/// <summary>Adds an icon button at the column's end (see <see cref="PicassoIconButton"/> for the arguments).</summary>
	public PicassoIconButton Add( string icon, string name, string shortcut, System.Action action )
	{
		var button = AddChild( new PicassoIconButton( icon, name, shortcut, action ) );
		_buttons.Add( button );
		_count = -1;
		return button;
	}

	/// <summary>Shows or hides <paramref name="button"/> (a helper that only means something now: the eyes' view while the eyes are painted).</summary>
	public void Show( PicassoIconButton button, bool shown )
	{
		if ( button.HasClass( "hidden" ) != shown ) return;
		button.SetClass( "hidden", !shown );
		_count = -1;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _count < 0 ) _count = Count();
		var shown = _count > 0 && (_dock is null || _dock.IsVisibleSelf);
		if ( shown != _shown )
		{
			_shown = shown;
			SetClass( "empty", !shown );
		}
		if ( shown && _dock is null ) PickSide();
	}

	int Count()
	{
		var count = 0;
		foreach ( var button in _buttons )
			if ( !button.HasClass( "hidden" ) ) count++;
		return count;
	}

	// On a panel: the side wanted (Prefer, else the one facing the screen's middle) when it has room, else the other
	// one, else inside; screen pixels, the left side counted from what the host keeps clear
	void PickSide()
	{
		var panel = Parent;
		if ( panel is null ) return;
		var rect = panel.Box.Rect;
		if ( rect.Width <= 0f || Screen.Width <= 0f ) return;
		if ( !_areaLooked )
		{
			_areaLooked = true;
			_area = PicassoWindowArea.For( panel );
		}
		var need = Reach * MathF.Max( ScaleToScreen, 0.01f );
		var roomLeft = rect.Left - (_area is null ? 0f : _area());
		var roomRight = Screen.Width - rect.Right;
		var wantsLeft = Prefer == "left" || (Prefer != "right" && rect.Left + rect.Width * 0.5f > Screen.Width * 0.5f);
		var side = wantsLeft
			? (roomLeft >= need ? "left" : roomRight >= need ? "right" : "inside")
			: (roomRight >= need ? "right" : roomLeft >= need ? "left" : "inside");
		if ( side == _side ) return;
		if ( _side != "" ) RemoveClass( _side );
		_side = side;
		AddClass( side );
	}
}
