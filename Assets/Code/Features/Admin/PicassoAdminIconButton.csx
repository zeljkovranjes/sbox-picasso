/// <summary>
/// An icon button: a 40×40 target with a line icon (<c>Assets/ui/actions</c> by name, e.g. "delete", tinted by the theme) and a tooltip naming the
/// action. A "danger" one turns red on hover; an "active" one is full white with a line under it (the action is in effect: pressing undoes it).
/// </summary>
public sealed class PicassoAdminIconButton : Sandbox.UI.Panel
{
	System.Action _action;

	public PicassoAdminIconButton( string icon, string tooltip, System.Action action )
	{
		AddClass( "admin-icon" );
		PicassoIcons.Add( this, icon ).AddClass( "glyph" );
		Tooltip = tooltip ?? "";
		_action = action;
		System.Action click = Press;
		AddEventListener( "onclick", click );
	}

	/// <summary>Shows the action as in effect (white, underlined) with <paramref name="tooltip"/> (what pressing does now).</summary>
	public void SetActive( bool active, string tooltip )
	{
		SetClass( "active", active );
		Tooltip = tooltip ?? "";
	}

	void Press()
	{
		if ( HasClass( "disabled" ) || _action is null ) return;
		var action = _action;
		action();
	}
}
