/// <summary>
/// A 44px+ list row: a player's avatar (or a glyph), a title and a detail line, and icon buttons on the right.
/// Clicking the title opens it (<see cref="Opened"/>); right-clicking anywhere asks for its menu
/// (<see cref="MenuRequested"/>).
/// </summary>
public sealed class PicassoAdminListRow : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _text;

	/// <param name="steamId">The player whose avatar leads the row; "" for a glyph instead.</param>
	/// <param name="glyph">A line icon (<c>Assets/ui/actions</c> name) shown when there is no avatar; "" for nothing.</param>
	public PicassoAdminListRow( string steamId, string glyph, string title, string detail )
	{
		AddClass( "admin-row" );
		if ( !string.IsNullOrEmpty( steamId ) )
		{
			var avatar = AddChild<Sandbox.UI.Panel>( "avatar" );
			avatar.Style.SetBackgroundImage( "avatar:" + steamId );
		}
		else if ( !string.IsNullOrEmpty( glyph ) )
		{
			PicassoIcons.Add( this, glyph ).AddClass( "row-glyph" );
		}

		_text = AddChild<Sandbox.UI.Panel>( "row-text" );
		var name = _text.AddChild( new Sandbox.UI.Label( title ) );
		// Cut with an ellipsis when long: PicassoTooltip shows the whole on hover
		name.AddClass( "row-title" );
		DetailLabel = _text.AddChild( new Sandbox.UI.Label( detail ?? "" ) );
		DetailLabel.AddClass( "row-detail" );
		DetailLabel.SetClass( "hidden", string.IsNullOrEmpty( detail ) );
		Actions = AddChild<Sandbox.UI.Panel>( "row-actions" );

		System.Action open = () =>
		{
			var opened = Opened;
			if ( opened is not null ) opened();
		};
		_text.AddEventListener( "onclick", open );
	}

	/// <summary>The detail line (state, counts, time left).</summary>
	public Sandbox.UI.Label DetailLabel { get; private set; }

	/// <summary>Where the row's icon buttons go.</summary>
	public Sandbox.UI.Panel Actions { get; private set; }

	/// <summary>Called when the row's title is clicked; null leaves it unclickable.</summary>
	public System.Action Opened
	{
		get => _opened;
		set
		{
			_opened = value;
			_text.SetClass( "clickable", value is not null );
		}
	}
	System.Action _opened;

	/// <summary>Called when the row is right-clicked.</summary>
	public System.Action MenuRequested { get; set; }

	/// <summary>Adds an icon button on the right.</summary>
	public PicassoAdminIconButton AddAction( string icon, string tooltip, System.Action action )
	{
		return Actions.AddChild( new PicassoAdminIconButton( icon, tooltip, action ) );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		var menu = MenuRequested;
		if ( menu is null ) return;
		menu();
		e.StopPropagation();
	}
}
