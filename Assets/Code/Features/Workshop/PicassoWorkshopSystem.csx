/// <summary>
/// The workshop: outfits, effects, weapon and cosmetic skins, weapon effects and finishes players publish.
/// - Where shares are kept is a <see cref="PicassoWorkshopStore"/>: the cloud workshop every server shares
///   (<see cref="PicassoWorkshopCloud"/>, at the server's cloud URL, <see cref="PicassoWorkshopPolicy.CloudUrl"/>), or,
///   with no cloud URL, the host-kept workshop (<see cref="PicassoWorkshopServerStore"/> asking <see cref="Host"/>
///   through <see cref="PicassoWorkshopNet"/>). Either answers through the <c>Heard…</c> methods below, so pages work
///   against both the same way.
/// - A player keeps the listing (no items), newest first, their own unlisted shares and votes, and the search words it
///   holds (<see cref="Vocabulary"/>) once something wants it (<see cref="WantListing"/>: the Workshop page, a search,
///   the server's workshop-effects rule); a player who never opens the Workshop asks for none of it. Items are fetched
///   only when needed and kept while shown plus a few recent ones (<see cref="SweepItems"/>). Nothing is sent but when a
///   player asks: no traffic per frame.
/// - The server's rules (Features/Admin) set <see cref="Policy"/>; in the cloud they also hide here what this server
///   blocks, and refuse here what it doesn't allow.
/// - <see cref="Apply"/> is the line to weapons and skins.
/// </summary>
public sealed class PicassoWorkshopSystem : GameObjectSystem
{
	/// <summary>The cloud workshop every server uses unless its host sets another URL (or none, for the host-kept one).</summary>
	public const string DefaultCloudUrl = "https://api.chomnr.com/sbox/picasso";

	const float LoadingSeconds = 5f;
	const int ReviewTextMost = 300;
	// Fetched items kept beyond those in use: the cards of a page and of the one before it
	const int ItemsKept = 48;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoCloudCodec _codec = new PicassoCloudCodec();
	PicassoWorkshopStore _store;
	string _storeUrl = "-";
	int _policyVersion = -1;
	int _vocabularyVersion = -1;
	PicassoCloudLink _testLink;

	// What this player has heard: the listing, newest first, and by id; the items fetched; your votes
	List<PicassoShare> _listed = new List<PicassoShare>();
	Dictionary<string, PicassoShare> _byId = new Dictionary<string, PicassoShare>();
	Dictionary<string, string> _items = new Dictionary<string, string>();
	List<string> _asking = new List<string>();
	Dictionary<string, int> _votes = new Dictionary<string, int>();
	// Whether anything wanted the listing yet (it is asked for only then)
	bool _wanted;
	// When each item was last read (a count of reads), and the items read since the last sweep
	Dictionary<string, int> _itemRead = new Dictionary<string, int>();
	HashSet<string> _itemsInUse = new HashSet<string>();
	int _itemReads;
	// What each outfit added from the workshop replaced, to put back on Remove
	Dictionary<string, PicassoOutfit> _before = new Dictionary<string, PicassoOutfit>();

