/// <summary>
/// A share's ratings and reviews on its page: the average with its stars and count, a bar per star (from the server's
/// counters), your review form (<see cref="PicassoWorkshopReviewForm"/>: or why you can't review), then the reviews,
/// a page at a time ("Show more reviews"): reviewer, stars, date, text; yours first with Edit and Delete (only you and
/// staff can remove a review: an author has no such control on their share), the others with Report. Rebuilt when the
/// workshop changes; the form keeps what you are typing.
/// </summary>
public sealed class PicassoWorkshopReviews : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoShareRules _rules = new PicassoShareRules();
	Sandbox.UI.Panel _summary;
	PicassoWorkshopReviewForm _form;
	Sandbox.UI.Panel _list;
	PicassoShare _share;
	int _versionShown = -1;

	public PicassoWorkshopReviews( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		AddClass( "ws-reviews" );
		AddChild( new Sandbox.UI.Label( "Ratings and reviews" ) ).AddClass( "ws-heading" );
		_summary = AddChild<Sandbox.UI.Panel>( "reviews-summary" );
		_form = AddChild( new PicassoWorkshopReviewForm( page, workshop ) );
		_list = AddChild<Sandbox.UI.Panel>( "reviews-list" );
	}

	/// <summary>Shows <paramref name="share"/>'s reviews (null: none), asking for the first page; the form starts afresh.</summary>
	public void Show( PicassoShare share )
	{
		_share = share;
		_form.Show( share );
		Build();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _share is not null && _workshop.Version != _versionShown ) Build();
	}

	void Build()
	{
		_versionShown = _workshop.Version;
		_summary.DeleteChildren( true );
		_list.DeleteChildren( true );
		if ( _share is null ) return;
		if ( !_workshop.ReviewsAvailable )
		{
			Note( _summary, "Reviews come with the online workshop; this server keeps its own." );
			return;
		}
		if ( !_workshop.Online )
		{
			Note( _summary, _workshop.OfflineReason + ": reviews show here once it's back." );
			return;
		}
		var id = _share.Id;
		var reviews = _workshop.ReviewsOf( id );
		Summary( reviews );

		var mine = _workshop.MyReview( id );
		if ( mine is not null ) Review( mine, true );
		foreach ( var review in reviews.Reviews )
			if ( mine is null || review.Id != mine.Id ) Review( review, false );

		if ( reviews.Loading ) Note( _list, "Loading reviews…" );
		else if ( reviews.Count == 0 && mine is null ) Note( _list, _share.Author == _workshop.Me ? "No reviews yet." : "No reviews yet: be the first." );
		else if ( reviews.More )
		{
			System.Action more = () => _workshop.MoreReviews( id );
			_list.AddChild( new PicassoButton( "Show more reviews", "ghost", more ) ).AddClass( "reviews-more" );
		}
	}

	// The average, its stars and count, and a bar per star
	void Summary( PicassoShareReviews reviews )
	{
		var count = reviews.Count;
		var left = _summary.AddChild<Sandbox.UI.Panel>( "summary-average" );
		left.AddChild( new Sandbox.UI.Label( count > 0 ? reviews.Average.ToString( "0.0" ) : "-" ) ).AddClass( "average" );
		AddStars( left, (int)MathF.Round( reviews.Average ), "small" );
		left.AddChild( new Sandbox.UI.Label( count == 1 ? "1 review" : count + " reviews" ) ).AddClass( "count" );

		var bars = _summary.AddChild<Sandbox.UI.Panel>( "summary-bars" );
		var histogram = reviews.Histogram;
		var most = 0;
		for ( int i = 0; histogram is not null && i < histogram.Count; i++ ) most = Math.Max( most, histogram[i] );
		for ( int stars = 5; stars >= 1; stars-- )
		{
			var n = histogram is not null && histogram.Count >= stars ? histogram[stars - 1] : 0;
			var row = bars.AddChild<Sandbox.UI.Panel>( "bar-row" );
			row.AddChild( new Sandbox.UI.Label( stars.ToString() ) ).AddClass( "bar-stars" );
			var track = row.AddChild<Sandbox.UI.Panel>( "bar-track" );
			var fill = track.AddChild<Sandbox.UI.Panel>( "bar-fill" );
			fill.Style.Width = Sandbox.UI.Length.Percent( most > 0 ? 100f * n / most : 0f );
			row.AddChild( new Sandbox.UI.Label( n.ToString() ) ).AddClass( "bar-count" );
			row.Tooltip = n + (n == 1 ? " review" : " reviews") + " with " + stars + (stars == 1 ? " star" : " stars");
		}
	}

	void Review( PicassoShareReview review, bool mine )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "review" );
		row.SetClass( "mine", mine );
		var head = row.AddChild<Sandbox.UI.Panel>( "review-head" );
		head.AddChild( new PicassoWorkshopAvatar( review.SteamId, review.Name, "small" ) );
		PicassoWorkshopAvatar.AddName( head, review.SteamId, mine ? "You" : review.Name, review.Role, "review-name" );
		AddStars( head, review.Stars, "small" );
		var when = PicassoWorkshopCard.Age( review.At ) + (review.Edited ? ", edited" : "");
		head.AddChild( new Sandbox.UI.Label( when ) ).AddClass( "review-date" );
		// Your review waiting for the automated review says so; a denied one stays "In review"
		var state = review.ReviewState ?? "";
		if ( mine && state != "" && state != "approved" )
			head.AddChild( new Sandbox.UI.Label( state == "pending" ? "In review, usually within an hour" : "In review" ) ).AddClass( "review-state" );
		head.AddChild<Sandbox.UI.Panel>( "ws-spacer" );

		var id = _share.Id;
		if ( mine )
		{
			System.Action edit = () => _form.Edit( review );
			System.Action delete = () =>
			{
				System.Action sure = () => _workshop.Unreview( id );
				PicassoModal.Confirm( _page, "Delete your review?", "Its stars and text leave this share for good.", "Delete", sure );
			};
			head.AddChild( new PicassoIconButton( "edit", "Edit your review", "", edit ) );
			head.AddChild( new PicassoIconButton( "delete", "Delete your review", "", delete ) );
		}
		else
		{
			PicassoIconButton report = null;
			var reviewId = review.Id;
			System.Action reasons = () =>
			{
				if ( _workshop.CanReportPlayers )
				{
					System.Action<PicassoModerationReportChoice> send = choice => _workshop.ReportReview( reviewId, choice.Reason, choice.Note );
					PicassoModerationReportDialog.Open( this, "Report this review", send );
					return;
				}
				var at = report.Box.Rect;
				var menu = PicassoContextMenu.OpenAt( this, new Vector2( at.Left, at.Bottom ) );
				menu.AddHeading( "Report this review as" );
				foreach ( var reason in _rules.ReportReasons )
				{
					if ( reason == "other" ) continue;
					var because = reason;
					System.Action send = () => _workshop.ReportReview( reviewId, because, "" );
					menu.Add( "", char.ToUpperInvariant( because[0] ) + because.Substring( 1 ), "", true, "", send );
				}
			};
			report = head.AddChild( new PicassoIconButton( "report", "Report this review", "", reasons ) );
		}
		var text = review.Text ?? "";
		var body = row.AddChild( new Sandbox.UI.Label( text == "" ? "Rating only" : text ) );
		body.AddClass( "review-text" );
		body.SetClass( "rating-only", text == "" );
	}

	/// <summary>Five stars in <paramref name="parent"/>, the first <paramref name="stars"/> lit ("small" or "large"), "n of 5 stars" as the tooltip.</summary>
	public static Sandbox.UI.Panel AddStars( Sandbox.UI.Panel parent, int stars, string size )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "ws-stars" );
		row.AddClass( size );
		for ( int i = 1; i <= 5; i++ ) PicassoIcons.Add( row, "star" ).SetClass( "on", i <= stars );
		row.Tooltip = stars + " of 5 stars";
		return row;
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );
}
