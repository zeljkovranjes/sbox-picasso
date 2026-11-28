/// <summary>
/// "Write a review" on a share's page: 1 to 5 stars, up to <c>ReviewChars</c> (300) characters with a live counter
/// ("Rating only" while empty), the server's caps ("You can review 3 more today"), the courtesy word and link check
/// (<see cref="PicassoTextCheck"/>; a link says "Links aren't allowed: remove it to post."), and Post (bottom right).
/// Post is off, with the reason as its tooltip and under the field, until there are stars, while the text is too long
/// or flagged, or past a cap. Instead of the form, a plain
/// line says why you can't review: your own share, you reviewed it already (Edit is on your review), the workshop
/// without reviews. The text is trimmed (zero-width characters too) before it is sent; nothing but spaces sends as
/// empty, a rating-only review. New accounts are refused by the server, whose answer says why.
/// </summary>
public sealed class PicassoWorkshopReviewForm : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoShare _share;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _why;
	Sandbox.UI.Panel _form;
	Sandbox.UI.Panel _stars;
	List<PicassoIconButton> _starButtons = new List<PicassoIconButton>();
	Sandbox.UI.TextEntry _text;
	PicassoTextCheck _check;
	Sandbox.UI.Label _counter;
	Sandbox.UI.Label _caps;
	PicassoButton _cancel;
	PicassoButton _post;
	int _picked;
	bool _editing;
	int _versionShown = -1;
	int _lengthShown = -1;
	int _checkShown = -1;

	public PicassoWorkshopReviewForm( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		AddClass( "ws-review-form" );
		_title = AddChild( new Sandbox.UI.Label( "Write a review" ) );
		_title.AddClass( "form-title" );
		_why = AddChild( new Sandbox.UI.Label( "" ) );
		_why.AddClass( "ws-note" );

		_form = AddChild<Sandbox.UI.Panel>( "form-body" );
		_stars = _form.AddChild<Sandbox.UI.Panel>( "form-stars" );
		for ( int i = 1; i <= 5; i++ )
		{
			var stars = i;
			System.Action pick = () => Pick( stars );
			_starButtons.Add( _stars.AddChild( new PicassoIconButton( "star", stars + (stars == 1 ? " star" : " stars"), "", pick ) ) );
		}
		_text = _form.AddChild( new Sandbox.UI.TextEntry() );
		_text.AddClass( "picasso-field" );
		_text.AddClass( "review-field" );
		_text.Multiline = true;
		_text.MaxLength = workshop.ReviewChars;
		_text.Placeholder = "What did you like, or not? (optional)";
		_check = _form.AddChild( new PicassoTextCheck( _text, page.Profanity ) );
		var foot = _form.AddChild<Sandbox.UI.Panel>( "form-foot" );
		_counter = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_counter.AddClass( "form-counter" );
		_caps = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_caps.AddClass( "form-caps" );
		foot.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		System.Action cancel = () => Show( _share );
		_cancel = foot.AddChild( new PicassoButton( "Cancel", "secondary", cancel ) );
		System.Action post = Post;
		_post = foot.AddChild( new PicassoButton( "Post", "primary", post ) );
	}

	/// <summary>Starts afresh for <paramref name="share"/>: no stars, no text, not editing.</summary>
	public void Show( PicassoShare share )
	{
		_share = share;
		_editing = false;
		_text.Text = "";
		Pick( 0 );
		ShowState();
	}

	/// <summary>Edits your <paramref name="review"/>: its stars and text in the form.</summary>
	public void Edit( PicassoShareReview review )
	{
		_editing = true;
		_text.Text = review.Text ?? "";
		Pick( review.Stars );
		ShowState();
		_text.Focus();
	}

	void Pick( int stars )
	{
		_picked = stars;
		for ( int i = 0; i < _starButtons.Count; i++ ) _starButtons[i].Active = i < stars;
		ShowState();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _share is null ) return;
		var length = (_text.Text ?? "").Length;
		if ( _workshop.Version != _versionShown || length != _lengthShown || _check.Changes != _checkShown ) ShowState();
	}

	// What shows: the form, or why not; the counter, the caps and Post's state
	void ShowState()
	{
		if ( _share is null ) return;
		_versionShown = _workshop.Version;
		_lengthShown = (_text.Text ?? "").Length;
		_checkShown = _check.Changes;

		var mine = _workshop.MyReview( _share.Id );
		var why = !_workshop.ReviewsAvailable ? "Reviews come with the online workshop."
			: !_workshop.Online ? _workshop.OfflineReason + ": reviews wait until it's back."
			: _share.Author == _workshop.Me ? "This is your share: others review it."
			: !_share.IsListed() ? "Only a live share can be reviewed."
			: mine is not null && !_editing ? ""
			: !_editing && _workshop.ReviewsLeft <= 0 ? "You've posted as many reviews as you can today. Try again tomorrow."
			: _editing && _workshop.ReviewEditsLeft <= 0 ? "You've edited reviews as often as you can today. Try again tomorrow."
			: "";
		var showForm = why == "" && (mine is null || _editing);
		_title.SetClass( "hidden", !showForm && why == "" );
		_title.Text = _editing ? "Edit your review" : "Write a review";
		_why.Text = why;
		_why.SetClass( "hidden", why == "" );
		_form.SetClass( "hidden", !showForm );
		SetClass( "hidden", why == "" && !showForm );
		if ( !showForm ) return;

		var text = Clean( _text.Text ?? "" );
		_counter.Text = text == "" ? "Rating only" : _lengthShown + "/" + _workshop.ReviewChars;
		_counter.SetClass( "over", _lengthShown > _workshop.ReviewChars );
		_caps.Text = _editing ? Caps( _workshop.ReviewEditsLeft, "edit", "edits" ) : Caps( _workshop.ReviewsLeft, "review", "reviews" );
		_cancel.SetClass( "hidden", !_editing );
		var cant = _picked < 1 ? "Pick 1 to 5 stars"
			: _lengthShown > _workshop.ReviewChars ? "Make it " + _workshop.ReviewChars + " characters or fewer"
			: _check.Flagged ? _check.Why
			: "";
		_post.Text = _editing ? "Save" : "Post";
		_post.SetEnabled( cant == "", cant );
	}

	static string Caps( int left, string one, string many )
	{
		if ( left <= 0 ) return "No " + many + " left today";
		return left == 1 ? "You can post 1 more " + one + " today" : "You can post " + left + " more " + many + " today";
	}

	void Post()
	{
		if ( _share is null || _picked < 1 ) return;
		var text = Clean( _text.Text ?? "" );
		// Read now, not after the pause: what is sent is what was checked
		if ( text != "" && _check.Read( text ) ) return;
		_workshop.Review( _share.Id, _picked, text );
		if ( !_editing ) _text.Text = "";
		_editing = false;
		ShowState();
	}

	/// <summary>The text as sent: zero-width and format characters out, trimmed; nothing but spaces is "".</summary>
	public static string Clean( string text )
	{
		var kept = new System.Text.StringBuilder( text.Length );
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( (c >= '\u200B' && c <= '\u200F') || (c >= '\u2060' && c <= '\u2064') || c == '\uFEFF' ) continue;
			kept.Append( c );
		}
		return kept.ToString().Trim();
	}
}
