/// <summary>
/// A share's item page, Steam Workshop style, inside the Workshop window one level below the grid (the back arrow
/// left of its title, or Escape, returns):
/// - head: its kind and what it is for over its name; tools at the right (View code, Take off, Report; for your own
///   Edit, Unpublish or Publish again, Delete);
/// - left: the big live preview (the item turning in 3D when it has a model; with "Show on me" on, it is also tried on
///   your character beside the window), the description, its tags (each a search), what's inside (folded) or its code,
///   then ratings and reviews (<see cref="PicassoWorkshopReviews"/>);
/// - right: the author with their avatar (their profile on a click), the stars, the votes (thumbs up and down), and
///   the file's details (kind, made for, users, published, size, code);
/// - the window's footer: the "Show on me" switch (remembered), then Favourite, Copy or Keep a copy, and Wear or Use
///   (the Steam Workshop's subscribe), the primary, bottom right.
/// Rebuilt only when the workshop changes, never per frame; the reviews (and what you are typing) stay as they are.
/// </summary>
public sealed class PicassoWorkshopPreview : Sandbox.UI.Panel
{
	const string ShowOnMeKey = "workshop/showonme";

	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoShareRules _rules = new PicassoShareRules();
	Sandbox.UI.Label _kind;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _tools;
	Sandbox.UI.Panel _scroll;
	Sandbox.UI.Panel _left;
	Sandbox.UI.Panel _about;
	Sandbox.UI.Panel _info;
	PicassoWorkshopReviews _reviews;
	PicassoToggle _showOnMe;
	Sandbox.UI.Panel _showOnMeRow;
	Sandbox.UI.Label _footNote;
	PicassoButton _favourite;
	PicassoButton _copy;
	PicassoButton _wear;
	PicassoShare _share;
	bool _withItem;
	bool _showCode;
	bool _trying;
	int _versionShown = -1;
	string _modelShown = "";
	// The share "Show on me" tried on by itself already (once per opening)
	string _autoTried = "";
	// Why "Show on me" couldn't try it on ("" when it did), shown in the footer
	string _tryNote = "";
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

	/// <summary>The page's row in the window's footer (the page puts it there; shown while a share is).</summary>
	public Sandbox.UI.Panel Foot { get; private set; }

