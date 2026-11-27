/// <summary>
/// One share as a card, 240×300: a 16:10 picture area (its kind's badge, its kind and its initials; shares carry no
/// pictures), its name, the author (avatar and name, gold with the badge for Picasso's creator), and a badge row with
/// what it is for and its score. Hover turns the border gold with four corner brackets; picked, the corners stay with a
/// gold check. Clicking opens its item page, right-clicking its menu; both go to the page that made it.
/// </summary>
public sealed class PicassoWorkshopCard : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoShare _share;

	/// <param name="tag">What it is for, in words; "" for nothing.</param>
	/// <param name="picked">Whether its item page is open.</param>
	public PicassoWorkshopCard( PicassoWorkshopPage page, PicassoShare share, string tag, bool picked )
	{
		_page = page;
		_share = share;
		AddClass( "ws-card" );
		SetClass( "picked", picked );
		SetClass( "unlisted", !share.IsListed() );

		AddThumb( this, share );
		var check = AddChild<Sandbox.UI.Panel>( "card-check" );
		PicassoIcons.Add( check, "check" );

		var body = AddChild<Sandbox.UI.Panel>( "card-body" );
		var name = body.AddChild( new Sandbox.UI.Label( share.Name ) );
		name.AddClass( "card-name" );
		name.Tooltip = share.Name;
		var by = body.AddChild<Sandbox.UI.Panel>( "card-by" );
		by.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "small" ) );
		PicassoWorkshopAvatar.AddName( by, share.Author, share.AuthorName, "card-author" );
		var badges = body.AddChild<Sandbox.UI.Panel>( "card-badges" );
		var what = badges.AddChild( new Sandbox.UI.Label( tag == "" ? Age( share.Created ) : tag ) );
		what.AddClass( "card-tag" );
		var score = badges.AddChild<Sandbox.UI.Panel>( "card-score" );
		PicassoIcons.Add( score, "vote-up" );
		score.AddChild( new Sandbox.UI.Label( share.Score().ToString() ) );
		score.Tooltip = share.Ups + " up, " + share.Downs + " down";

		foreach ( var corner in new string[] { "tl", "tr", "bl", "br" } ) AddChild<Sandbox.UI.Panel>( "corner " + corner );

		System.Action open = () => _page.Pick( _share );
		AddEventListener( "onclick", open );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		_page.ShowMenu( _share );
	}

	/// <summary>Adds <paramref name="share"/>'s picture area to <paramref name="parent"/>: its kind's badge, kind, initials and state.</summary>
	public static Sandbox.UI.Panel AddThumb( Sandbox.UI.Panel parent, PicassoShare share )
	{
		var thumb = parent.AddChild<Sandbox.UI.Panel>( "card-thumb" );
		var art = thumb.AddChild<Sandbox.UI.Panel>( "card-art" );
		art.Style.SetBackgroundImage( PicassoIcons.Badge( BadgeOf( share.Kind ) ) );
		thumb.AddChild( new Sandbox.UI.Label( new PicassoShareRules().KindName( share.Kind, false ) ) ).AddClass( "card-kind" );
		thumb.AddChild( new Sandbox.UI.Label( Initials( share.Name ) ) ).AddClass( "card-initials" );
		var state = share.Held ? "Held after reports" : share.Hidden ? "Unpublished" : "";
		if ( state != "" ) thumb.AddChild( new Sandbox.UI.Label( state ) ).AddClass( "card-state" );
		return thumb;
	}

	/// <summary>A card's stand-in while the listing is on its way.</summary>
	public static Sandbox.UI.Panel Skeleton()
	{
		var card = new Sandbox.UI.Panel();
		card.AddClass( "ws-card" );
		card.AddClass( "skeleton" );
		card.AddChild<Sandbox.UI.Panel>( "card-thumb picasso-skeleton" );
		var body = card.AddChild<Sandbox.UI.Panel>( "card-body" );
		body.AddChild<Sandbox.UI.Panel>( "skeleton-line" );
		body.AddChild<Sandbox.UI.Panel>( "skeleton-line short" );
		body.AddChild<Sandbox.UI.Panel>( "skeleton-line short" );
		return card;
	}

	// The section badge that stands for a kind
	static string BadgeOf( string kind )
	{
		if ( kind == PicassoShareRules.OutfitKind ) return "customize";
		if ( kind == PicassoShareRules.EffectKind ) return "effects";
		if ( kind == PicassoShareRules.WeaponEffectKind ) return "effects";
		if ( kind == PicassoShareRules.CosmeticSkinKind ) return "dresser";
		if ( kind == PicassoShareRules.FinishKind ) return "paint";
		return "weapons";
	}

	static string Initials( string name )
	{
		var initials = "";
		var start = true;
		var text = name ?? "";
		for ( int i = 0; i < text.Length && initials.Length < 2; i++ )
		{
			var c = text[i];
			if ( char.IsLetterOrDigit( c ) && start ) initials += char.ToUpperInvariant( c );
			start = !char.IsLetterOrDigit( c );
		}
		return initials;
	}

	/// <summary>How long ago <paramref name="ticks"/> (UTC) was, in words.</summary>
	public static string Age( long ticks )
	{
		var minutes = (System.DateTime.UtcNow.Ticks - ticks) / 600000000L;
		if ( minutes < 1 ) return "just now";
		if ( minutes < 60 ) return minutes + "m ago";
		if ( minutes < 60 * 24 ) return minutes / 60 + "h ago";
		if ( minutes < 60 * 24 * 30 ) return minutes / (60 * 24) + "d ago";
		return minutes / (60 * 24 * 30) + "mo ago";
	}
}
