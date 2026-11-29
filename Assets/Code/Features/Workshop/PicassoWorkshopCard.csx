/// <summary>
/// One share as a roomy card in the Workshop window's grid: a picture area (the item itself slowly turning in 3D when
/// the share has a model this game knows, <see cref="PicassoTurntable"/>; else its kind's art, its kind and
/// initials), its name, the author (admins red, moderators green), then its score between ▲ and ▼ (your vote lit;
/// again takes it back, the other switches it; the score counts to its new value, <see cref="PicassoLiveNumber"/>).
/// Your own shares say "In review" until the server approves them. Hover brightens the hairline; the keyboard's place
/// and the open share keep the corners. A click opens its share page, a right-click its menu.
/// </summary>
public sealed class PicassoWorkshopCard : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoShare _share;
	Sandbox.UI.Panel _votes;

	/// <summary>The share it shows.</summary>
	public PicassoShare Share => _share;

	/// <param name="tag">What it is for, in words; "" for nothing.</param>
	/// <param name="picked">Whether its share page is open.</param>
	public PicassoWorkshopCard( PicassoWorkshopPage page, PicassoShare share, string tag, bool picked )
	{
		_page = page;
		_share = share;
		AddClass( "ws-card" );
		SetClass( "picked", picked );
		SetClass( "unlisted", !share.IsListed() );
		// A faint edge glow for the best-liked (the menu's mood stylesheet): cyan from a score of 10, gold from 25
		var score = share.Score();
		SetClass( "rarity-gold", score >= 25 );
		SetClass( "rarity-cyan", score >= 10 && score < 25 );
		var workshop = page.Workshop;
		var mine = share.Author == workshop.Me;

		var thumb = AddThumb( this, share, mine );
		AddTurntable( thumb, page.Turntable( share ) );
		if ( share.Kind == PicassoShareRules.PoseKind )
		{
			// Its picture lives in the item: fetched for the cards on this page only
			SetPosePicture( thumb, workshop.ItemOf( share.Id ), share.Id );
			AddMountLogos( thumb, share );
		}
		if ( tag != "" ) thumb.AddChild( new Sandbox.UI.Label( tag ) ).AddClass( "card-tag" );
		// A skin's Script and Stickers chips, once its item is here (cards never fetch a skin's item themselves)
		if ( share.Kind == PicassoShareRules.SkinKind || share.Kind == PicassoShareRules.CosmeticSkinKind )
		{
			var item = workshop.Fetched( share.Id );
			if ( !string.IsNullOrEmpty( item ) ) AddSkinChips( thumb, workshop.Apply.SkinMarks( share.Id, item ) );
		}

		var body = AddChild<Sandbox.UI.Panel>( "card-body" );
		var name = body.AddChild( new Sandbox.UI.Label( share.Name ) );
		name.AddClass( "card-name" );
		name.Tooltip = share.Name;
		var by = body.AddChild<Sandbox.UI.Panel>( "card-by" );
		by.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "small" ) );
		PicassoWorkshopAvatar.AddName( by, share.Author, share.AuthorName, share.AuthorRole, "card-author" );
		by.AddChild( new Sandbox.UI.Label( Age( share.Created ) ) ).AddClass( "card-age" );

		var meta = body.AddChild<Sandbox.UI.Panel>( "card-meta" );
		_votes = AddVotes( meta, workshop, share, "small", page.ScoreShown( share.Id, share.Score() ) );
		meta.AddChild<Sandbox.UI.Panel>( "card-spacer" );
		// The stars are hidden from the interface for now (owner, 2026-11-27); the rating data stays
		var rating = meta.AddChild<Sandbox.UI.Panel>( "card-rating hidden" );
		PicassoIcons.Add( rating, "star" ).SetClass( "on", share.Ratings > 0 );
		rating.AddChild( new Sandbox.UI.Label( share.Ratings > 0 ? share.Rating.ToString( "0.0" ) : "-" ) ).AddClass( "rating-average" );
		rating.AddChild( new Sandbox.UI.Label( "(" + share.Ratings + ")" ) ).AddClass( "rating-count" );
		rating.Tooltip = share.Ratings == 0 ? "No reviews yet" : share.Rating.ToString( "0.0" ) + " stars from " + share.Ratings + (share.Ratings == 1 ? " review" : " reviews");

		foreach ( var corner in new string[] { "tl", "tr", "bl", "br" } ) AddChild<Sandbox.UI.Panel>( "corner " + corner );

		System.Action open = () =>
		{
			// The vote buttons are the card's too: a vote doesn't open the share
			if ( _votes.HasHovered ) return;
			_page.Pick( _share );
		};
		AddEventListener( "onclick", open );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		_page.ShowMenu( _share );
	}

	/// <summary>
	/// Puts <paramref name="turntable"/> (the item turning in 3D; null for none) in <paramref name="thumb"/>, a picture
	/// area with <c>position: relative</c>: over the kind's art, under the labels; the art and initials step aside for it
	/// ("has-turntable").
	/// </summary>
	public static void AddTurntable( Sandbox.UI.Panel thumb, PicassoTurntable turntable )
	{
		if ( turntable is null ) return;
		thumb.AddChild( turntable );
		thumb.SetChildIndex( turntable, 1 );
		thumb.AddClass( "has-turntable" );
	}

	/// <summary>
	/// Chips on a skin's picture area <paramref name="thumb"/> for what it holds beyond a plain look
	/// (<see cref="PicassoWorkshopApply.SkinMarks"/>): "Script", "Stickers"; nothing for 0.
	/// </summary>
	public static void AddSkinChips( Sandbox.UI.Panel thumb, int marks )
	{
		if ( marks == 0 ) return;
		var row = thumb.AddChild<Sandbox.UI.Panel>( "card-chips" );
		if ( (marks & PicassoWorkshopApply.ScriptMark) != 0 ) Chip( row, "Script", "It runs a script while it's held" );
		if ( (marks & PicassoWorkshopApply.StickersMark) != 0 ) Chip( row, "Stickers", "It carries stickers" );
	}

	static void Chip( Sandbox.UI.Panel row, string text, string tip )
	{
		var chip = row.AddChild( new Sandbox.UI.Label( text ) );
		chip.AddClass( "card-chip" );
		chip.Tooltip = tip;
	}

	/// <summary>
	/// ▲ score ▼ for <paramref name="share"/> in <paramref name="parent"/> (size class "small" or "large"): your vote lit;
	/// the same again takes it back, the other switches it; off with the reason on your own or an unlisted share, and
	/// while the workshop is offline. The score counts from <paramref name="before"/> (the score shown before; the score
	/// itself for none) to its value.
	/// </summary>
	public static Sandbox.UI.Panel AddVotes( Sandbox.UI.Panel parent, PicassoWorkshopSystem workshop, PicassoShare share, string size, float before )
	{
		var votes = parent.AddChild<Sandbox.UI.Panel>( "ws-votes" );
		votes.AddClass( size );
		var vote = workshop.VoteOf( share.Id );
		var why = !workshop.Online ? workshop.OfflineReason : share.Author == workshop.Me ? "You can't vote on your own" : !share.IsListed() ? "Only a live share can be voted on" : "";
		var id = share.Id;
		System.Action voteUp = () => workshop.Vote( id, 1 );
		System.Action voteDown = () => workshop.Vote( id, -1 );
		var up = votes.AddChild( new PicassoIconButton( "vote-up", vote > 0 ? "Take your upvote back" : "Upvote", "", voteUp ) );
		up.Active = vote > 0;
		up.SetEnabled( why == "", why );
		var now = share.Score();
		var score = votes.AddChild( new PicassoLiveNumber( before ) );
		score.GlideTo( now );
		score.AddClass( "vote-score" );
		score.SetClass( "up", vote > 0 );
		score.SetClass( "down", vote < 0 );
		score.Tooltip = share.Ups + " up, " + share.Downs + " down";
		var down = votes.AddChild( new PicassoIconButton( "vote-down", vote < 0 ? "Take your downvote back" : "Downvote", "", voteDown ) );
		down.Active = vote < 0;
		down.SetEnabled( why == "", why );
		return votes;
	}

	/// <summary>
	/// Adds <paramref name="share"/>'s picture area to <paramref name="parent"/>: its kind's art, kind and initials, and
	/// for your own (<paramref name="mine"/>) whether it is live or in review (a denied share stays "In review").
	/// </summary>
	public static Sandbox.UI.Panel AddThumb( Sandbox.UI.Panel parent, PicassoShare share, bool mine )
	{
		var thumb = parent.AddChild<Sandbox.UI.Panel>( "card-thumb" );
		var art = thumb.AddChild<Sandbox.UI.Panel>( "card-art" );
		art.Style.SetBackgroundImage( PicassoIcons.Badge( BadgeOf( share.Kind ) ) );
		thumb.AddChild( new Sandbox.UI.Label( new PicassoShareRules().KindName( share.Kind, false ) ) ).AddClass( "card-kind" );
		thumb.AddChild( new Sandbox.UI.Label( Initials( share.Name ) ) ).AddClass( "card-initials" );
		var state = StateOf( share, mine, false );
		if ( state != "" ) thumb.AddChild( new Sandbox.UI.Label( state ) ).AddClass( "card-state" );
		return thumb;
	}

	/// <summary>
	/// What the author sees of their share's state: "Held after reports", "Unpublished", "In review" (waiting for the
	/// automated review, about 45 minutes, or for staff; a denied share stays "In review" for good, with no notice),
	/// "Live"; others see "". <paramref name="full"/> adds "usually within an hour" while it is pending.
	/// </summary>
	public static string StateOf( PicassoShare share, bool mine, bool full )
	{
		if ( !mine ) return "";
		if ( share.Held ) return "Held after reports";
		if ( share.Hidden ) return "Unpublished";
		var review = share.ReviewState ?? "";
		if ( review == "pending" && full ) return "In review, usually within an hour";
		if ( review != "" && review != "approved" ) return "In review";
		return "Live";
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

	/// <summary>A pose share's own picture on <paramref name="thumb"/> once its item is here (made once while shown, kept on <see cref="PicassoMenuSystem.PosePictures"/> until <see cref="ReleasePosePictures"/>).</summary>
	public static void SetPosePicture( Sandbox.UI.Panel thumb, string item, string id )
	{
		var system = PicassoMenuSystem.Current();
		if ( system is null ) return;
		var posePictures = system.PosePictures;
		if ( !posePictures.ContainsKey( id ) )
		{
			if ( item is null ) return;
			var pose = PicassoWorkshopContents.ReadPose( item );
			Texture texture = null;
			if ( pose is not null && pose.Picture is not null && pose.Picture.Length <= PicassoPoseLimits.MostPicture )
			{
				var bitmap = Bitmap.CreateFromBytes( pose.Picture );
				if ( bitmap is not null )
				{
					if ( bitmap.Width == PicassoPoseLimits.PictureWidth && bitmap.Height == PicassoPoseLimits.PictureHeight ) texture = bitmap.ToTexture( false );
					// The texture holds its own copy: the decoded pixels go at once
					bitmap.Dispose();
				}
			}
			posePictures[id] = texture;
		}
		var picture = posePictures[id];
		if ( picture is null ) return;
		var art = thumb.AddChild<Sandbox.UI.Panel>( "card-pose" );
		art.Style.SetBackgroundImage( picture );
	}

	/// <summary>
	/// Frees the pose pictures of shares not in <paramref name="keep"/> (null: all). Call once the panels that showed
	/// them are deleted: a card made again later makes its picture again.
	/// </summary>
	public static void ReleasePosePictures( HashSet<string> keep )
	{
		var system = PicassoMenuSystem.Current();
		if ( system is null || system.PosePictures.Count == 0 ) return;
		var pictures = system.PosePictures;
		var gone = new List<string>();
		foreach ( var held in pictures.Keys )
			if ( keep is null || !keep.Contains( held ) ) gone.Add( held );
		for ( int i = 0; i < gone.Count; i++ )
		{
			var texture = pictures[gone[i]];
			if ( texture is not null && texture.IsValid() ) texture.Dispose();
			pictures.Remove( gone[i] );
		}
	}

	/// <summary>
	/// The logos of the mounted games a pose share needs (its listing's Items), each named in its tooltip; games not
	/// mounted here are marked, with "You need these games mounted to use this pose".
	/// </summary>
	public static void AddMountLogos( Sandbox.UI.Panel parent, PicassoShare share )
	{
		var items = share.Items ?? "";
		if ( items == "" ) return;
		var row = parent.AddChild<Sandbox.UI.Panel>( "card-mounts" );
		var missing = false;
		foreach ( var ident in items.Split( '|' ) )
		{
			if ( !PicassoPoseLimits.IsIdent( ident ) ) continue;
			var mounted = PicassoPoseMounts.IsMounted( ident );
			missing = missing || !mounted;
			var logo = row.AddChild<Sandbox.UI.Panel>( "card-mount" );
			var picture = PicassoModelsMounts.LogoOf( ident );
			if ( picture != "" ) logo.Style.SetBackgroundImage( picture );
			else logo.AddChild( new Sandbox.UI.Label( PicassoPoseMounts.Title( ident ) ) );
			logo.SetClass( "missing", !mounted );
			logo.Tooltip = PicassoPoseMounts.Title( ident ) + (mounted ? "" : ": not mounted");
		}
		if ( missing ) row.Tooltip = "You need these games mounted to use this pose";
	}

	static string BadgeOf( string kind )
	{
		if ( kind == PicassoShareRules.PoseKind ) return "poses";
		if ( kind == PicassoShareRules.OutfitKind ) return "customize";
		if ( kind == PicassoShareRules.EffectKind ) return "effects";
		if ( kind == PicassoShareRules.WeaponEffectKind ) return "effects";
		if ( kind == PicassoShareRules.CosmeticSkinKind ) return "dresser";
		if ( kind == PicassoShareRules.FinishKind || kind == PicassoShareRules.StickerKind ) return "paint";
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
