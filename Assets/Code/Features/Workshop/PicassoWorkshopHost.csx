/// <summary>
/// The host's side of the workshop, owned by <see cref="PicassoWorkshopSystem"/>, and the workshop's only authority.
/// Nothing a player sends is trusted: the author is <c>Rpc.Caller</c>'s Steam id, and the id, time, fingerprint,
/// search metadata, votes and reports are the host's own. It answers what players ask through
/// <see cref="PicassoWorkshopNet"/>:
/// - publishing: the policy's say, sizes (item and whole record), tidy names with no profanity, no duplicate (by
///   fingerprint), the per-player caps;
/// - the listing (published shares to everyone, 50 at a time, no items), then the asker's own unlisted shares and votes;
/// - an item, fetched on demand (an unlisted one only by its author; none that the policy blocks);
/// - the author's changes: edit the name and description (the first edit of a share held after reports clears them),
///   unpublish, publish again, delete;
/// - votes (<see cref="PicassoShareTally"/>), and reports through <see cref="Moderation"/>.
/// Every change, vote and ask is rate limited per player. Authors' names follow their Steam names: refreshed whenever
/// they are on the server, and on publishing.
/// </summary>
public sealed class PicassoWorkshopHost
{
	// A listing is sent this many shares at a time
	const int SentAtOnce = 50;
	// Connected players' names are looked at this often
	const double NamesSeconds = 10.0;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoShareProfanity _profanity = new PicassoShareProfanity();
	PicassoLinks _links;
	PicassoWorkshopContents _contents = new PicassoWorkshopContents();
	PicassoShareLimiter _votes;
	PicassoShareLimiter _asks;
	PicassoShareLimiter _changes;
	Dictionary<string, string> _names = new Dictionary<string, string>();
	double _namesAt = -1;
	int _policyVersion;

	public PicassoWorkshopHost()
	{
		_votes = _rules.VoteLimiter();
		_asks = _rules.AskLimiter();
		_changes = _rules.ChangeLimiter();
		Library = new PicassoWorkshopLibrary();
		Moderation = new PicassoWorkshopModeration( Library );
	}

	public PicassoWorkshopLibrary Library { get; private set; }
	public PicassoWorkshopModeration Moderation { get; private set; }

	/// <summary>The workshop's one link check (the host's, the listing's and the page's), made on first use.</summary>
	public PicassoLinks Links
	{
		get
		{
			if ( _links is null ) _links = new PicassoLinks( new PicassoLinkWords() );
			return _links;
		}
	}

	/// <summary>The server's rules (the server-rules feature sets its own); allows everything by default.</summary>
	public PicassoWorkshopPolicy Policy { get; set; } = new PicassoWorkshopPolicy();

	/// <summary>Each frame on the host: the library's upkeep, held shares, authors' names, a change of the server's rules.</summary>
	public void Tick( PicassoWorkshopNet net, double now )
	{
		Library.Tick( now );
		if ( net is null || !net.IsValid() || !Library.Loaded ) return;
		Moderation.Tick( net, Policy, now );
		if ( _namesAt < 0 || now - _namesAt >= NamesSeconds )
		{
			_namesAt = now;
			RefreshNames( net );
			var version = Policy.Version();
			if ( version != _policyVersion )
			{
				_policyVersion = version;
				Recheck( net );
			}
		}
	}

