/// <summary>
/// A pager: arrows either side of the page numbers (1, 2, a gap, 9), the current page in primary text over a 1px
/// underline, skipped pages a gap of three 2px squares (drawn marks, never a dot character); the ends dim when there
/// is no page that way. ← and → turn pages while it (or its list) has the keyboard: the owner passes keys to
/// <see cref="Key"/>. Pages count from 0.
/// </summary>
public sealed class PicassoPager : Sandbox.UI.Panel
{
	int _shownPage = -1;
	int _shownCount = -1;
	PicassoIconButton _previous;
	PicassoIconButton _next;
	Sandbox.UI.Panel _numbers;

	public int Page { get; private set; }
	public int Count { get; private set; } = 1;

	/// <summary>Told the new page when you turn one.</summary>
	public System.Action<int> Changed { get; set; }

	public PicassoPager()
	{
		AddClass( "picasso-pager" );
		System.Action back = () => Turn( Page - 1 );
		System.Action forward = () => Turn( Page + 1 );
		_previous = AddChild( new PicassoIconButton( "chevron-left", "Previous page", "Left", back ) );
		_numbers = AddChild<Sandbox.UI.Panel>( "numbers" );
		_next = AddChild( new PicassoIconButton( "chevron-right", "Next page", "Right", forward ) );
	}

	/// <summary>Shows <paramref name="count"/> pages with <paramref name="page"/> current, without telling anyone.</summary>
	public void Set( int page, int count )
	{
		Count = Math.Max( 1, count );
		Page = Math.Clamp( page, 0, Count - 1 );
		if ( Page == _shownPage && Count == _shownCount ) return;

		_shownPage = Page;
		_shownCount = Count;
		SetClass( "single", Count <= 1 );
		_previous.SetEnabled( Page > 0, "This is the first page" );
		_next.SetEnabled( Page < Count - 1, "This is the last page" );

		_numbers.DeleteChildren( true );
		// The first, the last, and the current one with its neighbours; a gap is three drawn 2px squares
		var last = -1;
		for ( int i = 0; i < Count; i++ )
		{
			var near = i == 0 || i == Count - 1 || Math.Abs( i - Page ) <= 1;
			if ( !near ) continue;

			if ( last >= 0 && i - last > 1 )
			{
				var gap = _numbers.AddChild<Sandbox.UI.Panel>( "gap" );
				for ( int d = 0; d < 3; d++ ) gap.AddChild<Sandbox.UI.Panel>( "mark" );
			}
			// A panel holding the label, not a label: a label with a child (the current page's ::after underline) is
			// laid out as inline text again every frame, some 580 KB of garbage a frame
			var number = _numbers.AddChild<Sandbox.UI.Panel>( "number" );
			number.AddChild( new Sandbox.UI.Label( (i + 1).ToString() ) );
			number.SetClass( "current", i == Page );
			var target = i;
			System.Action go = () => Turn( target );
			number.AddEventListener( "onclick", go );
			last = i;
		}
	}

	/// <summary>Turns to a page and tells <see cref="Changed"/>.</summary>
	public void Turn( int page )
	{
		page = Math.Clamp( page, 0, Count - 1 );
		if ( page == Page ) return;

		Set( page, Count );
		var changed = Changed;
		if ( changed is not null ) changed( Page );
	}

	/// <summary>← and →; true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( button == "left" && Page > 0 ) { Turn( Page - 1 ); return true; }
		if ( button == "right" && Page < Count - 1 ) { Turn( Page + 1 ); return true; }
		return false;
	}
}
