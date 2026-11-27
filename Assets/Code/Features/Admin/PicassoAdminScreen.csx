/// <summary>
/// One screen of the admin page (Home, Players, Rules …): built in code, refreshed by the page when the rules, the
/// players or the workshop change, filtered by the page's search box, paged with ←/→. The page owns it; each screen
/// builds its rows with a <see cref="PicassoAdminRows"/>. Breen can't load a class derived from a script class whose
/// members name script types, so this base names only engine types.
/// </summary>
public class PicassoAdminScreen : Sandbox.UI.Panel
{
	public PicassoAdminScreen()
	{
		AddClass( "admin-screen" );
	}

	/// <summary>Shows the rules, players and lists as they are now.</summary>
	public virtual void Refresh()
	{
	}

	/// <summary>Filters by <paramref name="query"/> (lower case, "" for everything).</summary>
	public virtual void Search( string query )
	{
	}

	/// <summary>Closes the screen's innermost layer; false when it has none.</summary>
	public virtual bool Back() => false;

	/// <summary>Turns the screen's pager by <paramref name="pages"/>; false when it has none.</summary>
	public virtual bool Turn( int pages ) => false;

	/// <summary>Whether the screen lists workshop data that changes on its own (asked for again every few seconds).</summary>
	public virtual bool Polls => false;
}