	/// <summary><paramref name="caller"/> publishes <paramref name="json"/> (a <see cref="PicassoShare"/> with its item).</summary>
	public void Publish( PicassoWorkshopNet net, string json, Connection caller )
	{
		if ( caller is null ) return;
		var author = caller.SteamId.ToString();
		if ( !_changes.Allows( author, RealTime.Now ) )
		{
			net.Answered( author, "You're changing too fast: wait a few seconds." );
			return;
		}
		var refusal = Policy.Refusal( "publish", caller );
		if ( refusal == "" && (json is null || json.Length > _rules.MostMessage) ) refusal = "It's too big to publish.";
		if ( refusal != "" )
		{
			net.Answered( author, refusal );
			return;
		}

		var share = ReadShare( json );
		if ( share is null )
		{
			net.Answered( author, "That couldn't be read." );
			return;
		}

		// Kept to the rules here: anyone can send anything
		share.Name = _rules.Name( share.Name );
		share.Description = _rules.Description( share.Description );
		share.Model = share.Kind == PicassoShareRules.OutfitKind || share.Kind == PicassoShareRules.PoseKind || share.Kind == PicassoShareRules.AnimationKind ? _rules.Tidy( share.Model, 256 ) : "";
		share.Target = _rules.HasTarget( share.Kind ) ? _rules.Tidy( share.Target, 256 ) : "";
		share.Part = _rules.IsEffect( share.Kind ) ? _rules.Tidy( share.Part, 16 ) : "";
		share.Item = share.Item ?? "";
		refusal = Clean( share.Name, share.Description );
		// No address in anything it holds or names, so a share never points another player's game at the web
		if ( refusal == "" && (Links.FlagsItem( share.Kind == PicassoShareRules.PoseKind ? PicassoWorkshopContents.LinkText( share.Item ) : share.Item ) || Links.FlagsCode( share.Model.Replace( "mount://", "" ) ) || Links.FlagsCode( share.Target ) || Links.FlagsCode( share.Part )) ) refusal = PicassoLinks.Message;
		if ( refusal == "" ) refusal = _rules.Refusal( share );
		if ( refusal == "" && share.Kind == PicassoShareRules.PoseKind && PicassoWorkshopContents.ReadPose( share.Item ) is null ) refusal = "That pose can't be read, or it breaks the pose limits.";
		if ( refusal == "" && share.Kind == PicassoShareRules.StickerKind && PicassoWorkshopStickers.Read( share.Item ) is null ) refusal = "That sticker's code can't be read.";
		if ( refusal == "" && share.Kind == PicassoShareRules.AnimationKind && Library.Ready ) refusal = _rules.AnimationCapRefusal( Library.Shares, author );
		if ( refusal == "" && !Library.Ready ) refusal = "The workshop is still getting ready: try again in a few seconds.";
		if ( refusal != "" )
		{
			net.Answered( author, refusal );
			return;
		}

		var printable = _contents.Printable( share );
		if ( printable is null )
		{
			net.Answered( author, "That couldn't be read." );
			return;
		}
		share.Fingerprint = PicassoFingerprint.Of( printable );
		share.Author = author;
		if ( Policy.ShareBlocked( share.Kind, share.Fingerprint, author ) )
		{
			net.Answered( author, "That can't be published on this server." );
			return;
		}

		// No duplicates whoever made them, listed or not; no two near-identical names of one author on one target.
		// There is no cap per player: only the publishing rate (Policy.PublishRefusal) and the server's most.
		foreach ( var kept in Library.Shares )
		{
			if ( _rules.IsDuplicate( kept, share ) )
			{
				net.Answered( author, kept.Author == author ? "You have it already as “" + kept.Name + "”: find it in Mine." : Duplicate( kept ) );
				return;
			}
			if ( _rules.IsSameName( kept, share, author ) )
			{
				net.Answered( author, "You have one called “" + kept.Name + "” for this already: pick another name." );
				return;
			}
		}

		share.Id = System.Guid.NewGuid().ToString( "N" );
		share.AuthorName = Shown( caller.DisplayName );
		share.Created = System.DateTime.UtcNow.Ticks;
		share.Hidden = false;
		share.Held = false;
		share.HeldSeconds = 0;
		share.ReportsCleared = false;
		share.Ups = 0;
		share.Downs = 0;
		share.Trend = 0;
		share.Reported = 0;
		_contents.Describe( share );
		var size = Json.Serialize( share ).Length;
		if ( size > _rules.MostRecord )
		{
			net.Answered( author, "It's too big to keep (" + size / 1024 + " KB with its details, at most " + _rules.MostRecord / 1024 + " KB)." );
			return;
		}
		refusal = Policy.PublishRefusal( caller );
		if ( refusal != "" )
		{
			net.Answered( author, refusal );
			return;
		}

		Library.Add( share, Policy.MostShares() );
		Rename( net, author, share.AuthorName );
		Announce( net, share );
		net.Answered( author, "Published “" + share.Name + "”." );
	}

