/// <summary>
/// One share as a Steam Workshop style tile in the Workshop window's grid: its picture (the item itself slowly turning
/// in 3D when the share has a model this game knows, <see cref="PicassoTurntable"/>; a pose's own picture; else its
/// kind's art and initials) with its kind and what it is for over it, then its title, the author with their avatar
/// (admins red, moderators green), its review stars with how many reviewed it, and how many players use it. A
/// featured tile (<c>featured</c>, the strip on top of Browse) is wider and adds the description. Your own shares say
/// "In review" until the server approves them; your favourites show a heart. Hover brightens the hairline; the
/// keyboard's place and the open share keep the corners. A click opens its page, a right-click its menu.
/// </summary>
public sealed class PicassoWorkshopCard : Sandbox.UI.Panel
{
	PicassoWorkshopPage _page;
	PicassoShare _share;

	/// <summary>The share it shows.</summary>
	public PicassoShare Share => _share;

	/// <param name="tag">What it is for, in words; "" for nothing.</param>
	/// <param name="picked">Whether its share page is open.</param>
	/// <param name="featured">A wide tile for the featured strip.</param>
	public PicassoWorkshopCard( PicassoWorkshopPage page, PicassoShare share, string tag, bool picked, bool featured )
	{
		_page = page;
		_share = share;
		AddClass( "ws-card" );
		SetClass( "featured", featured );
		SetClass( "picked", picked );
		SetClass( "unlisted", !share.IsListed() );
		var workshop = page.Workshop;
		var mine = share.Author == workshop.Me;

		var thumb = AddThumb( this, share, mine );
		AddTurntable( thumb, page.Turntable( share ) );
		AddStill( thumb, page.Stills, share );
		if ( share.Kind == PicassoShareRules.PoseKind )
		{
			// Its picture lives in the item: fetched for the cards on this page only
			SetPosePicture( thumb, workshop.ItemOf( share.Id ), share.Id );
			AddMountLogos( thumb, share );
		}
		if ( tag != "" ) PicassoText.Clip( thumb.AddChild( new Sandbox.UI.Label( tag ) ) ).AddClass( "card-tag" );
		// A skin's Script and Stickers chips, once its item is here (cards never fetch a skin's item themselves)
		if ( share.Kind == PicassoShareRules.SkinKind || share.Kind == PicassoShareRules.CosmeticSkinKind )
		{
			var item = workshop.Fetched( share.Id );
			if ( !string.IsNullOrEmpty( item ) ) AddSkinChips( thumb, workshop.Apply.SkinMarks( share.Id, item ) );
		}
		if ( workshop.Shelf.IsFavourite( share.Id ) )
		{
			var heart = PicassoIcons.Add( thumb, "workshop-heart-filled" );
			heart.AddClass( "card-favourite" );
			heart.Tooltip = "In your favourites";
		}

		var body = AddChild<Sandbox.UI.Panel>( "card-body" );
		PicassoText.Clip( body.AddChild( new Sandbox.UI.Label( share.Name ) ) ).AddClass( "card-name" );
		var by = body.AddChild<Sandbox.UI.Panel>( "card-by" );
		by.AddChild( new PicassoWorkshopAvatar( share.Author, share.AuthorName, "small" ) );
		PicassoWorkshopAvatar.AddName( by, share.Author, share.AuthorName, share.AuthorRole, "card-author" );
		if ( featured && share.Description != "" ) PicassoText.Clamp( body.AddChild( new Sandbox.UI.Label( share.Description ) ), 2, 20f ).AddClass( "card-description" );

		var meta = body.AddChild<Sandbox.UI.Panel>( "card-meta" );
		AddStars( meta, share );
		meta.AddChild<Sandbox.UI.Panel>( "card-spacer" );
		AddSpark( meta, page.Spark( share ) );
		AddUses( meta, share );

		foreach ( var corner in new string[] { "tl", "tr", "bl", "br" } ) AddChild<Sandbox.UI.Panel>( "corner " + corner );

		System.Action open = () => _page.Pick( _share );
		AddEventListener( "onclick", open );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		_page.ShowMenu( _share );
	}

