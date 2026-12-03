/// <summary>
/// The pager under a long list: chevron icons around the page numbers, a gap of three drawn 2px squares (see <see cref="PicassoAdminPaging.Slots"/>), the current page white and
/// underlined, the arrows dimmed at the ends; hidden when everything fits on one page. Picking a page (or the Left/Right keys through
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
		Arrow( "chevron-left", Page - 1, "Previous page (Left)" );
		foreach ( var slot in PicassoAdminPaging.Slots( Page, Pages ) )
		{
			if ( slot == PicassoAdminPaging.Gap )
			{
				var gap = AddChild<Sandbox.UI.Panel>( "gap" );
				for ( int i = 0; i < 3; i++ ) gap.AddChild<Sandbox.UI.Panel>( "mark" );
				continue;
			}
			var number = slot;
			var cell = AddChild( new Sandbox.UI.Label( (number + 1).ToString() ) );
			cell.AddClass( "number" );
			cell.SetClass( "current", number == Page );
			System.Action pick = () => Pick( number );
			cell.AddEventListener( "onclick", pick );
		}
		Arrow( "chevron-right", Page + 1, "Next page (Right)" );
	}

	/// <summary>Moves <paramref name="by"/> pages (←/→); false when that goes past an end.</summary>
	public bool Turn( int by )
	{
		var page = Page + by;
		if ( Pages <= 1 || page < 0 || page >= Pages ) return false;
		Pick( page );
		return true;
	}

	void Arrow( string icon, int page, string tooltip )
	{
		var arrow = AddChild<Sandbox.UI.Panel>( "arrow" );
		PicassoIcons.Add( arrow, icon );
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
