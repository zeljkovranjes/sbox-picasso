/// <summary>
/// A section button: the section's thin-line icon (<c>/ui/badges/&lt;name&gt;.svg</c>, white, tinted by the theme) and
/// its name in uppercase mono, at half strength until hovered or picked. The toolbar's 1px indicator slides beside the
/// picked one. The tooltip gives its number key.
/// </summary>
public sealed class PicassoMenuButton : Sandbox.UI.Panel
{
	/// <param name="badge">The icon's file name in Assets/ui/badges, without ".svg", or a whole icon path (starting with "/").</param>
	/// <param name="title">The section's name, shown beside the icon.</param>
	/// <param name="key">Its number key ("1" …).</param>
	public PicassoMenuButton( string badge, string title, string key )
	{
		AddClass( "picasso-button" );
		Tooltip = key == "" ? title : title + " (" + key + ")";
		TooltipClass = "picasso-tooltip";

		var art = AddChild<Sandbox.UI.Panel>( "badge" );
		art.Style.SetBackgroundImage( badge.StartsWith( "/" ) ? badge : PicassoIcons.Badge( badge ) );
		AddChild( new Sandbox.UI.Label( title ) ).AddClass( "section-name" );
	}
}