	/// <summary>
	/// Five stars for <paramref name="share"/>'s review average (rounded to whole stars) and how many reviewed it, or a
	/// faint row with "No reviews"; the tooltip has the exact average.
	/// </summary>
	public static Sandbox.UI.Panel AddStars( Sandbox.UI.Panel parent, PicassoShare share )
	{
		var stars = parent.AddChild<Sandbox.UI.Panel>( "ws-stars" );
		var lit = share.Ratings > 0 ? (int)MathF.Round( share.Rating ) : 0;
		for ( int i = 0; i < 5; i++ ) PicassoIcons.Add( stars, i < lit ? "star-filled" : "star-outline" ).SetClass( "on", i < lit );
		stars.AddChild( new Sandbox.UI.Label( share.Ratings > 0 ? "(" + Count( share.Ratings ) + ")" : "No reviews" ) ).AddClass( "stars-count" );
		stars.Tooltip = share.Ratings == 0 ? "No reviews yet" : share.Rating.ToString( "0.0" ) + " stars from " + share.Ratings + (share.Ratings == 1 ? " review" : " reviews");
		return stars;
	}

	/// <summary>How many players use <paramref name="share"/> (Wear, Use, Keep a copy), with the users icon.</summary>
	public static Sandbox.UI.Panel AddUses( Sandbox.UI.Panel parent, PicassoShare share )
	{
		var uses = parent.AddChild<Sandbox.UI.Panel>( "ws-uses" );
		PicassoIcons.Add( uses, "workshop-users" );
		uses.AddChild( new Sandbox.UI.Label( Count( share.Uses ) ) ).AddClass( "uses-count" );
		uses.Tooltip = share.Uses == 1 ? "1 player uses it" : share.Uses + " players use it";
		return uses;
	}

	/// <summary>
	/// Your share's last 30 days of uses as a small gold sparkline (a 1px column per day, as high as its share of the
	/// busiest day; null for none: not yours, or no stats). Its tooltip has the total.
	/// </summary>
	public static void AddSpark( Sandbox.UI.Panel parent, int[] series )
	{
		if ( series is null || series.Length == 0 ) return;
		var spark = parent.AddChild<Sandbox.UI.Panel>( "ws-spark" );
		var most = 0;
		var sum = 0;
		foreach ( var n in series )
		{
			if ( n > most ) most = n;
			sum += n;
		}
		foreach ( var n in series )
		{
			var day = spark.AddChild<Sandbox.UI.Panel>( "spark-day" );
			day.Style.Height = Sandbox.UI.Length.Percent( most == 0 ? 0f : 100f * n / most );
		}
		if ( sum == 0 )
		{
			spark.Delete( true );
			return;
		}
		spark.Tooltip = sum + (sum == 1 ? " use" : " uses") + " in the last 30 days";
		spark.TooltipClass = "picasso-tooltip";
	}

	/// <summary>A count in few characters: 999, 1.2k, 12k, 1.2M.</summary>
	public static string Count( int count )
	{
		if ( count < 1000 ) return count.ToString();
		if ( count < 10000 ) return (count / 1000f).ToString( "0.#" ) + "k";
		if ( count < 1000000 ) return count / 1000 + "k";
		return (count / 1000000f).ToString( "0.#" ) + "M";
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
	/// <paramref name="share"/>'s made picture (a skin on its item) over the kind's art in <paramref name="thumb"/>, once it
	/// is kept or made; the art and initials step aside while it shows ("has-still").
	/// </summary>
	public static void AddStill( Sandbox.UI.Panel thumb, PicassoWorkshopStills stills, PicassoShare share )
	{
		if ( !stills.Makes( share ) ) return;
		// In the tile before it's filled: a picture kept on disk is put in place at once, and marks the tile ready
		var picture = thumb.AddChild<Sandbox.UI.Panel>( "card-still" );
		thumb.SetChildIndex( picture, 1 );
		thumb.AddClass( "has-still" );
		if ( stills.Show( picture, share ) ) return;
		picture.Delete( true );
		thumb.RemoveClass( "has-still" );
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
	/// What the author sees of their share's state: "Hidden until reviewed" (held after reports), "Unpublished", "In review" (waiting for the
	/// automated review, about 45 minutes, or for staff; a denied share stays "In review" for good, with no notice),
	/// "Live"; others see "". <paramref name="full"/> adds "usually within an hour" while it is pending.
	/// </summary>
	public static string StateOf( PicassoShare share, bool mine, bool full )
	{
		if ( !mine ) return "";
		if ( share.Held ) return "Hidden until reviewed";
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
		if ( kind == PicassoShareRules.PoseKind || kind == PicassoShareRules.AnimationKind ) return "poses";
		if ( kind == PicassoShareRules.OutfitKind || kind == PicassoShareRules.EyesKind ) return "customize";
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
