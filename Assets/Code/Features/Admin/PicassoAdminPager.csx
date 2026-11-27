/// <summary>
/// The pager under a long list: "‹ 1 2 … 9 ›" (see <see cref="PicassoAdminPaging.Slots"/>), the current page gold and
/// underlined, the arrows dimmed at the ends; hidden when everything fits on one page. Picking a page (or ←/→ through
/// <see cref="Turn"/>) tells <see cref="Picked"/>.
/// </summary>
public sealed class PicassoAdminPager : Sandbox.UI.Panel
{
	int _shownPage = -1;
	int _shownPages = -1;

	public PicassoAdminPager()
	{
		AddClass( "admin-pager" );
	}

	public int Page { get; private set; }
	public int Pages { get; private set; } = 1;

	public System.Action<int> Picked { get; set; }

	/// <summary>Shows page <paramref name="page"/> of <paramref name="pages"/>.</summary>
	public void Show( int page, int pages )
	{
		Page = page;
		Pages = Math.Max( 1, pages );
		SetClass( "hidden", Pages <= 1 );
		if ( page == _shownPage && Pages == _shownPages ) return;
		_shownPage = page;
		_shownPages = Pages;

		DeleteChildren( true );
		Arrow( "‹", Page - 1, "Previous page (←)" );
		foreach ( var slot in PicassoAdminPaging.Slots( Page, Pages ) )
		{
			if ( slot == PicassoAdminPaging.Gap )
			{
				AddChild( new Sandbox.UI.Label( "…" ) ).AddClass( "gap" );
				continue;
			}
			var number = slot;
			var cell = AddChild( new Sandbox.UI.Label( (number + 1).ToString() ) );
			cell.AddClass( "number" );
			cell.SetClass( "current", number == Page );
			System.Action pick = () => Pick( number );
			cell.AddEventListener( "onclick", pick );
		}
		Arrow( "›", Page + 1, "Next page (→)" );
	}

	/// <summary>Moves <paramref name="by"/> pages (←/→); false when that goes past an end.</summary>
	public bool Turn( int by )
	{
		var page = Page + by;
		if ( Pages <= 1 || page < 0 || page >= Pages ) return false;
		Pick( page );
		return true;
	}

	void Arrow( string glyph, int page, string tooltip )
	{
		var arrow = AddChild( new Sandbox.UI.Label( glyph ) );
		arrow.AddClass( "arrow" );
		arrow.Tooltip = tooltip;
		arrow.SetClass( "disabled", page < 0 || page >= Pages );
		System.Action pick = () =>
		{
			if ( page >= 0 && page < Pages ) Pick( page );
		};
		arrow.AddEventListener( "onclick", pick );
	}

	void Pick( int page )
	{
		var picked = Picked;
		if ( picked is not null ) picked( page );
	}
}