	public PicassoWorkshopPreview( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		AddClass( "ws-share" );
		AddClass( "hidden" );

		var head = AddChild<Sandbox.UI.Panel>( "share-head" );
		System.Action close = () => _page.Pick( null );
		head.AddChild( new PicassoIconButton( "arrow-left", "Back", "Esc", close ) ).AddClass( "share-back" );
		var titles = head.AddChild<Sandbox.UI.Panel>( "share-titles" );
		_kind = PicassoText.Clip( titles.AddChild( new Sandbox.UI.Label( "" ) ) );
		_kind.AddClass( "share-kind" );
		_name = PicassoText.Clip( titles.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "share-name" );
		_tools = head.AddChild<Sandbox.UI.Panel>( "share-tools" );

		_scroll = AddChild<Sandbox.UI.Panel>( "share-scroll picasso-scroll" );
		var columns = _scroll.AddChild<Sandbox.UI.Panel>( "share-columns" );
		var main = columns.AddChild<Sandbox.UI.Panel>( "share-main" );
		_left = main.AddChild<Sandbox.UI.Panel>( "share-left" );
		_about = main.AddChild<Sandbox.UI.Panel>( "share-about" );
		_reviews = main.AddChild( new PicassoWorkshopReviews( page, workshop ) );
		_info = columns.AddChild<Sandbox.UI.Panel>( "share-side" );

		// The footer: Show on me at the left; Favourite, Copy and the primary Wear at the right
		Foot = new Sandbox.UI.Panel();
		Foot.AddClass( "ws-share-foot" );
		Foot.AddClass( "hidden" );
		_showOnMeRow = Foot.AddChild<Sandbox.UI.Panel>( "show-on-me" );
		_showOnMe = _showOnMeRow.AddChild( new PicassoToggle() );
		_showOnMe.Default = true;
		_showOnMe.Set( PicassoUiMemory.GetFlag( ShowOnMeKey, true ), false );
		System.Action<bool> showOnMe = ShowOnMe;
		_showOnMe.Changed = showOnMe;
		_showOnMeRow.AddChild( new Sandbox.UI.Label( "Show on me" ) ).AddClass( "show-on-me-label" );
		_footNote = PicassoText.Clip( Foot.AddChild( new Sandbox.UI.Label( "" ) ) );
		_footNote.AddClass( "foot-note" );
		Foot.AddChild<Sandbox.UI.Panel>( "ws-spacer" );
		System.Action favourite = () =>
		{
			if ( _share is not null ) _workshop.ToggleFavourite( _share.Id );
		};
		_favourite = Foot.AddChild( new PicassoButton( "Favourite", "secondary", favourite ) );
		System.Action copy = () => Do( PicassoWorkshopPage.ForkAction );
		_copy = Foot.AddChild( new PicassoButton( "Copy", "secondary", copy ) );
		System.Action wear = () => Do( PicassoWorkshopPage.AddAction );
		_wear = Foot.AddChild( new PicassoButton( "Wear", "primary", wear ) );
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
		if ( other )
		{
			_autoTried = "";
			_tryNote = "";
		}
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
		// "Show on me": tried on by itself once its item is here, once per opening
		if ( withItem && _showOnMe.Value && _autoTried != _share.Id )
		{
			_autoTried = _share.Id;
			_tryNote = _page.TryOnQuietly( _share );
			trying = _page.IsTrying( _share.Id );
			_versionShown = -1;
		}
		if ( refused || withItem != _withItem || trying != _trying || _workshop.Version != _versionShown || _page.MyModel() != _modelShown ) Build();
		DressLive();
	}

	void ShowOnMe( bool on )
	{
		PicassoUiMemory.SetFlag( ShowOnMeKey, on );
		if ( _share is null ) return;
		if ( on ) _tryNote = _page.TryOnQuietly( _share );
		else
		{
			_page.StopTrying();
			_tryNote = "";
		}
		_autoTried = _share.Id;
		Build();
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
		_about.DeleteChildren( true );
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
		Tools( share, mine );

		// The big picture
		var thumb = PicassoWorkshopCard.AddThumb( _left, share, mine );
		thumb.AddClass( "large" );
		// Skins, cosmetic skins and finishes: the item turning in 3D wearing the look, before you wear it or hold its
		// weapon; other kinds their picture (the still), or their item turning
		var lookSource = LookSourceOf( share, item );
		if ( lookSource != "" )
		{
			var model = share.Kind == PicassoShareRules.FinishKind ? _workshop.Apply.FinishModel() : _workshop.Apply.PreviewModel( share );
			var live = BigTurntable( share, model );
			PicassoWorkshopCard.AddTurntable( thumb, live );
			if ( live is not null && lookSource != _liveSource )
			{
				_liveSource = lookSource;
				_liveDressed = false;
			}
		}
		else
		{
			PicassoWorkshopCard.AddTurntable( thumb, _page.Stills.Makes( share ) ? null : BigTurntable( share, _workshop.Apply.PreviewModel( share ) ) );
			PicassoWorkshopCard.AddStill( thumb, _page.Stills, share );
		}
		if ( share.Kind == PicassoShareRules.PoseKind ) PicassoWorkshopCard.SetPosePicture( thumb, item, share.Id );
		// Nothing to show in it (no model this game knows, no pose picture): a short strip, not a big empty box
		thumb.SetClass( "no-picture", !thumb.HasClass( "has-turntable" ) && !thumb.HasClass( "has-still" ) && !thumb.Children.Any( c => c.HasClass( "card-pose" ) ) );
		if ( _rules.IsSkin( share.Kind ) && !string.IsNullOrEmpty( item ) ) PicassoWorkshopCard.AddSkinChips( thumb, _workshop.Apply.SkinMarks( share.Id, item ) );
		if ( _trying )
		{
			// One label at the picture's corner: your own share's state ("Live") gives way to it (the side column keeps it)
			var state = thumb.Children.OfType<Sandbox.UI.Label>().FirstOrDefault( l => l.HasClass( "card-state" ) );
			if ( state is null ) thumb.AddChild( new Sandbox.UI.Label( "On you now" ) ).AddClass( "card-state" );
			else state.Text = "On you now";
		}
		if ( share.Kind == PicassoShareRules.PoseKind ) PicassoWorkshopCard.AddMountLogos( _left, share );

		// What it is: description, tags, what's inside
		_about.AddChild( new Sandbox.UI.Label( share.Description == "" ? "No description." : share.Description ) ).SetClass( "share-description", true );
		Tags( share );
		Inside( share, item );

		Side( share, item, mine );
		Footer( share, item );
	}

