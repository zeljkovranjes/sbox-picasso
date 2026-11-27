/// <summary>
/// A share's item page, beside the Workshop page and as tall as it (on its left, or its right when there is no room):
/// its kind and name, its picture area, the author (click for their profile), its votes, a row of icon actions (Try on,
/// Take off, Fork, View code, Report; for your own: Edit, Unpublish or Publish again, Delete), its description, then
/// everything inside it (or its code). The footer holds Try on and the primary, Add to my character.
/// </summary>
public sealed class PicassoWorkshopPreview : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoWorkshopSystem _workshop;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoShareRules _rules = new PicassoShareRules();
	Sandbox.UI.Label _kind;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _body;
	PicassoButton _tryButton;
	PicassoShare _share;
	bool _withItem;
	bool _showCode;
	bool _trying;
	int _versionShown = -1;

	public PicassoWorkshopPreview( PicassoWorkshopPage page, PicassoWorkshopSystem workshop )
	{
		_page = page;
		_workshop = workshop;
		AddClass( "ws-side" );
		AddClass( "hidden" );

		var head = AddChild<Sandbox.UI.Panel>( "side-head" );
		var titles = head.AddChild<Sandbox.UI.Panel>( "side-titles" );
		_kind = titles.AddChild( new Sandbox.UI.Label( "" ) );
		_kind.AddClass( "side-kind" );
		_name = titles.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "side-name" );
		System.Action close = () => _page.Pick( null );
		head.AddChild( new PicassoButton( "Go back", "ghost", close ) );

		_body = AddChild<Sandbox.UI.Panel>( "side-body picasso-scroll" );

		var foot = AddChild<Sandbox.UI.Panel>( "side-foot" );
		System.Action tryOn = () => Do( PicassoWorkshopPage.PreviewAction );
		_tryButton = foot.AddChild( new PicassoButton( "Try on", "secondary", tryOn ) );
		System.Action add = () => Do( PicassoWorkshopPage.AddAction );
		foot.AddChild( new PicassoButton( "Add to me", "primary", add ) );
	}

	/// <summary>The share shown; null for none.</summary>
	public PicassoShare Showing => _share;

	/// <summary>Shows <paramref name="share"/> (null hides the page); <paramref name="code"/> opens its code.</summary>
	public void ShowShare( PicassoShare share, bool code )
	{
		_share = share;
		_showCode = code;
		SetClass( "hidden", share is null );
		if ( share is not null ) _workshop.ItemOf( share.Id );
		Build();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _share is null ) return;
		// The left side, or the right when the page sits too near the screen's left edge
		if ( Parent is not null ) SetClass( "right", Parent.Box.Rect.Left < Box.Rect.Width + 16f );
		var withItem = _workshop.Fetched( _share.Id ) is not null;
		var trying = _page.IsTrying( _share.Id );
		if ( withItem != _withItem || trying != _trying || _workshop.Version != _versionShown ) Build();
	}

	void Do( string action )
	{
		if ( _share is not null ) _page.Act( _share, action );
	}

	void Build()
	{
		_versionShown = _workshop.Version;
		var scroll = _body.ScrollOffset;
		_body.DeleteChildren( true );
		if ( _share is null ) return;
		var latest = _workshop.Share( _share.Id );
		if ( latest is not null ) _share = latest;
		var share = _share;
		var item = _workshop.Fetched( share.Id );
		_withItem = item is not null;
		_trying = _page.IsTrying( share.Id );
		var mine = share.Author == _workshop.Me;

		_kind.Text = _rules.KindName( share.Kind, false ) + (_page.TagOf( share ) == "" ? "" : " · " + _page.TagOf( share ));
		_name.Text = share.Name;
		_name.Tooltip = share.Name;
		_tryButton.Text = _trying ? "Stop trying on" : "Try on";

		PicassoWorkshopCard.AddThumb( _body, share );

		var author = _body.AddChild<Sandbox.UI.Panel>( "side-author" );
		author.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "medium" ) );
		PicassoWorkshopAvatar.AddName( author, share.Author, share.AuthorName, "author" );
		author.AddChild( new Sandbox.UI.Label( "· " + PicassoWorkshopCard.Age( share.Created ) ) ).AddClass( "age" );
		author.Tooltip = "Open their profile";
		System.Action profile = () =>
		{
			_page.ShowAuthor( share.Author, share.AuthorName );
			_page.Pick( null );
		};
		author.AddEventListener( "onclick", profile );

		Votes( share, mine );

		if ( share.Held ) Warning( "Held back after reports" + (mine ? ": edit it to clear them (once), or delete it." : ".") );
		else if ( share.Hidden ) Warning( "Unpublished: only you see it." );

		var icons = _body.AddChild<Sandbox.UI.Panel>( "side-icons" );
		System.Action remove = () => Do( PicassoWorkshopPage.RemoveAction );
		System.Action fork = () => Do( PicassoWorkshopPage.ForkAction );
		System.Action code = () =>
		{
			_showCode = !_showCode;
			Build();
		};
		icons.AddChild( new PicassoIconButton( "take-off", "Take off what Add put on", "", remove ) );
		icons.AddChild( new PicassoIconButton( "fork", "Fork: a copy of your own to edit", "", fork ) );
		var codeButton = icons.AddChild( new PicassoIconButton( "code", _showCode ? "Show what's inside" : "View code", "", code ) );
		codeButton.Active = _showCode;
		if ( mine )
		{
			System.Action edit = () => PicassoWorkshopPublish.Edit( _page, share );
			System.Action listing = () => Do( share.Hidden ? PicassoWorkshopPage.RepublishAction : PicassoWorkshopPage.UnpublishAction );
			System.Action delete = () => _page.ConfirmDelete( share );
			icons.AddChild( new PicassoIconButton( "edit", "Edit name and description", "", edit ) );
			icons.AddChild( new PicassoIconButton( share.Hidden ? "upload" : "preview-off", share.Hidden ? "Publish again" : "Unpublish", "", listing ) );
			icons.AddChild( new PicassoIconButton( "delete", "Delete for good", "", delete ) );
		}
		else
		{
			PicassoIconButton report = null;
			System.Action reasons = () =>
			{
				var at = report.Box.Rect;
				var menu = PicassoContextMenu.OpenAt( this, new Vector2( at.Left, at.Bottom ) );
				menu.AddHeading( "Report it as" );
				_page.AddReasons( menu, share );
			};
			report = icons.AddChild( new PicassoIconButton( "report", "Report", "", reasons ) );
			report.SetEnabled( share.IsListed(), "Only a listed share can be reported" );
		}

		if ( share.Description != "" ) _body.AddChild( new Sandbox.UI.Label( share.Description ) ).AddClass( "side-description" );

		if ( item is null )
		{
			_body.AddChild( new Sandbox.UI.Label( _workshop.IsFetching( share.Id ) ? "Fetching what's inside…" : "What's inside couldn't be fetched: it may have been taken down." ) ).AddClass( "ws-note" );
			_body.ScrollOffset = scroll;
			return;
		}
		if ( _showCode )
		{
			var text = _contents.Code( share, item );
			var view = _body.AddChild( new PicassoPropertySection( "Code", true ) );
			var box = view.Content.AddChild<Sandbox.UI.Panel>( "side-code" );
			box.AddChild( new Sandbox.UI.Label( text == "" ? "No code in it." : text ) ).AddClass( "code-text" );
		}
		else
		{
			var details = _body.AddChild( new PicassoPropertySection( "What's inside", true ) );
			foreach ( var line in _contents.Details( share, item, _workshop.Apply ) ) details.Content.AddChild( new Sandbox.UI.Label( line ) ).AddClass( "detail" );
		}
		_body.ScrollOffset = scroll;
	}

	void Warning( string text ) => _body.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "side-warning" );

	void Votes( PicassoShare share, bool mine )
	{
		var votes = _body.AddChild<Sandbox.UI.Panel>( "side-votes" );
		var vote = _workshop.VoteOf( share.Id );
		var why = mine ? "You can't vote on your own" : !share.IsListed() ? "Only a listed share can be voted on" : "";
		var id = share.Id;
		System.Action voteUp = () => _workshop.Vote( id, 1 );
		System.Action voteDown = () => _workshop.Vote( id, -1 );
		var up = votes.AddChild( new PicassoIconButton( "vote-up", vote > 0 ? "Take your vote back" : "Vote up", "", voteUp ) );
		up.Active = vote > 0;
		up.SetEnabled( why == "", why );
		votes.AddChild( new Sandbox.UI.Label( share.Score().ToString() ) ).AddClass( "side-score" );
		var down = votes.AddChild( new PicassoIconButton( "vote-down", vote < 0 ? "Take your vote back" : "Vote down", "", voteDown ) );
		down.Active = vote < 0;
		down.SetEnabled( why == "", why );
		votes.AddChild( new Sandbox.UI.Label( share.Ups + " up · " + share.Downs + " down" ) ).AddClass( "side-counts" );
	}
}