	/// <summary>
	/// <paramref name="caller"/> asked for the listing: everyone hears the published shares again (each keeps what it
	/// didn't have and takes the rest as news), then the caller hears their own unlisted ones and their votes.
	/// </summary>
	public void SendList( PicassoWorkshopNet net, Connection caller )
	{
		if ( caller is null ) return;
		var asker = caller.SteamId.ToString();
		if ( !_asks.Allows( asker, RealTime.Now ) ) return;
		if ( Policy.Refusal( "items", caller ) != "" ) return;

		var now = System.DateTime.UtcNow.Ticks;
		var listing = new PicassoShareList();
		var own = new PicassoShareList();
		foreach ( var share in Library.Shares )
		{
			Library.Tally.Count( share, now );
			if ( Blocked( share ) ) continue;
			if ( !share.IsListed() )
			{
				if ( share.Author == asker ) own.Shares.Add( share.Listing( true ) );
				continue;
			}

			listing.Shares.Add( share.Listing( false ) );
			if ( listing.Shares.Count < SentAtOnce ) continue;
			net.Listed( Json.Serialize( listing ) );
			listing = new PicassoShareList();
		}
		if ( listing.Shares.Count > 0 ) net.Listed( Json.Serialize( listing ) );
		// Only the asker hears their own unlisted shares and votes
		if ( own.Shares.Count > 0 ) net.OwnListed( asker, Json.Serialize( own ) );
		using ( Rpc.FilterInclude( caller ) ) net.Votes( asker, string.Join( ",", Library.Tally.VotedBy( asker, 1 ) ), string.Join( ",", Library.Tally.VotedBy( asker, -1 ) ) );
	}

	/// <summary><paramref name="caller"/> asked for share <paramref name="id"/>'s item ("" when they may not have it).</summary>
	public void SendItem( PicassoWorkshopNet net, string id, Connection caller )
	{
		if ( caller is null ) return;
		var asker = caller.SteamId.ToString();
		if ( !_asks.Allows( asker, RealTime.Now ) )
		{
			net.Answered( asker, "You're asking too fast: wait a few seconds." );
			using ( Rpc.FilterInclude( caller ) ) net.Sent( id, "" );
			return;
		}

		var share = Library.Find( id );
		var allowed = share is not null && (share.IsListed() || share.Author == asker) && !Blocked( share ) && Policy.Refusal( "items", caller ) == "";
		// An item goes only to whoever asked for it
		using ( Rpc.FilterInclude( caller ) ) net.Sent( id, allowed ? share.Item : "" );
	}

	/// <summary><paramref name="caller"/> renames and redescribes their share <paramref name="id"/>; the first edit of a held share clears its reports.</summary>
	public void Edit( PicassoWorkshopNet net, string id, string name, string description, Connection caller )
	{
		var share = Own( net, id, caller );
		if ( share is null ) return;
		var cleanName = _rules.Name( name );
		var cleanDescription = _rules.Description( description );
		var refusal = Clean( cleanName, cleanDescription );
		if ( refusal != "" )
		{
			net.Answered( share.Author, refusal );
			return;
		}
		foreach ( var kept in Library.Shares )
		{
			if ( kept.Id == share.Id || kept.Author != share.Author || kept.Kind != share.Kind || kept.Model != share.Model || kept.Target != share.Target ) continue;
			if ( _rules.NameKey( kept.Name ) != _rules.NameKey( cleanName ) ) continue;
			net.Answered( share.Author, "You have one called “" + kept.Name + "” for this already: pick another name." );
			return;
		}

		share.Name = cleanName;
		share.Description = cleanDescription;
		_contents.Describe( share );
		var cleared = share.Held && !share.ReportsCleared;
		if ( cleared )
		{
			Library.Tally.ClearReports( share );
			share.Held = false;
			share.HeldSeconds = 0;
			share.ReportsCleared = true;
		}
		Library.Save();
		Announce( net, share );
		net.Answered( share.Author, cleared ? "Saved “" + share.Name + "”: its reports are cleared and it is listed again." : "Saved “" + share.Name + "”." );
	}

