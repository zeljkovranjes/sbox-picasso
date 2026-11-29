/// <summary>
/// A short hint for the Server window: one sentence, then the <c>help</c> icon whose tooltip has the whole text, so a
/// long explanation waits until it is asked for.
/// </summary>
public static class PicassoAdminHelp
{
	/// <summary>Adds <paramref name="text"/> (one sentence) with a help icon holding <paramref name="full"/> to <paramref name="parent"/>.</summary>
	public static Sandbox.UI.Panel Add( Sandbox.UI.Panel parent, string text, string full )
	{
		var line = parent.AddChild<Sandbox.UI.Panel>( "admin-hint" );
		line.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "hint-text" );
		var icon = PicassoIcons.Add( line, "help" );
		icon.AddClass( "help-icon" );
		icon.Tooltip = full;
		icon.TooltipClass = "picasso-tooltip";
		return line;
	}
}