	// The right column: who made it, how it's rated, and the file's details
	void Side( PicassoShare share, string item, bool mine )
	{
		var author = _info.AddChild<Sandbox.UI.Panel>( "share-author" );
		author.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "medium" ) );
		var who = author.AddChild<Sandbox.UI.Panel>( "author-text" );
		PicassoWorkshopAvatar.AddName( who, share.Author, share.AuthorName, share.AuthorRole, "author" );
		who.AddChild( new Sandbox.UI.Label( "Published " + PicassoWorkshopCard.Age( share.Created ) ) ).AddClass( "age" );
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

		var rating = _info.AddChild<Sandbox.UI.Panel>( "share-rating" );
		PicassoWorkshopCard.AddStars( rating, share );
		if ( share.Ratings > 0 ) rating.AddChild( new Sandbox.UI.Label( share.Rating.ToString( "0.0" ) ) ).AddClass( "rating-average" );

		var votes = _info.AddChild<Sandbox.UI.Panel>( "share-votes" );
		var before = _scoreFor == share.Id ? _scoreShown : share.Score();
		_scoreFor = share.Id;
		_scoreShown = share.Score();
		PicassoWorkshopCard.AddVotes( votes, _workshop, share, "large", before );
		votes.AddChild( new Sandbox.UI.Label( share.Ups + " up, " + share.Downs + " down" ) ).AddClass( "share-counts" );

		var details = _info.AddChild<Sandbox.UI.Panel>( "share-details" );
		Detail( details, "Kind", _rules.KindName( share.Kind, false ) );
		var tag = _page.TagOf( share );
		if ( tag != "" ) Detail( details, "For", tag );
		Detail( details, "Users", PicassoWorkshopCard.Count( share.Uses ) );
		Detail( details, "Published", new System.DateTime( share.Created, System.DateTimeKind.Utc ).ToLocalTime().ToString( "d MMM yyyy" ) );
		Detail( details, "Size", item is null ? "Not fetched yet" : Math.Max( 1, (item.Length + 1023) / 1024 ) + " KB" );
		Detail( details, "Code", share.HasCode ? "Yes" : "No" );
	}

	static void Detail( Sandbox.UI.Panel parent, string name, string value )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "detail-row" );
		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "detail-name" );
		PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( value ) ) ).AddClass( "detail-value" );
	}

	// Its tags, each a search for more like it: the kind, the body part, the effects and finishes it holds
	void Tags( PicassoShare share )
	{
		var row = _about.AddChild<Sandbox.UI.Panel>( "share-tags" );
		Tag( row, _rules.KindName( share.Kind, false ), "kind:" + share.Kind.Replace( '-', '_' ) );
		if ( share.Part != "" ) Tag( row, share.Part, "part:" + share.Part );
		var shown = 0;
		foreach ( var effect in (share.Effects ?? "").Split( '|' ) )
			if ( effect != "" && shown++ < 4 ) Tag( row, effect, "effect:" + effect.Replace( ' ', '_' ) );
		foreach ( var finish in (share.Finishes ?? "").Split( '|' ) )
			if ( finish != "" && shown++ < 6 ) Tag( row, finish, "finish:" + finish.Replace( ' ', '_' ) );
	}

	void Tag( Sandbox.UI.Panel row, string text, string token )
	{
		var chip = PicassoText.Clip( row.AddChild( new Sandbox.UI.Label( text ) ) );
		chip.AddClass( "share-tag" );
		chip.Tooltip = "Find more: " + token;
		chip.TooltipClass = "picasso-tooltip";
		System.Action search = () => _page.SearchFor( token );
		chip.AddEventListener( "onclick", search );
	}

	// The footer's words and states for this share: Show on me, Favourite, Copy (or Keep a copy), Wear (or Use, Keep)
	void Footer( PicassoShare share, string item )
	{
		var kind = share.Kind;
		var sticker = kind == PicassoShareRules.StickerKind;
		var whyNot = _page.WhyNotFor( share );
		var gate = item is null && _refusalShown != "" ? _refusalShown : "";
		_showOnMeRow.SetClass( "off", sticker || whyNot != "" );
		_showOnMeRow.Tooltip = sticker ? "Keep it, then place it from Stickers" : whyNot != "" ? whyNot : "Try each share on your character as you open it; nothing is kept";
		_footNote.Text = whyNot != "" ? whyNot + "." : gate != "" ? gate + "." : _workshop.IsFetching( share.Id ) ? "Fetching…" : _showOnMe.Value ? _tryNote : "";

		var favourite = _workshop.Shelf.IsFavourite( share.Id );
		_favourite.Text = favourite ? "Favourited" : "Favourite";
		_favourite.Tooltip = favourite ? "In Your items, Favourites: press to take it out" : "Keep it in Your items, Favourites";
		_favourite.SetClass( "on", favourite );

		// Eyes have no library of their own: Wear puts them in your look
		_copy.SetClass( "hidden", sticker || kind == PicassoShareRules.EyesKind );
		_copy.Text = PicassoWorkshopPage.CopyWord( kind );
		_copy.Tooltip = kind == PicassoShareRules.AnimationKind ? "Keep it in your animations without playing it"
			: _rules.IsViewModel( kind ) ? "Keep it in your view model skins without using it"
			: kind == PicassoShareRules.PoseKind ? "Keep it in your poses without holding it"
			: "Keep a copy of your own to change";
		_copy.SetEnabled( gate == "", gate );

		_wear.Text = PicassoWorkshopPage.WearWord( kind );
		_wear.Tooltip = sticker ? "Keep it in your sticker designs"
			: kind == PicassoShareRules.AnimationKind ? "Play it on your character and keep it in your animations"
			: _rules.IsViewModel( kind ) ? "Use it on your arms and keep it in your view model skins"
			: kind == PicassoShareRules.PoseKind ? "Hold it and keep it in your poses"
			: "Put it on and keep a copy";
		var wearWhy = whyNot != "" ? whyNot : gate;
		_wear.SetEnabled( wearWhy == "", wearWhy );
	}

	// The same share keeps its preview, and a new model for it (yours changed, or a style switch) glitches in; another
	// share gets a new one (null when it has no model this game knows)
	PicassoTurntable BigTurntable( PicassoShare share, string model )
	{
		var key = share.Id + "|" + model;
		if ( key == _turntableFor && (_turntable is null || _turntable.IsValid()) ) return _turntable;
		if ( model != "" && _turntable is not null && _turntable.IsValid() && _turntableFor.StartsWith( share.Id + "|", StringComparison.Ordinal ) )
		{
			var loaded = Model.Load( model );
			if ( loaded is not null && !loaded.IsError )
			{
				_turntable.ShowModel( model );
				_turntableFor = key;
				// Another item (you picked up another weapon): its look goes on again
				_liveDresser?.Clear();
				_liveDressed = false;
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

	// The live preview's look: the share's skin code (a finish as a skin wearing it whole), worked out once per share
	string LookSourceOf( PicassoShare share, string item )
	{
		if ( string.IsNullOrEmpty( item ) ) return "";
		if ( share.Kind != PicassoShareRules.FinishKind && !_rules.IsSkin( share.Kind ) ) return "";
		if ( _lookFor != share.Id )
		{
			_lookFor = share.Id;
			_lookSource = _workshop.Apply.LookSource( share.Kind, item );
		}
		return _lookSource;
	}

	// The live preview: its look's code, whether it's fully on, and the dresser putting it on the turntable's item
	string _lookFor = "";
	string _lookSource = "";
	string _liveSource = "";
	bool _liveDressed;
	PicassoItemSkinDresser _liveDresser;

	// Puts the look on the turning item, a frame at a time until its parts and patterns are all on
	void DressLive()
	{
		if ( _liveSource == "" || _liveDressed || _turntable is null || !_turntable.IsValid() || _turntable.Parent is null ) return;
		if ( _liveDresser is null ) _liveDresser = _workshop.Apply.NewDresser();
		_liveDressed = _workshop.Apply.Dress( _liveDresser, _turntable.Renderer, _liveSource );
		_turntable.Redraw();
	}

	void DropTurntable()
	{
		_liveDresser?.Clear();
		_liveSource = "";
		_liveDressed = false;
		if ( _turntable is not null && _turntable.IsValid() ) _turntable.Delete( true );
		_turntable = null;
		_turntableFor = "";
	}

	public override void OnDeleted()
	{
		DropTurntable();
		base.OnDeleted();
	}

	// The head's icon tools: View code, Take off, Report; for your own share Edit, Unpublish or Publish again, Delete
	void Tools( PicassoShare share, bool mine )
	{
		System.Action code = () =>
		{
			_showCode = !_showCode;
			Build();
		};
		var codeButton = _tools.AddChild( new PicassoIconButton( "code", _showCode ? "Show what's inside" : "View code", "", code ) );
		codeButton.Active = _showCode;
		System.Action remove = () => Do( PicassoWorkshopPage.RemoveAction );
		var takeOff = _tools.AddChild( new PicassoIconButton( "take-off", "Take off what " + PicassoWorkshopPage.WearWord( share.Kind ) + " put on", "", remove ) );
		if ( _refusalShown != "" ) takeOff.SetEnabled( false, _refusalShown );
		// Changing your share, and reporting, need the workshop server
		var offline = _workshop.OfflineReason;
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
			if ( _workshop.CanReportPlayers )
			{
				_page.OpenReport( share );
				return;
			}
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
			Note( _about, _workshop.IsFetching( share.Id ) ? "Fetching what's inside…" : _refusalShown != "" ? _refusalShown + ": what's inside shows once it can be fetched." : "What's inside couldn't be fetched: it may have been taken down." );
			return;
		}
		if ( _showCode )
		{
			var text = _contents.Code( share, item );
			var view = _about.AddChild( new PicassoPropertySection( "Code", true ) );
			var box = view.Content.AddChild<Sandbox.UI.Panel>( "side-code" );
			box.AddChild( new Sandbox.UI.Label( text == "" ? "No code in it." : text ) ).AddClass( "code-text" );
			return;
		}
		var details = _about.AddChild( new PicassoPropertySection( "What's inside", false ) );
		foreach ( var line in _contents.Details( share, item, _workshop.Apply ) ) details.Content.AddChild( new Sandbox.UI.Label( line ) ).AddClass( "detail" );
	}

	static void Note( Sandbox.UI.Panel parent, string text ) => parent.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "ws-note" );
}
