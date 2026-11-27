/// <summary>
/// A section button: the section's badge (<c>/ui/badges/&lt;name&gt;.svg</c>, in the logo's colours) on a 72px tile with
/// nothing behind it. Hover lifts the badge to 106% (120ms); picked, the tile takes the section's accent and the
/// toolbar's marker slides beside it. The tooltip names it and its number key.
/// </summary>
public sealed class PicassoMenuButton : Sandbox.UI.Panel
{
	/// <param name="badge">The badge's file name in Assets/ui/badges, without ".svg".</param>
	/// <param name="title">The section's name, for the tooltip.</param>
	/// <param name="accent">The accent class from PicassoMenu.scss: red, blue, yellow or sky.</param>
	/// <param name="key">Its number key ("1" …).</param>
	public PicassoMenuButton( string badge, string title, string accent, string key )
	{
		AddClass( "picasso-button" );
		AddClass( "accent-" + accent );
		Tooltip = title + "   " + key;
		TooltipClass = "picasso-tooltip";

		var art = AddChild<Sandbox.UI.Panel>( "badge" );
		art.Style.SetBackgroundImage( PicassoIcons.Badge( badge ) );
	}
}