	public PicassoWorkshopSystem( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across, and the editor scene's
		// would then fail every frame
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Frame, "PicassoWorkshop" );
	}

	public PicassoShareRules Rules => _rules;

	/// <summary>The host-kept workshop's authority (idle anywhere else, and while the cloud is in use).</summary>
	public PicassoWorkshopHost Host { get; private set; } = new PicassoWorkshopHost();

	/// <summary>The line to weapons and skins.</summary>
	public PicassoWorkshopApply Apply { get; private set; } = new PicassoWorkshopApply();

	/// <summary>The line to Animations (it sets the hooks when it starts).</summary>
	public PicassoWorkshopAnimationHooks AnimationHooks { get; private set; } = new PicassoWorkshopAnimationHooks();

	// Pictures of other features' shares: their owners' hooks by kind (see PicassoWorkshopStillHooks)
	Dictionary<string, PicassoWorkshopStillHooks> _stillHooks = new Dictionary<string, PicassoWorkshopStillHooks>();

	/// <summary>A feature gives the Workshop real pictures of its kind's shares (the last registered for a kind wins).</summary>
	public void RegisterStill( PicassoWorkshopStillHooks hooks )
	{
		if ( hooks is null || string.IsNullOrEmpty( hooks.Kind ) ) return;
		_stillHooks[hooks.Kind] = hooks;
	}

	/// <summary>The hooks that draw <paramref name="kind"/>'s pictures, or null.</summary>
	public PicassoWorkshopStillHooks StillHooks( string kind ) => kind is not null && _stillHooks.ContainsKey( kind ) ? _stillHooks[kind] : null;

	List<string> _noWords = new List<string>();

	/// <summary>The words cloud workshop staff allowed (folded), from whoami; empty off the cloud and until it answers.</summary>
	public List<string> CloudAllow => Cloud is not null ? Cloud.Allow : _noWords;

	/// <summary>Goes up each time the cloud brings the allowed words (holders of a word check call <c>Allow</c> again).</summary>
	public int CloudAllowVersion => Cloud is not null ? Cloud.AllowVersion : 0;

	/// <summary>A courtesy word check that lets the words staff allowed through, as the server does.</summary>
	public PicassoProfanity NewProfanity()
	{
		var profanity = new PicassoProfanity( new PicassoProfanityWords() );
		profanity.Allow( CloudAllow );
		return profanity;
	}

	const string ShelfPath = "picasso/workshop-mine.txt";
	PicassoShareShelf _shelf;

	/// <summary>Your favourites and what you used (<c>picasso/workshop-mine.txt</c>, read on first use).</summary>
	public PicassoShareShelf Shelf
	{
		get
		{
			if ( _shelf is not null ) return _shelf;
			_shelf = new PicassoShareShelf();
			try
			{
				if ( FileSystem.Data.FileExists( ShelfPath ) ) _shelf.Read( FileSystem.Data.ReadAllText( ShelfPath ) );
			}
			catch ( System.Exception e )
			{
				Log.Warning( "Picasso workshop: couldn't read " + ShelfPath + ": " + e.Message );
			}
			return _shelf;
		}
	}

	/// <summary>Marks or unmarks share <paramref name="id"/> as a favourite (kept at once); true when it is one now.</summary>
	// Creator stats: the last answer per range and item ("30|id"), and the ones on their way
	Dictionary<string, PicassoCreatorStats> _stats = new Dictionary<string, PicassoCreatorStats>();
	HashSet<string> _statsAsking = new HashSet<string>();

	/// <summary>Whether this workshop keeps creator stats (the cloud workshop, a server that counts them).</summary>
	public bool HasCreatorStats => Cloud is not null && Cloud.CanStats;

	/// <summary>
	/// Your creator stats over <paramref name="days"/> for share <paramref name="id"/> ("" for all), as last heard;
	/// null while they're asked for (once). A failed ask answers stats with <c>Ok</c> false and an error.
	/// </summary>
	public PicassoCreatorStats CreatorStats( int days, string id )
	{
		var key = days + "|" + (id ?? "");
		if ( _stats.ContainsKey( key ) ) return _stats[key];
		if ( _statsAsking.Contains( key ) || !HasCreatorStats ) return null;
		_statsAsking.Add( key );
		System.Action<PicassoCreatorStats> heard = stats =>
		{
			_statsAsking.Remove( key );
			if ( stats is null )
			{
				stats = new PicassoCreatorStats();
				stats.Error = "Couldn't load your stats: try again in a moment.";
			}
			else if ( !stats.Ok && stats.Error == "" ) stats.Error = "The workshop didn't send your stats.";
			_stats[key] = stats;
			Version++;
		};
		Cloud.AskStats( days, id ?? "", heard );
		return null;
	}

	/// <summary>Whether those stats are on their way.</summary>
	public bool CreatorStatsAsking( int days, string id ) => _statsAsking.Contains( days + "|" + (id ?? "") );

	/// <summary>Forgets the stats heard, so they're asked for again (Refresh).</summary>
	public void ForgetCreatorStats()
	{
		_stats.Clear();
		Version++;
	}

	public bool ToggleFavourite( string id )
	{
		var on = Shelf.ToggleFavourite( id );
		SaveShelf();
		// Counted for its creator (never your own: the server refuses those)
		var share = Share( id );
		if ( _store is not null && (share is null || share.Author != Me) ) _store.Fav( id, on );
		Version++;
		return on;
	}

	/// <summary>
	/// You used share <paramref name="id"/> (Wear, Use, Keep a copy): it goes first in your Used list, and the workshop
	/// counts you once among its users (never on your own share).
	/// </summary>
	public void Used( string id )
	{
		Shelf.NoteUsed( id );
		SaveShelf();
		var share = Share( id );
		if ( share is not null && share.Author != Me && share.IsListed() && Online ) _store?.Use( id );
		Version++;
	}

	/// <summary>Takes share <paramref name="id"/> off your favourites and Used (it left the workshop).</summary>
	public void ForgetShelved( string id )
	{
		Shelf.Forget( id );
		SaveShelf();
		Version++;
	}

	void SaveShelf()
	{
		try
		{
			FileSystem.Data.CreateDirectory( "picasso" );
			FileSystem.Data.WriteAllText( ShelfPath, _shelf.Write() );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso workshop: couldn't write " + ShelfPath + ": " + e.Message );
		}
	}

	/// <summary>The server's rules as the workshop asks them (the server-rules feature sets its own).</summary>
	public PicassoWorkshopPolicy Policy
	{
		get => Host.Policy;
		set => Host.Policy = value ?? new PicassoWorkshopPolicy();
	}

	/// <summary>Goes up whenever the listing, a score, a vote, a fetched item, reviews or the answer changes.</summary>
	public int Version { get; private set; }

	/// <summary>Goes up only when the listing itself changes (not answers or votes): lists rebuild their search words on it.</summary>
	public int ListingVersion { get; private set; }

	/// <summary>The last thing to tell you (the workshop's answer, or what came of an action); empty for none.</summary>
	public string Answer { get; private set; } = "";

	/// <summary>Goes up with every answer, the same words again too (pages toast each one).</summary>
	public int Answers { get; private set; }

	/// <summary>With the last answer: the share a refused publish would duplicate ("" for none), to offer opening it.</summary>
	public string AnswerShare { get; private set; } = "";

	/// <summary>With the last answer: seconds until a full window lets you again (0 for none).</summary>
	public int AnswerWait { get; private set; }

	/// <summary>Whether publishing is paused for your account (the cloud said so; the answer says until when and why).</summary>
	public bool PublishPaused { get; private set; }

	/// <summary>Your Steam id, as text: what your shares carry as their author and your votes are kept by.</summary>
	public string Me => Connection.Local is not null ? Connection.Local.SteamId.ToString() : "";

	/// <summary>Your name as the workshop shows it.</summary>
	public string MyName => Connection.Local is not null ? _rules.Tidy( Connection.Local.DisplayName, 32 ) : "";

	bool IsHost => !Networking.IsActive || Networking.IsHost;

	/// <summary>The cloud workshop in use, or null (the host-kept one).</summary>
	public PicassoWorkshopCloud Cloud => _store as PicassoWorkshopCloud;

	/// <summary>Whether the cloud workshop is in use (else the host-kept one).</summary>
	public bool IsCloud => Cloud is not null;

	string _chipUrl;
	string _chip = "";

	/// <summary>
	/// What the Workshop and Moderation windows' title bars say about the workshop in use: "" for the official one (and
	/// before any is in use), "Host-kept workshop" when the game server keeps it, "Local: localhost:8080" or
	/// "Other: host" for another cloud workshop (<see cref="PicassoCloudKeys.ServerChip"/>). Made only when it changes.
	/// </summary>
	public string ServerChip()
	{
		if ( _store is null ) return "";
		var cloud = Cloud;
		var url = cloud is null ? "" : cloud.Url ?? "";
		if ( url != _chipUrl )
		{
			_chipUrl = url;
			_chip = _keys.ServerChip( url );
		}
		return _chip;
	}

	void Frame()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		var wanted = _codec.TidyUrl( Policy.CloudUrl() );
		if ( wanted != _wantedUrl ) Trust( wanted );
		if ( _store is null || _trustedUrl != _storeUrl ) Switch( _trustedUrl );
		_store.Tick( now );
		_testLink?.Tick( now );
		if ( _ticketKeys.Count > 0 ) RunTickets();
		if ( IsHost && _store is PicassoWorkshopServerStore server ) Host.Tick( server.Net, now );

		// In the cloud, a change of this server's rules shows the listing again through them
		var version = Policy.Version();
		if ( version != _policyVersion )
		{
			var first = _policyVersion < 0;
			_policyVersion = version;
			if ( !first && IsCloud && _wanted ) _store.AskList();
		}
	}

	// ---- Consent to another workshop (audit PICA-001)

	PicassoCloudKeys _keys = new PicassoCloudKeys();
	PicassoCloudConsent _consent;
	string _wantedUrl;
	string _trustedUrl = "";
	string _consentUrl = "";
	const string ConsentPath = "picasso/cloud-consent.json";

	/// <summary>
	/// When this server's host picked a workshop other than the official one you haven't answered yet: its host name
	/// (show "This server uses another workshop: &lt;host&gt;. Send your Steam ID to it?" with Allow and Use the official
	/// workshop, then call <see cref="AnswerCloudConsent"/>); "" otherwise. Until answered, the official workshop is used.
	/// </summary>
	public string CloudConsentHost { get; private set; } = "";

	/// <summary>Allows (true) or turns down (false) the workshop <see cref="CloudConsentHost"/> names; remembered for it.</summary>
	public void AnswerCloudConsent( bool allow )
	{
		if ( _consentUrl == "" ) return;
		LoadConsent();
		var canonical = _keys.Canonical( _consentUrl );
		_consent.Allowed.Remove( canonical );
		_consent.Declined.Remove( canonical );
		if ( allow ) _consent.Allowed.Add( canonical );
		else _consent.Declined.Add( canonical );
		try
		{
			FileSystem.Data.CreateDirectory( "picasso" );
			FileSystem.Data.WriteAllText( ConsentPath, Json.Serialize( _consent ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't save {ConsentPath}: {e.Message}" );
		}
		_wantedUrl = null;
		Changed();
	}

	void LoadConsent()
	{
		if ( _consent is not null ) return;
		try
		{
			if ( FileSystem.Data.FileExists( ConsentPath ) ) _consent = Json.Deserialize<PicassoCloudConsent>( FileSystem.Data.ReadAllText( ConsentPath ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read {ConsentPath}: {e.Message}" );
		}
		if ( _consent is null ) _consent = new PicassoCloudConsent();
		if ( _consent.Allowed is null ) _consent.Allowed = new List<string>();
		if ( _consent.Declined is null ) _consent.Declined = new List<string>();
	}

	// The workshop to use for the host's choice: the host-kept one (""), the official one, or another one only over
	// https (or to this machine) and once you allowed it. Runs when the host's choice changes, not every frame.
	void Trust( string wanted )
	{
		_wantedUrl = wanted;
		var host = CloudConsentHost;
		CloudConsentHost = "";
		_consentUrl = "";
		_trustedUrl = wanted;
		if ( wanted != "" && !_keys.IsOfficial( wanted ) )
		{
			LoadConsent();
			var canonical = _keys.Canonical( wanted );
			if ( !_keys.Secure( wanted ) || _consent.Declined.Contains( canonical ) ) _trustedUrl = DefaultCloudUrl;
			else if ( !_consent.Allowed.Contains( canonical ) )
			{
				_trustedUrl = DefaultCloudUrl;
				_consentUrl = wanted;
				CloudConsentHost = _keys.Host( wanted );
			}
		}
		if ( host != CloudConsentHost ) Changed();
	}

	// A new store: everything heard from the last one is forgotten
	void Switch( string url )
	{
		_store?.Close();
		_storeUrl = url;
		_store = url == "" ? new PicassoWorkshopServerStore( this ) : new PicassoWorkshopCloud( this, url );
		StartListing();
		_items.Clear();
		_itemRead.Clear();
		_itemsInUse.Clear();
		_asking.Clear();
		ReleaseTickets();
		Changed();
	}

	/// <summary>A store starts the listing: what was heard is forgotten, skeletons show until it comes.</summary>
	public void StartListing()
	{
		_listed.Clear();
		_byId.Clear();
		_votes.Clear();
		_heardAll = false;
		_askedAt = RealTime.Now;
		ListingVersion++;
		Version++;
	}

	float _askedAt = -1f;
	bool _heardAll;

	/// <summary>Whether the listing is still on its way (lists show skeletons meanwhile): a few seconds, or while the first contact is made.</summary>
	public bool Loading => !_heardAll && ListingError == "" && Online && (_askedAt < 0f || RealTime.Now - _askedAt < LoadingSeconds || Cloud is not null && Cloud.Contacting);

	/// <summary>Why the listing couldn't be read ("" when fine): pages show it with a retry (<see cref="Refresh"/>).</summary>
	public string ListingError => Cloud is not null ? Cloud.ListingError : "";

	/// <summary>Asks for the listing again when it may be out of date (a page opened), or at once after an error; the first time, asks for it at all.</summary>
	public void Refresh()
	{
		_wanted = true;
		if ( _store is not null && Online ) _store.Refresh();
	}

	/// <summary>Whether anything wanted the listing yet: stores ask for it only then.</summary>
	public bool ListingWanted => _wanted;

	/// <summary>
	/// Something needs the listing (a page, a search, the server's workshop-effects rule): the first time, it is asked
	/// for (at once when the store can be asked, else as soon as it can). Until then a player holds none of it.
	/// </summary>
	public void WantListing()
	{
		if ( !_wanted ) Refresh();
	}

	/// <summary>The workshop's link check (one for the host, the listing and the pages), made on first use.</summary>
	public PicassoLinks Links => Host.Links;

	/// <summary>Something pages show changed.</summary>
	public void Changed() => Version++;

	// ---- Offline: the Picasso workshop server can't be reached (PicassoCloudReach)

	/// <summary>
	/// Whether everything that needs the Picasso workshop server can be used: true off the cloud (the host-kept workshop
	/// needs no server of ours) and until requests to the cloud really get nothing. Everything local works either way.
	/// </summary>
	public bool Online => Cloud is null || Cloud.Reach.Online;

	/// <summary>When the cloud workshop went offline (<see cref="RealTime.Now"/>); meaningless while <see cref="Online"/>.</summary>
	public double OfflineSince => Cloud is not null ? Cloud.Reach.OfflineSince : 0.0;

	/// <summary>Why server things are greyed out ("The Picasso workshop is offline right now"); "" while <see cref="Online"/>.</summary>
	public string OfflineReason => Online ? "" : PicassoCloudReach.Reason;

	/// <summary>Whether a check whether the workshop is back is on its way.</summary>
	public bool CheckingOnline => Cloud is not null && Cloud.Reach.Checking;

	/// <summary>Whether "Try again" may check now (offline, no check on its way, none in the last 10 s).</summary>
	public bool CanTryAgain => Cloud is not null && Cloud.Reach.CanTryNow( RealTime.Now );

	/// <summary>Whole seconds until the next automatic check while offline (0 online, or while one is on its way).</summary>
	public int SecondsToCheck => Cloud is not null ? Cloud.Reach.SecondsToCheck( RealTime.Now ) : 0;

	/// <summary>"Try again" on an offline state: checks now when the back-off allows (see <see cref="CanTryAgain"/>).</summary>
	public void TryAgain()
	{
		if ( Cloud is not null ) Cloud.TryAgain();
	}

	/// <summary>An answer (true) or none (false) from the cloud workshop on another line (the service notice's status).</summary>
	public void CloudOutcome( bool answered )
	{
		if ( Cloud is not null ) Cloud.Outcome( answered );
	}

	/// <summary>The cloud store went offline: one note, saying a publish under way stopped when it did.</summary>
	public void WentOffline( bool publishing )
	{
		_asking.Clear();
		ReleaseTickets();
		Tell( publishing ? PicassoCloudReach.Note + " Your publish stopped: publish it again once the workshop is back." : PicassoCloudReach.Note );
	}

	/// <summary>For other features' buttons that need the workshop server: the offline reason, or "" when they can be used.</summary>
	public static string OfflineWhy()
	{
		var scene = Game.ActiveScene;
		var workshop = scene is not null && scene.IsValid() ? scene.GetSystem<PicassoWorkshopSystem>() : null;
		return workshop is null ? "" : workshop.OfflineReason;
	}

	/// <summary>Shows <paramref name="message"/> where answers show.</summary>
	public void Tell( string message ) => Answered( message, 0, "", 0 );

	/// <summary>An answer, with what it carries: a full window's wait, the share a publish duplicates, a publish pause.</summary>
	public void Answered( string message, int wait, string existing, long paused )
	{
		Answer = message ?? "";
		AnswerWait = wait;
		AnswerShare = existing ?? "";
		if ( paused != 0 ) PublishPaused = true;
		Answers++;
		Version++;
	}

	/// <summary>Whether a listed share holds exactly this (<paramref name="fingerprint"/> from <see cref="PicassoFingerprint.Of"/>): the server's "effects from the workshop" rule.</summary>
	public bool IsShared( string fingerprint )
	{
		if ( string.IsNullOrEmpty( fingerprint ) ) return false;
		WantListing();
		for ( int i = 0; i < _listed.Count; i++ )
			if ( _listed[i].Fingerprint == fingerprint ) return true;
		return false;
	}

	/// <summary>The shares that show for <paramref name="query"/>, in its order.</summary>
	public List<PicassoShare> Find( PicassoShareQuery query )
	{
		WantListing();
		var found = new List<PicassoShare>();
		foreach ( var share in _listed )
			if ( _rules.Shows( share, query ) ) found.Add( share );
		_rules.Sort( found, query.Order );
		return found;
	}

	/// <summary>The share <paramref name="id"/> heard, or null.</summary>
	public PicassoShare Share( string id ) => _byId.ContainsKey( id ) ? _byId[id] : null;

	/// <summary>Asks for share <paramref name="id"/>'s record when it isn't held (cloud; yours in any state too), through the player's download gate.</summary>
	public void RequestShare( string id )
	{
		var cloud = Cloud;
		if ( cloud is null || Share( id ) is not null || cloud.IsAsking( id ) || _ticketKeys.Contains( "share:" + id ) ) return;
		if ( !Online )
		{
			Tell( OfflineReason + "." );
			return;
		}
		if ( !Gated( "share:" + id ) ) cloud.RequestShare( id );
	}

	/// <summary>Whether share <paramref name="id"/>'s record is on its way (or waits its turn in the download gate).</summary>
	public bool IsAsking( string id ) => Cloud is not null && (Cloud.IsAsking( id ) || _ticketKeys.Contains( "share:" + id ));

	/// <summary>Whether the workshop answered that share <paramref name="id"/> isn't there (or isn't available).</summary>
	public bool ShareMissing( string id ) => Cloud is not null && Cloud.ShareMissing( id );

	/// <summary>The values the search can suggest, from the listing you hold.</summary>
	public PicassoShareVocabulary Vocabulary
	{
		get
		{
			WantListing();
			if ( _vocabularyVersion != ListingVersion )
			{
				_vocabularyVersion = ListingVersion;
				_vocabulary.Build( _listed );
			}
			return _vocabulary;
		}
	}
	PicassoShareVocabulary _vocabulary = new PicassoShareVocabulary();

	/// <summary>Your vote on share <paramref name="id"/>: 1 up, -1 down, 0 none.</summary>
	public int VoteOf( string id ) => _votes.ContainsKey( id ) ? _votes[id] : 0;

	// Why this server's rules don't let you do it here ("" when they do); in the cloud the game asks them itself
	string Refused( string what )
	{
		if ( !IsCloud ) return "";
		return Policy.Refusal( what, Connection.Local );
	}

	/// <summary>Votes share <paramref name="id"/> up (1) or down (-1); the same vote again takes it back, 0 clears it.</summary>
	public void Vote( string id, int vote )
	{
		var refusal = Refused( "vote" );
		if ( refusal != "" ) Tell( refusal );
		else _store?.Vote( id, vote );
	}

	/// <summary>
	/// Reports share <paramref name="id"/> for <paramref name="reason"/> (offensive, broken, stolen, spam, other) with
	/// <paramref name="note"/> (the player's words, "" for none; only staff read it, where the workshop keeps notes).
	/// </summary>
	public void Report( string id, string reason, string note )
	{
		var refusal = Refused( "report" );
		if ( refusal != "" ) Tell( refusal );
		else _store?.Report( id, reason, note ?? "" );
	}

	/// <summary>Whether reports here take a reason "other" and a note, and players can be reported (a cloud workshop that says so).</summary>
	public bool CanReportPlayers => Cloud is not null && Cloud.CanReportPlayers;

	/// <summary>Reports player <paramref name="steamId"/> (an author) for <paramref name="reason"/> with <paramref name="note"/>.</summary>
	public void ReportPlayer( string steamId, string reason, string note )
	{
		if ( CanReportPlayers ) Cloud.ReportPlayer( steamId, reason, note ?? "" );
	}

	/// <summary>
	/// Publishes <paramref name="item"/> (the thing's own JSON) as a share of <paramref name="kind"/>, for character
	/// <paramref name="model"/> (outfits) or <paramref name="target"/> (skins, weapon effects), on body part
	/// <paramref name="part"/> (effects); the workshop answers in <see cref="Answer"/>.
	/// </summary>
	public void Publish( string kind, string model, string target, string part, string name, string description, string item )
	{
		var share = new PicassoShare();
		share.Kind = kind;
		share.Model = model ?? "";
		share.Target = target ?? "";
		share.Part = part ?? "";
		share.Name = _rules.Name( name );
		share.Description = _rules.Description( description );
		share.Item = item ?? "";

		var refusal = _rules.Refusal( share );
		if ( refusal == "" ) refusal = Refused( "publish" );
		if ( refusal == "" && IsCloud ) refusal = Policy.PublishRefusal( Connection.Local );
		if ( refusal != "" )
		{
			Tell( refusal );
			return;
		}
		if ( _store is null || !_store.Reachable() )
		{
			Tell( !Online ? PicassoCloudReach.Reason + ": publish once it's back." : "The workshop isn't reachable yet: try again in a moment." );
			return;
		}

		Tell( "Publishing…" );
		_store.Publish( Json.Serialize( share ) );
	}

	/// <summary>The cloud publish under way: pieces the server has of how many (0/0 when none), and what it is doing
	/// ("Starting…", "Sending", "Retrying piece 12…", "Resending 2 pieces…", "Reconnecting…", "Finishing…"; "" when none).</summary>
	public int PublishSent => Cloud is not null ? Cloud.PublishSent : 0;
	public int PublishTotal => Cloud is not null ? Cloud.PublishTotal : 0;
	public string PublishStatus => Cloud is not null ? Cloud.PublishStatus : "";

	/// <summary>Cancels the cloud publish under way (the server drops it at once, freeing its open-publish cap).</summary>
	public void CancelPublish()
	{
		if ( Cloud is not null ) Cloud.CancelPublish();
	}

	/// <summary>Renames and redescribes your share <paramref name="id"/>.</summary>
	public void Edit( string id, string name, string description )
	{
		if ( _store is not null ) _store.Edit( id, name ?? "", description ?? "" );
	}

	/// <summary>Unpublishes your share <paramref name="id"/>: hidden from everyone else, kept for you to publish again.</summary>
	public void Unpublish( string id )
	{
		if ( _store is not null ) _store.Unpublish( id );
	}

	/// <summary>Publishes your unpublished share <paramref name="id"/> again.</summary>
	public void Republish( string id )
	{
		if ( _store is not null ) _store.Republish( id );
	}

	/// <summary>Deletes your share <paramref name="id"/> for good. Copies players took stay theirs.</summary>
	public void DeleteShare( string id )
	{
		if ( _store is not null ) _store.Delete( id );
	}

	/// <summary>The item of share <paramref name="id"/> if it has been fetched, else null (and it is asked for once). Cards' own pictures only: what the player asks for goes through <see cref="Fetch"/>.</summary>
	public string ItemOf( string id )
	{
		if ( _items.ContainsKey( id ) ) return HeldItem( id );
		if ( !_asking.Contains( id ) && _store is not null && _store.Reachable() && Refused( "items" ) == "" )
		{
			_asking.Add( id );
			_store.AskItem( id );
		}
		return null;
	}

	/// <summary>
	/// The item of share <paramref name="id"/> for what the player asked (a share page, Try on, Wear, Copy) if it is
	/// held, else null: it is fetched through the player's download gate (<see cref="PicassoDownloadsSystem.Player"/>:
	/// one at a time, a short queue, a few every 5 minutes), or not at all while <see cref="FetchRefusal"/> says why.
	/// </summary>
	public string Fetch( string id )
	{
		if ( _items.ContainsKey( id ) ) return HeldItem( id );
		if ( IsFetching( id ) || _store is null || !_store.Reachable() || Refused( "items" ) != "" ) return null;
		if ( !Gated( "item:" + id ) )
		{
			_asking.Add( id );
			_store.AskItem( id );
		}
		return null;
	}

	/// <summary>Why share <paramref name="id"/>'s item can't be fetched now: offline, or the download gate's refusal (with its countdown); "" when it can, is held or is on its way.</summary>
	public string FetchRefusal( string id )
	{
		if ( _items.ContainsKey( id ) || IsFetching( id ) ) return "";
		if ( !Online ) return OfflineReason;
		var gate = Gate();
		return gate is null ? "" : gate.Refusal( PicassoDownloadsSystem.Now() );
	}

	/// <summary>Whether share <paramref name="id"/>'s item is being fetched (or waits its turn in the download gate).</summary>
	public bool IsFetching( string id ) => _asking.Contains( id ) || _ticketKeys.Contains( "item:" + id );

	// ---- The player's download gate for item fetches and shares asked by id

	List<string> _ticketKeys = new List<string>();
	List<PicassoDownloadTicket> _tickets = new List<PicassoDownloadTicket>();
	List<bool> _ticketsStarted = new List<bool>();

	PicassoDownloadGate Gate()
	{
		var downloads = Scene.GetSystem<PicassoDownloadsSystem>();
		return downloads is null ? null : downloads.Player;
	}

	// Asks the gate for key ("item:<id>" or "share:<id>"): false when there is no gate (fetch at once); true when it
	// waits, runs (started next frame) or was refused (said once)
	bool Gated( string key )
	{
		var gate = Gate();
		if ( gate is null ) return false;
		var ticket = gate.Ask( key, PicassoDownloadsSystem.Now() );
		if ( ticket.Refused )
		{
			Tell( ticket.Reason + "." );
			return true;
		}
		_ticketKeys.Add( key );
		_tickets.Add( ticket );
		_ticketsStarted.Add( false );
		Version++;
		return true;
	}

	// Each frame there are tickets: starts the ones let in, releases the ones whose answer came (or whose store is gone)
	void RunTickets()
	{
		var reachable = _store is not null && _store.Reachable();
		for ( int i = _ticketKeys.Count - 1; i >= 0; i-- )
		{
			var key = _ticketKeys[i];
			var item = key.StartsWith( "item:" );
			var id = key.Substring( item ? 5 : 6 );
			var ticket = _tickets[i];
			if ( reachable && !_ticketsStarted[i] && ticket.Running )
			{
				_ticketsStarted[i] = true;
				if ( item )
				{
					_asking.Add( id );
					_store.AskItem( id );
				}
				else Cloud?.RequestShare( id );
				continue;
			}
			var done = _ticketsStarted[i] && (item ? !_asking.Contains( id ) : Cloud is null || !Cloud.IsAsking( id ));
			if ( !done && reachable ) continue;
			Gate()?.Release( ticket );
			_ticketKeys.RemoveAt( i );
			_tickets.RemoveAt( i );
			_ticketsStarted.RemoveAt( i );
			Version++;
		}
	}

	void ReleaseTickets()
	{
		var gate = Gate();
		foreach ( var ticket in _tickets ) gate?.Release( ticket );
		_ticketKeys.Clear();
		_tickets.Clear();
		_ticketsStarted.Clear();
	}

	/// <summary>The item of share <paramref name="id"/> if it has been fetched, else null; never asks.</summary>
	public string Fetched( string id ) => _items.ContainsKey( id ) ? HeldItem( id ) : null;

	// A held item, marked read now: in use until the next sweep
	string HeldItem( string id )
	{
		_itemRead[id] = ++_itemReads;
		_itemsInUse.Add( id );
		return _items[id];
	}

	/// <summary>
	/// A page shows its cards again (call before it reads their items): items not read since the last sweep go, the
	/// longest unread first, while more than <see cref="ItemsKept"/> are held. What the last showing read stays, however
	/// many, so nothing shown is fetched again; one shown again after it went is fetched once more.
	/// </summary>
	public void SweepItems()
	{
		if ( _items.Count > ItemsKept )
		{
			var unread = new List<string>();
			foreach ( var held in _items.Keys )
				if ( !_itemsInUse.Contains( held ) ) unread.Add( held );
			unread.Sort( ( a, b ) => ReadAt( a ) - ReadAt( b ) );
			for ( int i = 0; i < unread.Count && _items.Count > ItemsKept; i++ )
			{
				_items.Remove( unread[i] );
				_itemRead.Remove( unread[i] );
			}
		}
		_itemsInUse.Clear();
	}

	int ReadAt( string id ) => _itemRead.ContainsKey( id ) ? _itemRead[id] : 0;

	/// <summary>Remembers what you looked like before outfit share <paramref name="id"/> was added, to put back on Remove.</summary>
	public void RememberBefore( string id, PicassoOutfit before ) => _before[id] = before;

	/// <summary>What you looked like before outfit share <paramref name="id"/> was added (this session), or null.</summary>
	public PicassoOutfit Before( string id ) => _before.ContainsKey( id ) ? _before[id] : null;

	/// <summary>Forgets what was remembered for share <paramref name="id"/>.</summary>
	public void ForgetBefore( string id ) => _before.Remove( id );

	// ---- Reviews (cloud workshop)

	/// <summary>Whether shares have reviews here (the cloud workshop; the host-kept one has none).</summary>
	public bool ReviewsAvailable => IsCloud;

	/// <summary>The most characters of a review's text.</summary>
	public int ReviewChars => ReviewTextMost;

	/// <summary>Share <paramref name="id"/>'s reviews as fetched so far (the first page is asked for once); an empty one off the cloud.</summary>
	public PicassoShareReviews ReviewsOf( string id ) => Cloud is not null ? Cloud.ReviewsOf( id ) : _noReviews;
	PicassoShareReviews _noReviews = new PicassoShareReviews();

	/// <summary>Asks for the next page of share <paramref name="id"/>'s reviews.</summary>
	public void MoreReviews( string id )
	{
		if ( Cloud is not null ) Cloud.MoreReviews( id );
	}

	/// <summary>Your review of share <paramref name="id"/> (any state), or null; asked for once.</summary>
	public PicassoShareReview MyReview( string id ) => Cloud?.MyReview( id );

	/// <summary>Posts or edits your review of share <paramref name="id"/>: 1 to 5 stars, text up to <see cref="ReviewChars"/> (empty for a rating only).</summary>
	public void Review( string id, int stars, string text )
	{
		if ( Cloud is null ) Tell( "Reviews are on the cloud workshop only." );
		else Cloud.Review( id, stars, text );
	}

	/// <summary>Deletes your review of share <paramref name="id"/>.</summary>
	public void Unreview( string id )
	{
		if ( Cloud is not null ) Cloud.Unreview( id );
	}

	/// <summary>Reports review <paramref name="reviewId"/> for <paramref name="reason"/> (offensive, broken, stolen, spam).</summary>
	public void ReportReview( string reviewId, string reason, string note )
	{
		if ( Cloud is not null ) Cloud.ReportReview( reviewId, reason, note ?? "" );
	}

	/// <summary>How many new reviews you may still post today, and edits (-1 until the server said).</summary>
	public int ReviewsLeft => Cloud is not null ? Cloud.ReviewsLeft : -1;
	public int ReviewEditsLeft => Cloud is not null ? Cloud.ReviewEditsLeft : -1;

	// ---- The cloud: role, inbox, staff requests, device link

	/// <summary>Your role on the cloud workshop: "admin", "moderator" or "".</summary>
	public string CloudRole => Cloud is not null ? Cloud.Role : "";

	/// <summary>Asks the cloud for your role again.</summary>
	public void CloudWhoami()
	{
		if ( Cloud is not null ) Cloud.Whoami();
	}

	/// <summary>
	/// Sends <paramref name="op"/> with <paramref name="query"/> (URL-safe parameters; text as
	/// <see cref="PicassoCloudCodec.Text64"/>) to the cloud workshop, signed by this device; <paramref name="done"/> gets
	/// the answer's JSON, or "" when nothing came (or there is no cloud).
	/// </summary>
	public void CloudRequest( string op, string query, System.Action<string> done )
	{
		if ( Cloud is null ) done?.Invoke( "" );
		else Cloud.Request( op, query, done );
	}

	/// <summary>Unread inbox items (asked every two minutes at most, and on <see cref="InboxRefresh"/>).</summary>
	public int InboxUnread => Cloud is not null ? Cloud.Unread : 0;

	/// <summary>Asks how many inbox items are unread now.</summary>
	public void InboxRefresh()
	{
		if ( Cloud is not null ) Cloud.InboxRefresh();
	}

	/// <summary>When this device waits to be linked to your account: the code to approve it with; "" otherwise.</summary>
	public string CloudDeviceCode => Cloud is not null ? Cloud.DeviceCode : "";

	/// <summary>This device's key hash (what the admin CLI enrols).</summary>
	public string CloudKeyHash => Cloud is not null ? Cloud.KeyHash : "";

	/// <summary>This device's id on the cloud workshop (16 hex; safe to show): what `npm run admin -- enroll bv=<steamid> key=<id>` takes.</summary>
	public string CloudDeviceId => Cloud is not null ? Cloud.DeviceId : "";

	List<PicassoCloudDevice> _noDevices = new List<PicassoCloudDevice>();
	int _suggestAsked;

	/// <summary>The staff autocomplete's hits for <see cref="SuggestionsFor"/>, best first (at most 8).</summary>
	public List<PicassoCloudSuggestion> Suggestions { get; private set; } = new List<PicassoCloudSuggestion>();

	/// <summary>The prefix <see cref="Suggestions"/> answer.</summary>
	public string SuggestionsFor { get; private set; } = "";

	/// <summary>Why the last autocomplete ask got nothing: the server's refusal ("Try again in …"), a connection note, or "" when it answered.</summary>
	public string SuggestionsError { get; private set; } = "";

	/// <summary>Bumps when <see cref="Suggestions"/> change.</summary>
	public int SuggestionsVersion { get; private set; }

	/// <summary>
	/// Asks the cloud for players whose name starts with <paramref name="prefix"/> (or with that 17-digit Steam id),
	/// staff only. Only the newest prefix's answer is kept: an answer to an older one is dropped. Under 2 characters
	/// clears at once. Callers debounce typing (150 ms); the server allows 30 in 10 s.
	/// </summary>
	public void UsersSuggest( string prefix )
	{
		var asked = ++_suggestAsked;
		var text = (prefix ?? "").Trim();
		if ( text.Length < 2 || Cloud is null )
		{
			Suggested( text, new List<PicassoCloudSuggestion>(), Cloud is null && text.Length >= 2 ? "The cloud workshop isn't on." : "" );
			return;
		}
		System.Action<PicassoCloudReply> done = reply =>
		{
			if ( asked != _suggestAsked ) return;
			var error = reply is null ? "Couldn't reach the workshop: try again in a moment." : reply.Error ?? "";
			Suggested( text, error == "" && reply.Users is not null ? reply.Users : new List<PicassoCloudSuggestion>(), error );
		};
		Cloud.Suggest( text, done );
	}

	void Suggested( string prefix, List<PicassoCloudSuggestion> users, string error )
	{
		SuggestionsError = error;
		SuggestionsFor = prefix;
		Suggestions = users;
		SuggestionsVersion++;
		Changed();
	}


	/// <summary>Your account's devices as last listed (<see cref="CloudDevicesRefresh"/>); empty off the cloud.</summary>
	public List<PicassoCloudDevice> CloudDevices() => Cloud is not null ? Cloud.Devices : _noDevices;

	/// <summary>Lists your account's devices again (answers through <see cref="Changed"/>).</summary>
	public void CloudDevicesRefresh()
	{
		if ( Cloud is not null ) Cloud.DevicesRefresh();
	}

	/// <summary>Links the waiting device whose key starts <paramref name="key"/>, with the 6-digit code it shows.</summary>
	public void CloudApproveDevice( string key, string pin )
	{
		if ( Cloud is not null ) Cloud.ApproveDevice( key, pin );
	}

	/// <summary>Removes the device whose key starts <paramref name="key"/> from your account (never this one).</summary>
	public void CloudRemoveDevice( string key )
	{
		if ( Cloud is not null ) Cloud.RemoveDevice( key );
	}

	/// <summary>Device links waiting for approval: yours, or for the admin everyone's (from whoami).</summary>
	public int CloudPendingDevices => Cloud is not null ? Cloud.Waiting : 0;

	/// <summary>Whether the cloud workshop links devices with a code (its DEVICE_LINKING); false off the cloud and until it answers.</summary>
	public bool CloudLinking => Cloud is not null && Cloud.Linking;

	/// <summary>Asks <paramref name="url"/> whether a cloud workshop answers there; <paramref name="done"/> gets words for the Server page.</summary>
	public void TestCloud( string url, System.Action<string> done )
	{
		var tidy = _codec.TidyUrl( url );
		if ( tidy == "" )
		{
			done?.Invoke( "That isn't a web address the game can reach (http or https, a host name, no address numbers)." );
			return;
		}
		if ( !_keys.Secure( tidy ) )
		{
			done?.Invoke( "A workshop needs https (http only to this machine, for development)." );
			return;
		}
		if ( _testLink is null || _testLink.Url != tidy ) _testLink = new PicassoCloudLink( tidy );
		System.Action<string> heard = text =>
		{
			PicassoCloudReply reply = null;
			try
			{
				if ( !string.IsNullOrEmpty( text ) ) reply = Json.Deserialize<PicassoCloudReply>( text );
				reply?.Normalise();
			}
			catch ( Exception )
			{
				reply = null;
			}
			if ( reply is null || !reply.Ok || reply.Name != "picasso-workshop" ) done?.Invoke( "No Picasso workshop answers there." );
			else done?.Invoke( "Reachable: " + reply.Total + " shares kept (" + reply.Most + " at most)." );
		};
		_testLink.Send( "ping", "", null, heard );
	}

	// ---- The host-kept workshop's own calls (the server-rules page); nothing anywhere else

	/// <summary>The host: copies (no items) of every share with reports or not listed.</summary>
	public List<PicassoShare> HostModeration() => IsHost && !IsCloud ? Host.Moderation.Flagged() : new List<PicassoShare>();

	/// <summary>The host: the same as <see cref="HostModeration"/>.</summary>
	public List<PicassoShare> HostReported() => HostModeration();

	/// <summary>The host: copies (no items) of every share by <paramref name="author"/> (a Steam id, as text).</summary>
	public List<PicassoShare> HostSharesBy( string author )
	{
		if ( IsHost && !IsCloud ) return Host.Moderation.By( author );
		WantListing();
		var shares = new List<PicassoShare>();
		foreach ( var share in _listed )
			if ( share.Author == author ) shares.Add( share );
		return shares;
	}

	/// <summary>The host: how many reported share <paramref name="id"/> for each reason, in words.</summary>
	public string HostReportReasons( string id ) => IsHost && !IsCloud ? Host.Moderation.Reasons( id ) : "";

	/// <summary>The host: clears share <paramref name="id"/>'s reports and lists it again.</summary>
	public void HostRestore( string id )
	{
		if ( IsHost && _store is PicassoWorkshopServerStore server ) Host.Moderation.Restore( server.Net, id );
	}

	/// <summary>The host: deletes share <paramref name="id"/> for good.</summary>
	public void HostRemove( string id )
	{
		if ( IsHost && _store is PicassoWorkshopServerStore server ) Host.Moderation.Remove( server.Net, id );
	}

	// ---- Heard from the store

	/// <summary>Heard part of the listing from the host (a <see cref="PicassoShareList"/>): kept once this player wants the listing (until then, not even read).</summary>
	public void Heard( string json )
	{
		if ( !_wanted ) return;
		PicassoShareList heard = null;
		try
		{
			heard = Json.Deserialize<PicassoShareList>( json );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read the workshop's listing ({json?.Length ?? 0} characters): {e.Message}" );
			return;
		}
		if ( heard is null || heard.Shares is null ) return;
		HeardShares( heard.Shares, false );
	}

	/// <summary>
	/// Heard shares (no items): new ones kept, known ones replaced by what was said now. In the cloud, what this
	/// server's rules block isn't kept. <paramref name="page"/>: part of a listing round (not news of one share).
	/// </summary>
	public void HeardShares( List<PicassoShare> shares, bool page )
	{
		if ( shares is null ) return;
		var cloud = IsCloud;
		foreach ( var share in shares )
		{
			if ( share is null || string.IsNullOrEmpty( share.Id ) ) continue;
			share.Item = "";
			share.Model = share.Model ?? "";
			share.Target = share.Target ?? "";
			share.Part = share.Part ?? "";
			share.AuthorRole = share.AuthorRole ?? "";
			share.ReviewState = string.IsNullOrEmpty( share.ReviewState ) ? "approved" : share.ReviewState;
			if ( cloud && share.Author != Me && Policy.ShareBlocked( share.Kind, share.Fingerprint, share.Author ) ) continue;
			// Held after reports (hidden until staff review it): gone for everyone but its author, worn copies too
			if ( share.Held && share.Author != Me )
			{
				if ( _byId.ContainsKey( share.Id ) ) HeardRemoved( share.Id );
				continue;
			}
			if ( _byId.ContainsKey( share.Id ) )
			{
				// Found by its time (the list is newest first), not by walking the whole list
				var at = _rules.IndexOf( _listed, _byId[share.Id] );
				if ( at >= 0 ) _listed[at] = share;
			}
			else
			{
				_rules.Insert( _listed, share );
			}
			_byId[share.Id] = share;
		}
		if ( page ) _heardAll = true;
		ListingVersion++;
		Version++;
	}

	/// <summary>A whole listing round was heard: shares not on it (and not yours) are forgotten.</summary>
	public void KeepOnly( HashSet<string> ids )
	{
		var dropped = false;
		for ( int i = _listed.Count - 1; i >= 0; i-- )
		{
			var share = _listed[i];
			if ( ids.Contains( share.Id ) ) continue;
			_byId.Remove( share.Id );
			_listed.RemoveAt( i );
			dropped = true;
		}
		_heardAll = true;
		if ( !dropped ) return;
		ListingVersion++;
		Version++;
	}

	/// <summary>Heard <paramref name="author"/>'s unlisted shares: kept when that's you.</summary>
	public void HeardOwn( string author, string json )
	{
		if ( author == Me ) Heard( json );
	}

	/// <summary>Heard share <paramref name="id"/> left the listing: forgotten, unless it is yours (then its own listing follows).</summary>
	public void HeardUnlisted( string id )
	{
		if ( !_byId.ContainsKey( id ) ) return;
		if ( _byId[id].Author == Me ) return;
		HeardRemoved( id );
	}

	/// <summary>
	/// Heard share <paramref name="id"/>'s item: kept when you asked for it. One holding an address (anything published
	/// before links were refused, or sent by an old host) is kept as nothing, so it reads as "can't be read" and never
	/// reaches your game.
	/// </summary>
	public void HeardItem( string id, string item )
	{
		if ( !_asking.Remove( id ) ) return;
		if ( !string.IsNullOrEmpty( item ) )
		{
			_items[id] = Links.FlagsItem( PicassoWorkshopContents.LinkText( item ) ) ? "" : item;
			_itemRead[id] = ++_itemReads;
			_itemsInUse.Add( id );
		}
		Version++;
	}

	/// <summary>Heard share <paramref name="id"/> was deleted (or left the listing, for everyone else): forgotten.</summary>
	public void HeardRemoved( string id )
	{
		if ( _byId.ContainsKey( id ) )
		{
			var at = _rules.IndexOf( _listed, _byId[id] );
			if ( at >= 0 ) _listed.RemoveAt( at );
		}
		_byId.Remove( id );
		_items.Remove( id );
		_itemRead.Remove( id );
		_votes.Remove( id );
		ListingVersion++;
		Version++;
	}

	/// <summary>Heard the host answer <paramref name="author"/>: kept when that's you.</summary>
	public void HeardAnswer( string author, string message )
	{
		if ( author != Me ) return;
		Tell( message );
	}

	/// <summary>Heard share <paramref name="id"/>'s votes after <paramref name="voter"/> voted <paramref name="vote"/>.</summary>
	public void HeardScore( string id, int ups, int downs, string voter, int vote )
	{
		if ( _byId.ContainsKey( id ) )
		{
			var share = _byId[id];
			share.Ups = ups;
			share.Downs = downs;
		}
		if ( voter == Me ) KeepVote( id, vote );
		Version++;
	}

	/// <summary>Heard how many players use share <paramref name="id"/> now.</summary>
	public void HeardUses( string id, int uses )
	{
		if ( !_byId.ContainsKey( id ) ) return;
		_byId[id].Uses = uses;
		Version++;
	}

	/// <summary>Heard <paramref name="voter"/>'s votes (ids, comma separated): kept when that's you.</summary>
	public void HeardVotes( string voter, string ups, string downs )
	{
		if ( voter != Me ) return;
		_votes.Clear();
		_heardAll = true;
		foreach ( var id in (ups ?? "").Split( ',' ) ) KeepVote( id, 1 );
		foreach ( var id in (downs ?? "").Split( ',' ) ) KeepVote( id, -1 );
		Version++;
	}

	void KeepVote( string id, int vote )
	{
		if ( string.IsNullOrEmpty( id ) ) return;
		if ( vote == 0 ) _votes.Remove( id );
		else _votes[id] = vote;
	}
}
