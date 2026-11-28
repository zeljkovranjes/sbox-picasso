/// <summary>
/// The admin's notices on the game's screen, menu open or not: toasts (<see cref="PicassoToasts"/>) such as "The
/// server owner set your character". Its own screen panel above the menu, made by <see cref="PicassoAdminEnforcer"/>;
/// its theme follows the menu's (dark unless you picked light), read again before each notice.
/// </summary>
public sealed class PicassoAdminHud : PanelComponent
{
	const string ControlsStyleSheetPath = "/Code/Core/Controls/PicassoControls.scss";

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsStyleSheetPath );
		Panel.AddClass( "picasso-admin-hud" );
		Theme();
	}

	/// <summary>Puts the menu's theme class on the root (themed rules match its descendants).</summary>
	public void Theme()
	{
		if ( Panel is null ) return;
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );
	}
}
