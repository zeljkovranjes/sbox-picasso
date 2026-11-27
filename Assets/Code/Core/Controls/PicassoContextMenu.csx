/// <summary>
/// A right-click menu: rows of actions, each with an optional icon on the left and its key on the right, headings,
/// separators and submenus (▸, opening beside their row on hover or click). Picking an action closes the whole menu,
/// then runs it; a disabled one is dimmed and says why in its tooltip. The same menu serves 2D rows and the 3D view.
/// - <see cref="OpenAt"/> opens it at the cursor in its own layer, kept on screen (a press outside or Escape closes);
/// - or the owner adds it as a child and places it (older pages); it then deletes itself when an action runs.
/// </summary>
public sealed class PicassoContextMenu : Sandbox.UI.Panel
{
	PicassoPopover _popover;
	PicassoContextMenu _submenu;
	Sandbox.UI.Panel _submenuRow;

	/// <summary>Told when an action runs, before it runs (the menu that opened a submenu closes too).</summary>
	public System.Action Picked { get; set; }

	public PicassoContextMenu()
	{
		AddClass( "picasso-context" );
	}

	/// <summary>Opens an empty menu at <paramref name="screenPoint"/> (screen pixels) over the menu <paramref name="anyPanel"/> is in.</summary>
	public static PicassoContextMenu OpenAt( Sandbox.UI.Panel anyPanel, Vector2 screenPoint )
	{
		var popover = PicassoPopover.At( anyPanel, screenPoint );
		popover.AddClass( "context-popover" );
		var menu = popover.AddChild( new PicassoContextMenu() );
		menu._popover = popover;
		System.Action closed = menu.CloseSubmenu;
		popover.Layer.Closed = closed;
		return menu;
	}

	/// <summary>Adds an action; a disabled one is shown dimmed and can't be picked.</summary>
	public void Add( string label, bool enabled, System.Action action )
	{
		Item( "", label, "", enabled, "", action );
	}

	/// <summary>Adds an action with an icon ("" for none), its key ("" for none) and, when disabled, why.</summary>
	public Sandbox.UI.Panel Add( string icon, string label, string shortcut, bool enabled, string reason, System.Action action )
	{
		return Item( icon, label, shortcut, enabled, reason, action );
	}

	Sandbox.UI.Panel Item( string icon, string label, string shortcut, bool enabled, string reason, System.Action action )
	{
		var row = Row( icon, label, shortcut );
		row.SetClass( "disabled", !enabled );
		if ( !enabled && reason != "" )
		{
			row.Tooltip = reason;
			row.TooltipClass = "picasso-tooltip";
		}

		System.Action run = () =>
		{
			if ( !enabled ) return;
			Finish();
			if ( action is not null ) action();
		};
		row.AddEventListener( "onclick", run );
		return row;
	}

	/// <summary>Adds a row that opens a submenu beside it; <paramref name="fill"/> adds its actions when it opens.</summary>
	public void AddSubmenu( string icon, string label, System.Action<PicassoContextMenu> fill )
	{
		var row = Row( icon, label, "" );
		row.AddClass( "has-submenu" );
		PicassoIcons.Add( row, "chevron-right" ).AddClass( "submenu-mark" );
		System.Action open = () => OpenSubmenu( row, fill );
		row.AddEventListener( "onclick", open );
		row.AddEventListener( "onmouseover", open );
	}

	/// <summary>A small heading in capitals over the rows after it.</summary>
	public void AddHeading( string text )
	{
		AddChild( new Sandbox.UI.Label( text ) ).AddClass( "context-heading" );
	}

	public void AddSeparator()
	{
		AddChild<Sandbox.UI.Panel>( "context-separator" );
	}

	Sandbox.UI.Panel Row( string icon, string label, string shortcut )
	{
		var row = AddChild<Sandbox.UI.Panel>( "item" );
		var mark = row.AddChild<Sandbox.UI.Panel>( "item-icon-slot" );
		if ( icon != "" ) PicassoIcons.Add( mark, icon );
		row.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "item-label" );
		if ( shortcut != "" ) row.AddChild( new Sandbox.UI.Label( shortcut ) ).AddClass( "picasso-kbd" );
		// Moving onto another row closes an open submenu
		System.Action hover = () => { if ( _submenuRow is not null && !_submenuRow.HasHovered ) CloseSubmenu(); };
		row.AddEventListener( "onmouseover", hover );
		return row;
	}

	void OpenSubmenu( Sandbox.UI.Panel row, System.Action<PicassoContextMenu> fill )
	{
		if ( _submenu is not null && _submenu.IsValid() && _submenuRow is not null && _submenuRow.HasHovered ) return;
		CloseSubmenu();

		// Beside the row, on the side with room
		var rect = row.Box.Rect;
		var popover = PicassoPopover.At( this, new Vector2( rect.Right + 2f, rect.Top - 5f ) );
		popover.AddClass( "context-popover" );
		popover.Layer.AddClass( "submenu-layer" );
		var submenu = popover.AddChild( new PicassoContextMenu() );
		submenu._popover = popover;
		System.Action picked = Finish;
		submenu.Picked = picked;
		fill( submenu );
		_submenu = submenu;
		_submenuRow = row;
		row.AddClass( "open" );
	}

	void CloseSubmenu()
	{
		if ( _submenu is not null && _submenu.IsValid() ) _submenu.Close();
		_submenu = null;
		if ( _submenuRow is not null && _submenuRow.IsValid() ) _submenuRow.RemoveClass( "open" );
		_submenuRow = null;
	}

	/// <summary>Closes it (and any submenu) without running anything.</summary>
	public void Close()
	{
		CloseSubmenu();
		if ( _popover is not null ) _popover.Close();
		else Delete( true );
	}

	// An action was picked: the whole menu goes
	void Finish()
	{
		var picked = Picked;
		Close();
		if ( picked is not null ) picked();
	}
}
