/// <summary>
/// Where the UI's art lives. Action icons (<c>/ui/actions/</c>) and section icons (<c>/ui/badges/</c>) are drawn in
/// white thin lines, one stroke style, and take the theme's colour from the stylesheet (<c>background-tint</c>).
/// </summary>
public static class PicassoIcons
{
	public static string Path( string icon ) => "/ui/actions/" + icon + ".svg";

	public static string Badge( string name ) => "/ui/badges/" + name + ".svg";

	/// <summary>Adds an icon panel to <paramref name="parent"/>.</summary>
	public static Sandbox.UI.Panel Add( Sandbox.UI.Panel parent, string icon )
	{
		var panel = parent.AddChild<Sandbox.UI.Panel>( "picasso-icon" );
		panel.Style.SetBackgroundImage( Path( icon ) );
		return panel;
	}
}
