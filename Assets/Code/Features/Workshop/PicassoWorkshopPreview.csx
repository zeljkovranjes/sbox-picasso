/// <summary>
/// A share's page, inside the Workshop window in place of the grid (the back arrow left of its title, or Escape, returns): its kind and name, a
/// large picture area with Try on, Wear and Copy under it (Wear puts it on and keeps a copy; Copy keeps an editable
/// copy and opens its editor), what's inside (folded) or its code; beside it the author (click for their profile),
/// your own share's state ("In review, usually within an hour" / "Live"), the description, the votes, then the ratings
/// and reviews (<see cref="PicassoWorkshopReviews"/>). Tools in its header: Take off, View code, Report; for your own
/// share Edit, Unpublish or Publish again, Delete. Rebuilt only when the workshop changes, never per frame; the
/// reviews (and what you are typing) stay as they are meanwhile.
/// </summary>
public sealed class PicassoWorkshopPreview : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoShareRules _rules = new PicassoShareRules();
	Sandbox.UI.Label _kind;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _tools;
	Sandbox.UI.Panel _scroll;
	Sandbox.UI.Panel _left;
	Sandbox.UI.Panel _info;
	PicassoWorkshopReviews _reviews;
	PicassoShare _share;
	bool _withItem;
	bool _showCode;
	bool _trying;
	int _versionShown = -1;
	string _modelShown = "";
	// The big picture's 3D preview, kept across rebuilds of the same share
	PicassoTurntable _turntable;
	string _turntableFor = "";
	// The score the page showed last, and for which share (the votes count from it)
	string _scoreFor = "";
	int _scoreShown;
	// Why the share's item can't be fetched now (offline, the download gate) as shown; whether a fetch was turned away
	// (it is asked again once that clears); the second the reason was last looked at (the gate's countdown)
	string _refusalShown = "";
	bool _fetchRefused;
	int _secondShown;

	public PicassoWorkshopPreview( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		AddClass( "ws-share" );
		AddClass( "hidden" );

		var head = AddChild<Sandbox.UI.Panel>( "share-head" );
		System.Action close = () => _page.Pick( null );
		head.AddChild( new PicassoIconButton( "arrow-left", "Back to the Workshop", "Esc", close ) ).AddClass( "share-back" );
		var titles = head.AddChild<Sandbox.UI.Panel>( "share-titles" );
		_kind = titles.AddChild( new Sandbox.UI.Label( "" ) );
		_kind.AddClass( "share-kind" );
		_name = titles.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "share-name" );
		_tools = head.AddChild<Sandbox.UI.Panel>( "share-tools" );

		_scroll = AddChild<Sandbox.UI.Panel>( "share-scroll picasso-scroll" );
		var columns = _scroll.AddChild<Sandbox.UI.Panel>( "share-columns" );
		_left = columns.AddChild<Sandbox.UI.Panel>( "share-left" );
		var right = columns.AddChild<Sandbox.UI.Panel>( "share-right" );
		_info = right.AddChild<Sandbox.UI.Panel>( "share-info" );
		// Reviews are hidden from the interface for now (owner, 2026-11-27); the panel and the server's reviews stay working
		_reviews = right.AddChild( new PicassoWorkshopReviews( page, workshop ) );
		_reviews.AddClass( "hidden" );
	}

	/// <summary>The share shown; null for none.</summary>
	public PicassoShare Showing => _share;

	/// <summary>Shows <paramref name="share"/> (null hides the page); <paramref name="code"/> opens its code.</summary>
	public void ShowShare( PicassoShare share, bool code )
	{
		var other = share is null || _share is null || share.Id != _share.Id;
		_share = share;
		_showCode = code;
		SetClass( "hidden", share is null );
		if ( share is not null && other ) FetchItem();
		if ( other ) _reviews.Show( share );
		if ( other ) _scroll.ScrollOffset = Vector2.Zero;
		Build();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _share is null ) return;
		var withItem = _workshop.Fetched( _share.Id ) is not null;
		var trying = _page.IsTrying( _share.Id );
		var refused = false;
		// Without its item: the reason it can't be fetched (offline, the gate's countdown) looked at once a second
		var second = (int)RealTime.Now;
		if ( !withItem && second != _secondShown )
		{
			_secondShown = second;
			refused = _workshop.FetchRefusal( _share.Id ) != _refusalShown;
		}
		if ( refused || withItem != _withItem || trying != _trying || _workshop.Version != _versionShown || _page.MyModel() != _modelShown ) Build();
	}

	// Asks for the share's item through the download gate; turned away (offline, the gate), it is asked again once that clears
	void FetchItem()
	{
		if ( _share is null || _workshop.Fetched( _share.Id ) is not null || _workshop.IsFetching( _share.Id ) ) return;
		_fetchRefused = _workshop.FetchRefusal( _share.Id ) != "";
		if ( !_fetchRefused ) _workshop.Fetch( _share.Id );
	}

	void Do( string action )
	{
		if ( _share is not null ) _page.Act( _share, action );
	}

	void Build()
	{
		_versionShown = _workshop.Version;
		_modelShown = _page.MyModel();
		// The preview steps out before the picture is cleared; another share (or none) gets a new one
		if ( _turntable is not null && _turntable.IsValid() ) _turntable.Parent = null;
		_left.DeleteChildren( true );
		_info.DeleteChildren( true );
		_tools.DeleteChildren( true );
		if ( _share is null )
		{
			DropTurntable();
			return;
		}
		var latest = _workshop.Share( _share.Id );
		if ( latest is not null ) _share = latest;
		var share = _share;
		var item = _workshop.Fetched( share.Id );
		_withItem = item is not null;
		_trying = _page.IsTrying( share.Id );
		_refusalShown = item is null ? _workshop.FetchRefusal( share.Id ) : "";
		if ( _fetchRefused && _refusalShown == "" ) FetchItem();
		var mine = share.Author == _workshop.Me;

		var tag = _page.TagOf( share );
		_kind.Text = _rules.KindName( share.Kind, false ) + (tag == "" ? "" : ", " + tag);
		_name.Text = share.Name;
		_name.Tooltip = share.Name;
		Tools( share, mine );

		// Left: the picture, the three actions, what's inside
		var thumb = PicassoWorkshopCard.AddThumb( _left, share, mine );
		thumb.AddClass( "large" );
		PicassoWorkshopCard.AddTurntable( thumb, BigTurntable( share ) );
		if ( share.Kind == PicassoShareRules.PoseKind ) PicassoWorkshopCard.SetPosePicture( thumb, item, share.Id );
		if ( _rules.IsSkin( share.Kind ) && !string.IsNullOrEmpty( item ) ) PicassoWorkshopCard.AddSkinChips( thumb, _workshop.Apply.SkinMarks( share.Id, item ) );
		var actions = _left.AddChild<Sandbox.UI.Panel>( "share-actions" );
		System.Action tryOn = () => Do( PicassoWorkshopPage.PreviewAction );
		System.Action wear = () => Do( PicassoWorkshopPage.AddAction );
		System.Action copy = () => Do( PicassoWorkshopPage.ForkAction );
		// Made for another character: nothing to try on or wear until you switch to it
		var whyNot = _page.WhyNotFor( share );
		// View model shares: tried on in first person, used (worn and kept), or kept without wearing
		var viewModel = _rules.IsViewModel( share.Kind );
		// Poses: tried on (held, nothing kept), used (held and kept in your poses), or kept
		var pose = share.Kind == PicassoShareRules.PoseKind;
		var tryButton = actions.AddChild( new PicassoButton( _trying ? "Stop trying on" : viewModel ? "Try on (view model)" : "Try on", "secondary", tryOn ) );
		tryButton.Tooltip = viewModel ? "See it on your arms and weapon in the studio; nothing is kept" : pose ? "Hold it on your character; nothing is kept" : "See it on your character; nothing is kept";
		var wearButton = actions.AddChild( new PicassoButton( viewModel || pose ? "Use" : "Wear", "primary", wear ) );
		wearButton.Tooltip = viewModel ? "Use it on your arms and keep it in your view model skins" : pose ? "Hold it and keep it in your poses" : "Put it on and keep a copy";
		if ( share.Kind == PicassoShareRules.StickerKind )
		{
			// A sticker is kept, then placed from Stickers
			tryButton.SetEnabled( false, "Keep it, then place it from Stickers" );
			wearButton.Text = "Keep";
			wearButton.Tooltip = "Keep it in your sticker designs";
		}
		if ( whyNot != "" && !_trying )
		{
			tryButton.SetEnabled( false, whyNot );
			wearButton.SetEnabled( false, whyNot );
		}
		var copyButton = actions.AddChild( new PicassoButton( viewModel || pose ? "Keep" : "Copy", "secondary", copy ) );
		copyButton.Tooltip = viewModel ? "Keep it in your view model skins without using it" : pose ? "Keep it in your poses without holding it" : "Keep a copy of your own to change";
		// Its item can't be fetched now (offline, or the download gate's wait): nothing to try on, wear or copy yet
		if ( item is null && _refusalShown != "" && !_trying )
		{
			tryButton.SetEnabled( false, _refusalShown );
			wearButton.SetEnabled( false, _refusalShown );
			copyButton.SetEnabled( false, _refusalShown );
		}
		if ( pose ) PicassoWorkshopCard.AddMountLogos( _left, share );
		if ( whyNot != "" ) Note( _left, whyNot + "." );
		Inside( share, item );

		// Right: who, state, what it is, votes
		var author = _info.AddChild<Sandbox.UI.Panel>( "share-author" );
		author.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "medium" ) );
		PicassoWorkshopAvatar.AddName( author, share.Author, share.AuthorName, share.AuthorRole, "author" );
		PicassoText.Separator( author );
		author.AddChild( new Sandbox.UI.Label( PicassoWorkshopCard.Age( share.Created ) ) ).AddClass( "age" );
		author.Tooltip = "Open their profile";
		System.Action profile = () => _page.ShowAuthor( share.Author, share.AuthorName, share.AuthorRole );
		author.AddEventListener( "onclick", profile );

		var state = PicassoWorkshopCard.StateOf( share, mine, true );
		if ( state != "" )
		{
			var label = _info.AddChild( new Sandbox.UI.Label( state ) );
			label.AddClass( "share-state" );
			label.SetClass( "live", state == "Live" );
		}
		if ( share.Held && mine ) Note( _info, share.ReportsCleared ? "Held back after reports." : "Held back after reports: edit it to clear them (once), or delete it." );

		if ( share.Description != "" ) _info.AddChild( new Sandbox.UI.Label( share.Description ) ).AddClass( "share-description" );
		var votes = _info.AddChild<Sandbox.UI.Panel>( "share-votes" );
		var before = _scoreFor == share.Id ? _scoreShown : share.Score();
		_scoreFor = share.Id;
		_scoreShown = share.Score();
		PicassoWorkshopCard.AddVotes( votes, _workshop, share, "large", before );
		votes.AddChild( new Sandbox.UI.Label( share.Ups + " up, " + share.Downs + " down" ) ).AddClass( "share-counts" );
	}

	// The same share keeps its preview, and a new model for it (yours changed, or a style switch) glitches in; another
	// share gets a new one (null when it has no model this game knows)
	PicassoTurntable BigTurntable( PicassoShare share )
	{
		var model = _workshop.Apply.PreviewModel( share );
		var key = share.Id + "|" + model;
		if ( key == _turntableFor && (_turntable is null || _turntable.IsValid()) ) return _turntable;
		if ( model != "" && _turntable is not null && _turntable.IsValid() && _turntableFor.StartsWith( share.Id + "|", StringComparison.Ordinal ) )
		{
			var loaded = Model.Load( model );
			if ( loaded is not null && !loaded.IsError )
			{
				_turntable.ShowModel( model );
				_turntableFor = key;
				return _turntable;
			}
		}
		DropTurntable();
		_turntableFor = key;
		if ( model == "" ) return null;
		_turntable = new PicassoTurntable( model );
		if ( _turntable.HasModel ) return _turntable;
		_turntable.Delete( true );
		_turntable = null;
		return null;
	}

	void DropTurntable()
	{
		if ( _turntable is not null && _turntable.IsValid() ) _turntable.Delete( true );
		_turntable = null;
		_turntableFor = "";
	}

	public override void OnDeleted()
	{
		DropTurntable();
		base.OnDeleted();
	}

	void Tools( PicassoShare share, bool mine )
	{
		System.Action remove = () => Do( PicassoWorkshopPage.RemoveAction );
		System.Action code = () =>
		{
			_showCode = !_showCode;
			Build();
		};
		var takeOff = _tools.AddChild( new PicassoIconButton( "take-off", "Take off what Wear put on", "", remove ) );
		if ( _refusalShown != "" ) takeOff.SetEnabled( false, _refusalShown );
		// Changing your share, and reporting, need the workshop server
		var offline = _workshop.OfflineReason;
		var codeButton = _tools.AddChild( new PicassoIconButton( "code", _showCode ? "Show what's inside" : "View code", "", code ) );
		codeButton.Active = _showCode;
		if ( mine )
		{
			System.Action edit = () => PicassoWorkshopPublish.Edit( _page, share );
			System.Action listing = () => Do( share.Hidden ? PicassoWorkshopPage.RepublishAction : PicassoWorkshopPage.UnpublishAction );
			System.Action delete = () => _page.ConfirmDelete( share );
			_tools.AddChild( new PicassoIconButton( "edit", "Edit name and description", "", edit ) ).SetEnabled( offline == "", offline );
			_tools.AddChild( new PicassoIconButton( share.Hidden ? "upload" : "preview-off", share.Hidden ? "Publish again" : "Unpublish", "", listing ) ).SetEnabled( offline == "", offline );
			_tools.AddChild( new PicassoIconButton( "delete", "Delete for good", "", delete ) ).SetEnabled( offline == "", offline );
			return;
		}
		PicassoIconButton report = null;
		System.Action reasons = () =>
		{
			var at = report.Box.Rect;
			var menu = PicassoContextMenu.OpenAt( this, new Vector2( at.Left, at.Bottom ) );
			menu.AddHeading( "Report it as" );
			_page.AddReasons( menu, share );
		};
		report = _tools.AddChild( new PicassoIconButton( "report", "Report", "", reasons ) );
		report.SetEnabled( offline == "" && share.IsListed(), offline != "" ? offline : "Only a live share can be reported" );
	}

	// What's inside (folded: progressive disclosure), or its code
	void Inside( PicassoShare share, string item )
	{
		if ( item is null )
		{
			Note( _left, _workshop.IsFetching( share.Id ) ? "Fetching what's inside…" : _refusalShown != "" ? _refusalShown + ": what's inside shows once it can be fetched." : "What's inside couldn't be fetched: it may have been taken down." );
			return;
		}
		if ( _showCode )
		{
			var text = _contents.Code( share, item );
			var view = _left.AddChild( new PicassoPropertySection( "Code", true ) );
			var box = view.Content.AddChild<Sandbox.UI.Panel>( "side-code" );
			box.AddChild( new Sandbox.UI.Label( text == "" ? "No code in it." : text ) ).AddClass( "code-text" );
			return;
		}
		var details = _left.AddChild( new PicassoPropertySection( "What's inside", false ) );
		foreach ( var line in _contents.Details( share, item, _workshop.Apply ) ) details.Content.AddChild( new Sandbox.UI.Label( line ) ).AddClass( "detail" );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );
}