	/// <summary><paramref name="caller"/> unpublishes their share <paramref name="id"/>: hidden from everyone else, kept.</summary>
	public void Unpublish( PicassoWorkshopNet net, string id, Connection caller )
	{
		var share = Own( net, id, caller );
		if ( share is null || share.Hidden ) return;

		share.Hidden = true;
		Library.Save();
		Announce( net, share );
		net.Answered( share.Author, "Unpublished “" + share.Name + "”: only you see it now, in Mine." );
	}

	/// <summary><paramref name="caller"/> publishes their unpublished share <paramref name="id"/> again.</summary>
	public void Republish( PicassoWorkshopNet net, string id, Connection caller )
	{
		var share = Own( net, id, caller );
		if ( share is null || !share.Hidden ) return;

		foreach ( var kept in Library.Shares )
		{
			if ( !kept.IsListed() || !_rules.IsDuplicate( kept, share ) ) continue;
			net.Answered( share.Author, Duplicate( kept ) );
			return;
		}

		var capped = share.Kind == PicassoShareRules.AnimationKind ? _rules.AnimationCapRefusal( Library.Shares, share.Author ) : "";
		if ( capped != "" )
		{
			net.Answered( share.Author, capped );
			return;
		}
		share.Hidden = false;
		Library.Save();
		Announce( net, share );
		net.Answered( share.Author, share.Held ? "“" + share.Name + "” is published, but stays hidden after reports until you edit it." : "Published “" + share.Name + "” again." );
	}

	/// <summary><paramref name="caller"/> deletes their share <paramref name="id"/> for good, votes and reports too.</summary>
	public void Delete( PicassoWorkshopNet net, string id, Connection caller )
	{
		var share = Own( net, id, caller );
		if ( share is null ) return;

		Library.Remove( id );
		net.Removed( id );
		net.Answered( share.Author, "Deleted “" + share.Name + "” for good." );
	}

	/// <summary>
	/// <paramref name="caller"/> votes share <paramref name="id"/> up (1) or down (-1); the same vote again, or 0, takes
	/// theirs back. Votes on one's own share, or one not listed, count for nothing.
	/// </summary>
	public void Vote( PicassoWorkshopNet net, string id, int vote, Connection caller )
	{
		if ( caller is null ) return;
		var voter = caller.SteamId.ToString();
		if ( !_votes.Allows( voter, RealTime.Now ) )
		{
			net.Answered( voter, "You're voting too fast: wait a few seconds." );
			return;
		}
		var refusal = Policy.Refusal( "vote", caller );
		if ( refusal != "" )
		{
			net.Answered( voter, refusal );
			return;
		}

		var share = Library.Find( id );
		if ( share is null || !share.IsListed() || Blocked( share ) ) return;
		if ( share.Author == voter )
		{
			net.Answered( voter, "You can't vote on your own." );
			return;
		}
		if ( !Library.Tally.Cast( share, voter, vote, System.DateTime.UtcNow.Ticks ) ) return;

		Library.SaveSoon( RealTime.Now );
		net.Scored( id, share.Ups, share.Downs, voter, Library.Tally.VoteOf( id, voter ) );
	}

	/// <summary>
	/// <paramref name="caller"/> used share <paramref name="id"/> (Wear, Use, Keep a copy): counted once per player, never
	/// on their own or an unlisted share; everyone hears the new count.
	/// </summary>
	public void Use( PicassoWorkshopNet net, string id, Connection caller )
	{
		if ( caller is null ) return;
		var user = caller.SteamId.ToString();
		if ( !_votes.Allows( user, RealTime.Now ) || Policy.Refusal( "vote", caller ) != "" ) return;
		var share = Library.Find( id );
		if ( share is null || !share.IsListed() || Blocked( share ) ) return;
		if ( !Library.Tally.Use( share, user, System.DateTime.UtcNow.Ticks ) ) return;
		Library.SaveSoon( RealTime.Now );
		net.Used( id, share.Uses );
	}

	/// <summary>
	/// Tells everyone about <paramref name="share"/> as it is now: listed, everyone hears it; not listed, everyone else
	/// drops it and its author hears it marked (unpublished, or held after reports).
	/// </summary>
	public static void Announce( PicassoWorkshopNet net, PicassoShare share )
	{
		if ( net is null || !net.IsValid() ) return;
		var one = new PicassoShareList();
		// Report counts go only to the author, in their own listing
		one.Shares.Add( share.Listing( !share.IsListed() ) );
		if ( share.IsListed() )
		{
			net.Listed( Json.Serialize( one ) );
			return;
		}
		net.Unlisted( share.Id );
		net.OwnListed( share.Author, Json.Serialize( one ) );
	}

	bool Blocked( PicassoShare share ) => Policy.ShareBlocked( share.Kind, share.Fingerprint, share.Author );

	// Why a name or description can't be used; "" when it can
	string Clean( string name, string description )
	{
		if ( _profanity.Finds( name ) || _profanity.Finds( description ) ) return "That name or description isn't allowed here: keep it clean.";
		if ( Links.Flags( name ) || Links.Flags( description ) ) return PicassoLinks.Message;
		return "";
	}

	// A Steam name as others see it here: tidy, and "Player" when it holds an address (as the cloud workshop shows it)
	string Shown( string displayName )
	{
		var name = _rules.Tidy( displayName, 32 );
		return Links.Flags( name ) ? "Player" : name;
	}

	// Share id when the caller is its author and isn't changing too fast; else null, and the caller is told why
	PicassoShare Own( PicassoWorkshopNet net, string id, Connection caller )
	{
		if ( caller is null ) return null;
		var author = caller.SteamId.ToString();
		if ( !_changes.Allows( author, RealTime.Now ) )
		{
			net.Answered( author, "You're changing too fast: wait a few seconds." );
			return null;
		}

		var share = Library.Find( id );
		if ( share is null ) return null;
		if ( share.Author == author ) return share;
		net.Answered( author, "Only its author can change that." );
		return null;
	}

	// Connected players' names: an author whose Steam name changed has it on every share, and everyone hears
	void RefreshNames( PicassoWorkshopNet net )
	{
		foreach ( var connection in Connection.All )
		{
			var id = connection.SteamId.ToString();
			var name = Shown( connection.DisplayName );
			if ( _names.ContainsKey( id ) && _names[id] == name ) continue;
			_names[id] = name;
			Rename( net, id, name );
		}
	}

	void Rename( PicassoWorkshopNet net, string author, string name )
	{
		_names[author] = name;
		var renamed = false;
		foreach ( var share in Library.Shares )
		{
			if ( share.Author != author || share.AuthorName == name ) continue;
			share.AuthorName = name;
			renamed = true;
			if ( !Blocked( share ) ) Announce( net, share );
		}
		if ( renamed ) Library.SaveSoon( RealTime.Now );
	}

	// The server's rules changed: shares they block now leave everyone's listing, the rest are told again
	void Recheck( PicassoWorkshopNet net )
	{
		var listing = new PicassoShareList();
		foreach ( var share in Library.Shares )
		{
			if ( Blocked( share ) )
			{
				net.Unlisted( share.Id );
				continue;
			}
			if ( !share.IsListed() ) continue;
			listing.Shares.Add( share.Listing( false ) );
			if ( listing.Shares.Count < SentAtOnce ) continue;
			net.Listed( Json.Serialize( listing ) );
			listing = new PicassoShareList();
		}
		if ( listing.Shares.Count > 0 ) net.Listed( Json.Serialize( listing ) );
	}

	static string Duplicate( PicassoShare kept ) => "Already in the workshop as “" + kept.Name + "” by " + (kept.AuthorName == "" ? "someone" : kept.AuthorName) + ".";

	// Scripts can't declare generic methods, so one reader per shape of JSON
	static PicassoShare ReadShare( string json )
	{
		try
		{
			return Json.Deserialize<PicassoShare>( json );
		}
		catch ( Exception e )
		{
			Log.Info( $"Picasso workshop: a publish couldn't be read ({json.Length} characters): {e.Message}" );
			return null;
		}
	}
}
