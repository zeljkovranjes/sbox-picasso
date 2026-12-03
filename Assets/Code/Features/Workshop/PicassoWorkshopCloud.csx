/// <summary>
/// The cloud workshop's store: one workshop shared by every server, kept by the Picasso workshop server
/// (sbox-picasso-server) and reached through <see cref="PicassoCloudLink"/>. Answers go to the system's
/// <c>Heard…</c> methods as the host-kept store's do, so pages don't know which store is in use.
/// - Identity: a device secret made once and kept in <c>picasso/identity.json</c>; its SHA-256 signs every write. The
///   first hello registers it for your Steam id; another device waits with a code until you approve it from one you
///   use.
/// - Listing: pages of 100 (the first signed, with your own unlisted shares and your votes), at most the server's
///   most; asked only once something wants it (<see cref="PicassoWorkshopSystem.ListingWanted"/>: the Workshop page, a
///   search, the server's workshop-effects rule), then again on <see cref="Refresh"/> when older than 30 s, or at once
///   after an error. A player who never opens the Workshop says hello (role, inbox count) and nothing more.
/// - Publishing: the share's JSON as UTF-8 base64url, made over two frames, sent in 6,000-character pieces.
/// - Reviews, one share, the inbox count and staff requests go through the same link.
/// - Offline (<see cref="Reach"/>, from what requests really got): nothing goes out but a hello now and then, backed
///   off; anything still queued is answered "" at once without a toast each (the system tells you once), a publish under
///   way stops (its upload is cancelled once the server is back), and the first answer brings everything back.
/// Nothing runs in a frame with nothing to do.
/// </summary>
public sealed class PicassoWorkshopCloud : PicassoWorkshopStore
{
	const string IdentityPath = "picasso/identity.json";
	const string Folder = "picasso";
	const int PageSize = 100;
	const double RefreshSeconds = 30.0;
	const double UnreadSeconds = 120.0;
	const long TicksAt1970 = 621355968000000000L;

	PicassoWorkshopSystem _system;
	PicassoCloudLink _link;
	PicassoCloudCodec _codec = new PicassoCloudCodec();
	PicassoCloudKeys _keys = new PicassoCloudKeys();
	string _canonical = "";
	PicassoCloudHash _hash = new PicassoCloudHash();
	PicassoCloudIdentity _identity;
	byte[] _key;
	string _device = "";
	bool _closed;

	// Saying hello: 0 not yet, 1 asking, 2 known, 3 this device waits for approval, -1 refused or missed
	int _hello;
	double _helloRetryAt;
	// One hello at a time, whatever asks for it (a page's refresh, coming back online, the offline checks): whether one
	// is queued or on its way, when the next may go, and hellos in a row that got nothing (each doubles the gap, 5 s up
	// to 5 minutes). A player whose requests all fail sends one signed hello a while, not one a frame
	bool _helloOut;
	double _helloNextAt = -1000.0;
	double _helloSentAt = -1000.0;
	int _helloFails;
	const double HelloGap = 5.0;
	const double MostHelloGap = 300.0;
	// Whether the server answers; an upload stopped by going offline, cancelled once it answers again
	PicassoCloudReach _reach = new PicassoCloudReach();
	string _stoppedUpload = "";
	PicassoShareReviews _offlineReviews = new PicassoShareReviews();
	// Listing pages: how many shares heard this round, which ids, when it last finished
	bool _listing;
	int _heardCount;
	HashSet<string> _heardIds = new HashSet<string>();
	double _listedAt = -1000;
	// Publishing over frames: 0 idle, 1 encode UTF-8, 2 base64url, 3 send
	int _publishStage;
	// The upload under way ("" none), its pieces, which arrived, retries; a commit whose answer was lost
	const int PieceRetries = 4;
	const int CommitRetries = 3;
	const int ResendRounds = 3;
	string _upload = "";
	string _lostUpload = "";
	List<string> _pieces;
	bool[] _pieceDone;
	int[] _pieceTries;
	int _commitTries;
	int _rounds;
	double _now;
	List<double> _laterAt = new List<double>();
	List<int> _laterWhat = new List<int>();
	string _publishJson = "";
	byte[] _publishBytes;
	string _publishText = "";
	double _unreadAt = -1000;
	Dictionary<string, PicassoShareReviews> _reviews = new Dictionary<string, PicassoShareReviews>();
	Dictionary<string, PicassoShareReview> _myReviews = new Dictionary<string, PicassoShareReview>();
	HashSet<string> _myAsked = new HashSet<string>();
	HashSet<string> _asking = new HashSet<string>();
	HashSet<string> _missing = new HashSet<string>();

	public PicassoWorkshopCloud( PicassoWorkshopSystem system, string url )
	{
		_system = system;
		_link = new PicassoCloudLink( url );
		System.Action<bool> outcome = Outcome;
		_link.Outcome = outcome;
	}

	/// <summary>Whether the server answers, and the checks while it doesn't.</summary>
	public PicassoCloudReach Reach => _reach;

	/// <summary>
	/// Whether the first contact is still being made (hello asked, or missed once and asked again soon): pages show
	/// skeletons meanwhile rather than an empty workshop.
	/// </summary>
	public bool Contacting => !_closed && _reach.Online && Me != "" && (_hello == 0 || _hello == 1 || _hello == -1 && ListingError == "");

	/// <summary>
	/// What one request got (the link's and the service notice's): any answer is online, nothing twice in a row is
	/// offline. Going offline stops what needs the server and says so once; coming back says hello again.
	/// </summary>
	public void Outcome( bool answered )
	{
		if ( _closed ) return;
		var was = _reach.Online;
		var version = _reach.Version;
		if ( answered ) _reach.Answered( RealTime.Now );
		else _reach.Missed( RealTime.Now );
		_link.Offline = !_reach.Online;
		if ( was && !_reach.Online ) WentOffline();
		else if ( !was && _reach.Online ) CameBack();
		else if ( _reach.Version != version ) _system.Changed();
	}

	/// <summary>"Try again" while offline: checks now unless one is on its way or went out under 10 s ago; false when it can't.</summary>
	public bool TryAgain()
	{
		if ( !_reach.TryNow( RealTime.Now ) ) return false;
		_system.Changed();
		return true;
	}

	void WentOffline()
	{
		var publishing = _upload != "" || _publishStage > 0;
		if ( _upload != "" ) _stoppedUpload = _upload;
		if ( publishing )
		{
			_publishStage = 0;
			_publishJson = "";
			_publishBytes = null;
			_publishText = "";
			EndUpload();
		}
		_hello = -1;
		ListingError = "";
		_system.WentOffline( publishing );
	}

	void CameBack()
	{
		// Reviews and your reviews asked while it was gone are asked again; hello brings the listing, inbox and role
		_reviews.Clear();
		_myReviews.Clear();
		_myAsked.Clear();
		if ( _hello != 1 ) _hello = 0;
		_system.Changed();
	}

	/// <summary>The workshop's base URL.</summary>
	public string Url => _link.Url;

	/// <summary>The line to the server (probes set its fault injection).</summary>
	public PicassoCloudLink Link => _link;

	/// <summary>Your role on this workshop ("admin", "moderator" or ""), from its server.</summary>
	public string Role { get; private set; } = "";

	/// <summary>When this device waits for approval: the code to type on a device you already use; "" otherwise.</summary>
	public string DeviceCode { get; private set; } = "";

	/// <summary>Unread inbox items (asked every two minutes at most, and on <see cref="InboxRefresh"/>).</summary>
	public int Unread { get; private set; }

	/// <summary>Why the listing couldn't be read ("" when it was).</summary>
	public string ListingError { get; private set; } = "";

	/// <summary>How many reviews you may still post and edit today (-1 until the server said).</summary>
	public int ReviewsLeft { get; private set; } = -1;
	public int ReviewEditsLeft { get; private set; } = -1;

	public override bool Reachable() => !_closed && _hello == 2 && _reach.Online;

	/// <summary>Pieces of the publish under way the server has, and how many it has in all (0 when none is under way).</summary>
	public int PublishSent { get; private set; }
	public int PublishTotal { get; private set; }

	/// <summary>What the publish under way is doing ("Sending", "Retrying piece 12…", "Reconnecting…", "Finishing…"); "" when none.</summary>
	public string PublishStatus { get; private set; } = "";

	public override void Close()
	{
		_closed = true;
		_link.Clear();
	}

	public override void Tick( double now )
	{
		if ( _closed ) return;
		_now = now;
		_link.Tick( now );
		if ( !_reach.Online )
		{
			// Offline: one hello at a time, backed off (30 s, 1, 2, 5 min, then every 5 min)
			if ( _reach.Due( now ) && Me != "" && MayHello( now ) )
			{
				_reach.Checked( now );
				_system.Changed();
				Hello( now );
			}
			return;
		}
		if ( _laterAt.Count > 0 && _hello == 2 ) RunLater();
		if ( (_hello == 0 || (_hello == -1 || _hello == 3) && now >= _helloRetryAt) && MayHello( now ) ) Hello( now );
		if ( _hello != 2 ) return;
		if ( _publishStage > 0 ) PublishStep();
		if ( now - _unreadAt >= UnreadSeconds ) InboxRefresh();
	}

	// ---- Identity

	void LoadIdentity()
	{
		if ( _identity is not null ) return;
		try
		{
			if ( FileSystem.Data.FileExists( IdentityPath ) ) _identity = Json.Deserialize<PicassoCloudIdentity>( FileSystem.Data.ReadAllText( IdentityPath ) );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read {IdentityPath}: {e.Message}; making a new device key" );
		}
		if ( _identity is null ) _identity = new PicassoCloudIdentity();
		if ( _identity.Registered is null ) _identity.Registered = new List<string>();
		var secret = _codec.FromHex( _identity.Key ?? "" );
		if ( secret is null || secret.Length != 32 )
		{
			// 32 random bytes from two random GUIDs
			_identity.Key = System.Guid.NewGuid().ToString( "N" ) + System.Guid.NewGuid().ToString( "N" );
			secret = _codec.FromHex( _identity.Key );
			SaveIdentity();
		}
		// This workshop's own key (the official one keeps SHA-256 of the secret, as before): see PicassoCloudKeys
		_canonical = _keys.Canonical( Url );
		_key = _keys.OriginKey( secret, Url );
		_device = _keys.Device( _key );
		// Registrations kept by canonical URL (older files wrote the URL as typed)
		var canonical = new List<string>();
		foreach ( var url in _identity.Registered )
		{
			var c = _keys.Canonical( url );
			if ( c != "" && !canonical.Contains( c ) ) canonical.Add( c );
		}
		if ( canonical.Count != _identity.Registered.Count || !canonical.TrueForAll( c => _identity.Registered.Contains( c ) ) )
		{
			_identity.Registered = canonical;
			SaveIdentity();
		}
	}

	void SaveIdentity()
	{
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( IdentityPath, Json.Serialize( _identity ) );
	}

	/// <summary>A one-way fingerprint of this workshop's signing key (SHA-256 of "fp" + key, hex), safe to show; never the key.</summary>
	public string KeyHash
	{
		get
		{
			LoadIdentity();
			return _keys.Fingerprint( _key );
		}
	}

	/// <summary>This device's id on this workshop (the first 16 hex of its key, sent with every request).</summary>
	public string DeviceId
	{
		get
		{
			LoadIdentity();
			return _device;
		}
	}

	string Me => _system.Me;

	// Whether a hello may go now: none queued or on its way (one never answered is let go after 90 s: the link answers
	// every request within its 15 s timeout, so that is only a lost one), and the gap since the last one passed
	bool MayHello( double now ) => (!_helloOut || now - _helloSentAt > 90.0) && now >= _helloNextAt;

	void Hello( double now )
	{
		LoadIdentity();
		if ( Me == "" || !MayHello( now ) ) return;
		_helloOut = true;
		_helloSentAt = now;
		_helloNextAt = now + Math.Min( MostHelloGap, HelloGap * Math.Pow( 2.0, Math.Min( _helloFails, 6 ) ) );
		_hello = 1;
		_helloRetryAt = now + 60.0;
		var registered = _identity.Registered.Contains( _canonical );
		var query = "s=" + Me + "&d=" + _device + "&an=" + _codec.Text64( _system.MyName );
		if ( !registered ) query += "&kh=" + _codec.Hex( _key );
		System.Action<string> done = text => HeardHello( text, registered );
		// Offline, the hello is the check whether the server is back: the one request that still goes out
		if ( _reach.Online ) _link.Send( "hello", query, _key, done );
		else _link.Probe( "hello", query, _key, done );
	}

	void HeardHello( string text, bool registered )
	{
		var reply = Read( text );
		_helloOut = false;
		if ( reply is null ) _helloFails++;
		else _helloFails = 0;
		if ( reply is null )
		{
			_hello = -1;
			// Offline (a check missed, or dropped): the page shows the offline state, not an error. A first miss is
			// asked again soon; an answer that couldn't be read is an error, asked again in a minute
			if ( _reach.Online && _reach.Misses > 0 ) _helloRetryAt = RealTime.Now + PicassoCloudReach.RetrySeconds;
			else if ( _reach.Online ) ListingError = "Couldn't reach the workshop.";
			_system.Changed();
			return;
		}
		if ( reply.Register && registered )
		{
			// The server forgot this device (a new database): say hello again with the key
			_identity.Registered.Remove( _canonical );
			SaveIdentity();
			_hello = 0;
			return;
		}
		if ( reply.Pending )
		{
			_hello = 3;
			DeviceCode = reply.Code ?? "";
			Linking = true;
			ListingError = reply.Answer ?? "";
			_system.Changed();
			return;
		}
		if ( reply.Error != "" )
		{
			_hello = -1;
			ListingError = reply.Error;
			_system.Changed();
			return;
		}
		if ( !_identity.Registered.Contains( _canonical ) )
		{
			_identity.Registered.Add( _canonical );
			SaveIdentity();
		}
		_hello = 2;
		DeviceCode = "";
		Role = reply.Role ?? "";
		Linking = reply.Linking;
		ListingError = "";
		_system.Changed();
		if ( _system.ListingWanted ) AskList();
		InboxRefresh();
		Whoami();
		// A publish stopped by going offline: the server drops its upload, so it doesn't hold the cap of open publishes
		if ( _stoppedUpload != "" )
		{
			Cancel( _stoppedUpload );
			_stoppedUpload = "";
		}
		// A commit whose answer was lost: ask again (the server answers the same share, or what's missing)
		if ( _lostUpload != "" && _upload == "" && _publishStage == 0 )
		{
			_upload = _lostUpload;
			_lostUpload = "";
			_commitTries = 0;
			_rounds = 0;
			Commit();
		}
	}

	// ---- Requests

	PicassoCloudReply Read( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;
		try
		{
			var reply = Json.Deserialize<PicassoCloudReply>( text );
			reply?.Normalise();
			return reply;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso cloud workshop: an answer couldn't be read ({text.Length} characters): {e.Message}" );
			return null;
		}
	}

	/// <summary>Sends <paramref name="op"/> signed by this device; <paramref name="done"/> gets the JSON ("" when nothing came).</summary>
	public void Request( string op, string query, System.Action<string> done )
	{
		LoadIdentity();
		var full = "s=" + Me + "&d=" + _device + (string.IsNullOrEmpty( query ) ? "" : "&" + query);
		_link.Send( op, full, _key, done );
	}

	// Sends op signed, reads the answer, tells the player what it says; then hands it on (null when nothing came)
	void Act( string op, string query, System.Action<PicassoCloudReply> then )
	{
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			// Offline, what was queued is answered "" at once: the system said so once, no toast for each
			if ( reply is null )
			{
				if ( _reach.Online ) _system.Answered( "Couldn't reach the workshop: try again in a moment.", 0, "", 0 );
			}
			else if ( reply.Error != "" ) _system.Answered( reply.Error, reply.Wait, reply.Existing ?? "", reply.Paused );
			else if ( !string.IsNullOrEmpty( reply.Answer ) ) _system.Answered( reply.Answer, 0, "", 0 );
			then?.Invoke( reply );
		};
		Request( op, query, done );
	}

	// ---- The listing

	public override void AskList()
	{
		if ( !Reachable() || _listing ) return;
		_listing = true;
		_heardCount = 0;
		_heardIds.Clear();
		_system.StartListing();
		System.Action<string> done = text => HeardPage( text, true );
		Request( "list", "c=" + PageSize + "&mine=1", done );
	}

	public override void Refresh()
	{
		if ( !_reach.Online ) return;
		if ( _hello == -1 || _hello == 3 )
		{
			_hello = 0;
			return;
		}
		if ( ListingError != "" || RealTime.Now - _listedAt >= RefreshSeconds ) AskList();
	}

	void HeardPage( string text, bool first )
	{
		var reply = Read( text );
		if ( reply is null || reply.Error != "" )
		{
			_listing = false;
			ListingError = reply is null ? (_reach.Online ? "Couldn't reach the workshop." : "") : reply.Error;
			_system.Changed();
			return;
		}
		ListingError = "";
		Remember( reply.Shares );
		_system.HeardShares( reply.Shares, true );
		if ( first )
		{
			Remember( reply.Own );
			_system.HeardShares( reply.Own, true );
			_system.HeardVotes( Me, reply.Up ?? "", reply.Down ?? "" );
		}
		_heardCount += reply.Shares.Count;
		var most = reply.Most > 0 ? reply.Most : 2000;
		if ( reply.More && reply.Next != "" && _heardCount < most )
		{
			System.Action<string> done = next => HeardPage( next, false );
			_link.Send( "list", "s=" + Me + "&c=" + PageSize + "&af=" + reply.Next, null, done );
			return;
		}
		// The whole listing is in: shares no longer on it go
		_system.KeepOnly( _heardIds );
		_heardIds.Clear();
		_listing = false;
		_listedAt = RealTime.Now;
	}

	void Remember( List<PicassoShare> shares )
	{
		if ( shares is null ) return;
		foreach ( var share in shares )
			if ( share is not null && !string.IsNullOrEmpty( share.Id ) ) _heardIds.Add( share.Id );
	}

	/// <summary>Asks for share <paramref name="id"/>'s listing record (one not in the listing, or yours in any state).</summary>
	public void RequestShare( string id )
	{
		if ( !Reachable() || _asking.Contains( id ) ) return;
		_asking.Add( id );
		System.Action<string> done = text =>
		{
			_asking.Remove( id );
			var reply = Read( text );
			if ( reply is not null && reply.Share is not null && reply.Error == "" )
			{
				_missing.Remove( id );
				var one = new List<PicassoShare>();
				one.Add( reply.Share );
				_system.HeardShares( one, false );
				return;
			}
			if ( reply is not null ) _missing.Add( id );
			_system.Changed();
		};
		Request( "share", "id=" + id, done );
	}

	public bool IsAsking( string id ) => _asking.Contains( id );

	public bool ShareMissing( string id ) => _missing.Contains( id );

	public override void AskItem( string id )
	{
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			_system.HeardItem( id, reply is not null && reply.Error == "" ? reply.Item ?? "" : "" );
		};
		Request( "item", "id=" + id, done );
	}

	// ---- Publishing and changes

	public override void Publish( string json )
	{
		if ( _publishStage > 0 || _upload != "" )
		{
			_system.Answered( "Wait for the last publish to finish.", 0, "", 0 );
			return;
		}
		_publishJson = json ?? "";
		_publishStage = 1;
	}

	// One step a frame: UTF-8, then base64url (each up to a few million script instructions for a 96 KB outfit), then send
	void PublishStep()
	{
		if ( _publishStage == 1 )
		{
			_publishBytes = _codec.Utf8( _publishJson );
			_publishJson = "";
			_publishStage = 2;
			return;
		}
		if ( _publishStage == 2 )
		{
			_publishText = _codec.Base64Url( _publishBytes );
			_publishBytes = null;
			_publishStage = 3;
			return;
		}
		_publishStage = 0;
		var text = _publishText;
		_publishText = "";
		var pieces = _codec.Pieces( text, PicassoCloudCodec.Piece );
		System.Action<PicassoCloudReply> begun = reply =>
		{
			if ( reply is null || reply.Upload == "" )
			{
				PublishStatus = "";
				_system.Changed();
				return;
			}
			StartUpload( reply.Upload, pieces );
		};
		PublishStatus = "Starting…";
		Act( "pb", "z=" + text.Length + "&p=" + pieces.Count, begun );
	}

	// ---- Uploading, resumable: each piece retried up to 4 times (1, 2, 4, 8 s), the commit re-asked when its answer is
	// lost (3 times, then again after a reconnect), pieces the server lacks resent (3 rounds), and a given-up upload
	// cancelled (px) so it doesn't hold the server's cap of 2 open publishes.

	void StartUpload( string upload, List<string> pieces )
	{
		_upload = upload;
		_pieces = pieces;
		_pieceDone = new bool[pieces.Count];
		_pieceTries = new int[pieces.Count];
		_commitTries = 0;
		_rounds = 0;
		PublishSent = 0;
		PublishTotal = pieces.Count;
		PublishStatus = "Sending";
		_system.Changed();
		for ( int i = 0; i < pieces.Count; i++ ) SendPiece( i );
	}

	void SendPiece( int index )
	{
		var upload = _upload;
		System.Action<string> sent = text =>
		{
			if ( upload != _upload ) return;
			var reply = Read( text );
			if ( reply is not null && reply.Error == "" )
			{
				if ( !_pieceDone[index] )
				{
					_pieceDone[index] = true;
					PublishSent++;
				}
				PublishStatus = "Sending";
				_system.Changed();
				if ( PublishSent == PublishTotal ) Commit();
				return;
			}
			// Refused for good (the upload ran out of time, or the piece is wrong): stop
			if ( reply is not null && reply.Wait <= 0 )
			{
				GiveUp( reply.Error );
				return;
			}
			_pieceTries[index]++;
			if ( _pieceTries[index] > PieceRetries )
			{
				GiveUp( "The connection dropped while publishing: try again in a moment." );
				return;
			}
			PublishStatus = "Retrying piece " + (index + 1) + "…";
			_system.Changed();
			Later( Math.Max( Backoff( _pieceTries[index] ), reply is not null ? reply.Wait : 0 ), index );
		};
		Request( "pp", "u=" + upload + "&i=" + index + "&dd=" + _pieces[index], sent );
	}

	void Commit()
	{
		var upload = _upload;
		PublishStatus = "Finishing…";
		_system.Changed();
		System.Action<string> done = text =>
		{
			if ( upload != _upload ) return;
			var reply = Read( text );
			if ( reply is null )
			{
				_commitTries++;
				if ( _commitTries > CommitRetries )
				{
					// Asked again after the next reconnect: the server answers the same share if it was made
					_lostUpload = upload;
					EndUpload();
					_system.Answered( "Couldn't hear whether it was published: it will check when the workshop answers again.", 0, "", 0 );
					return;
				}
				PublishStatus = "Reconnecting…";
				_system.Changed();
				Later( Backoff( _commitTries ), -1 );
				return;
			}
			if ( reply.Missing is not null && reply.Missing.Count > 0 )
			{
				_rounds++;
				// Re-asked after a reconnect, the pieces are gone from here: start again
				if ( _rounds > ResendRounds || _pieces is null )
				{
					GiveUp( "Some of it didn't arrive: publish again." );
					return;
				}
				foreach ( var index in reply.Missing )
				{
					if ( index < 0 || index >= PublishTotal ) continue;
					if ( _pieceDone[index] ) PublishSent--;
					_pieceDone[index] = false;
					_pieceTries[index] = 0;
				}
				PublishStatus = "Resending " + reply.Missing.Count + " pieces…";
				_system.Changed();
				foreach ( var index in reply.Missing )
					if ( index >= 0 && index < PublishTotal ) SendPiece( index );
				return;
			}
			EndUpload();
			if ( reply.Error != "" )
			{
				// A rate limit keeps the upload on the server: free it so it doesn't hold the cap
				if ( reply.Wait > 0 ) Cancel( upload );
				_system.Answered( reply.Error, reply.Wait, reply.Existing ?? "", reply.Paused );
				return;
			}
			if ( !string.IsNullOrEmpty( reply.Answer ) ) _system.Answered( reply.Answer, 0, "", 0 );
			Changed( reply );
		};
		Request( "pc", "u=" + upload + "&an=" + _codec.Text64( _system.MyName ), done );
	}

	void GiveUp( string why )
	{
		var upload = _upload;
		EndUpload();
		Cancel( upload );
		_system.Answered( why, 0, "", 0 );
	}

	// Drops your own open upload on the server (px); its answer doesn't matter
	void Cancel( string upload )
	{
		if ( upload != "" ) Request( "px", "u=" + upload, null );
	}

	/// <summary>Stops the publish under way (the player cancelled): the server drops it.</summary>
	public void CancelPublish()
	{
		if ( _upload == "" ) return;
		GiveUp( "Publishing cancelled." );
	}

	void EndUpload()
	{
		_upload = "";
		_pieces = null;
		_laterAt.Clear();
		_laterWhat.Clear();
		PublishStatus = "";
		PublishSent = 0;
		PublishTotal = 0;
		_system.Changed();
	}

	static double Backoff( int tries ) => Math.Pow( 2.0, Math.Max( 0, tries - 1 ) );

	// Runs a piece's resend (its index) or the commit (-1) after seconds
	void Later( double seconds, int what )
	{
		_laterAt.Add( _now + seconds );
		_laterWhat.Add( what );
	}

	void RunLater()
	{
		for ( int i = _laterAt.Count - 1; i >= 0; i-- )
		{
			if ( _laterAt[i] > _now ) continue;
			var what = _laterWhat[i];
			_laterAt.RemoveAt( i );
			_laterWhat.RemoveAt( i );
			if ( _upload == "" ) return;
			if ( what < 0 ) Commit();
			else SendPiece( what );
		}
	}

	// A change to a share answers it as it is now
	void Changed( PicassoCloudReply reply )
	{
		if ( reply is null || reply.Share is null || reply.Error != "" ) return;
		var one = new List<PicassoShare>();
		one.Add( reply.Share );
		_system.HeardShares( one, false );
	}

	public override void Edit( string id, string name, string description )
	{
		System.Action<PicassoCloudReply> then = reply => Changed( reply );
		Act( "edit", "id=" + id + "&nm=" + _codec.Text64( name ) + "&ds=" + _codec.Text64( description ), then );
	}

	public override void Unpublish( string id )
	{
		System.Action<PicassoCloudReply> then = reply => Changed( reply );
		Act( "unpublish", "id=" + id, then );
	}

	public override void Republish( string id )
	{
		System.Action<PicassoCloudReply> then = reply => Changed( reply );
		Act( "republish", "id=" + id, then );
	}

	public override void Delete( string id )
	{
		System.Action<PicassoCloudReply> then = reply =>
		{
			if ( reply is not null && reply.Error == "" ) _system.HeardRemoved( id );
		};
		Act( "delete", "id=" + id, then );
	}

	public override void Vote( string id, int vote )
	{
		System.Action<PicassoCloudReply> then = reply =>
		{
			if ( reply is not null && reply.Error == "" ) _system.HeardScore( id, reply.Ups, reply.Downs, Me, reply.Vote );
		};
		Act( "vote", "id=" + id + "&v=" + vote, then );
	}

	public override void Report( string id, string reason, string note )
	{
		System.Action<PicassoCloudReply> then = reply =>
		{
			if ( reply is not null && reply.Error == "" && reply.Held ) _system.HeardUnlisted( id );
		};
		Act( "report", "id=" + id + "&r=" + Reason( reason ) + Note( note ), then );
	}

	/// <summary>Reports player <paramref name="steamId"/> (only where <see cref="CanReportPlayers"/>).</summary>
	public void ReportPlayer( string steamId, string reason, string note )
	{
		if ( !CanReportPlayers ) return;
		Act( "reportplayer", "au=" + steamId + "&r=" + Reason( reason ) + Note( note ), null );
	}

	// An older server knows four reasons and no notes: "other" goes as spam there (the dialog only offers it here)
	string Reason( string reason ) => reason == "other" && !CanReportPlayers ? "spam" : reason;

	string Note( string note ) => CanReportPlayers && !string.IsNullOrEmpty( note ) ? "&tx=" + _codec.Text64( note.Length > 200 ? note.Substring( 0, 200 ) : note ) : "";

	// A use is counted quietly: nothing to tell the player either way
	public override void Use( string id )
	{
		if ( !CanUse ) return;
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			if ( reply is not null && reply.Error == "" ) _system.HeardUses( id, reply.Uses );
		};
		// Where it is worn (the scene's name), for its creator's stats
		var place = Game.ActiveScene is null ? "" : Game.ActiveScene.Name ?? "";
		Request( "use", "id=" + id + (CanStats && place != "" ? "&w=" + _codec.Text64( place ) : ""), done );
	}

	// ---- Reviews

	/// <summary>Share <paramref name="id"/>'s reviews as fetched so far; the first page is asked for once.</summary>
	public PicassoShareReviews ReviewsOf( string id )
	{
		ReadReviews( id );
		if ( _reviews.ContainsKey( id ) ) return _reviews[id];
		// Offline: nothing kept, so they're asked for once it's back
		if ( !_reach.Online ) return _offlineReviews;
		var reviews = new PicassoShareReviews();
		_reviews[id] = reviews;
		AskReviews( id, reviews, "" );
		return reviews;
	}

	/// <summary>Asks for the next page of share <paramref name="id"/>'s reviews.</summary>
	public void MoreReviews( string id )
	{
		var reviews = ReviewsOf( id );
		if ( reviews.Loading || !reviews.More ) return;
		AskReviews( id, reviews, reviews.Next );
	}

	void AskReviews( string id, PicassoShareReviews reviews, string after )
	{
		reviews.Loading = true;
		System.Action<string> done = text =>
		{
			reviews.Loading = false;
			var reply = Read( text );
			if ( reply is not null && reply.Error == "" )
			{
				if ( after == "" ) reviews.Reviews.Clear();
				foreach ( var review in reply.Reviews )
				{
					if ( review is null ) continue;
					review.At = review.At * 10000 + TicksAt1970;
					reviews.Reviews.Add( review );
				}
				reviews.Average = reply.Average;
				reviews.Count = reply.Count;
				if ( reply.Histogram is not null && reply.Histogram.Count == 5 ) reviews.Histogram = reply.Histogram;
				reviews.More = reply.More;
				reviews.Next = reply.Next ?? "";
			}
			_system.Changed();
		};
		_link.Send( "reviews", "s=" + Me + "&id=" + id + (after == "" ? "" : "&cur=" + after), null, done );
	}

	/// <summary>Your review of share <paramref name="id"/>, or null; asked for once.</summary>
	public PicassoShareReview MyReview( string id )
	{
		ReadReviews( id );
		if ( _myReviews.ContainsKey( id ) ) return _myReviews[id];
		if ( _myAsked.Contains( id ) || !Reachable() ) return null;
		_myAsked.Add( id );
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			if ( reply is null || reply.Error != "" ) return;
			// Kept only while its share's reviews are (not after they were let go)
			if ( reply.Review is not null && _myAsked.Contains( id ) )
			{
				reply.Review.At = reply.Review.At * 10000 + TicksAt1970;
				_myReviews[id] = reply.Review;
			}
			Caps( reply );
			_system.Changed();
		};
		Request( "myreview", "id=" + id, done );
		return null;
	}

	void Caps( PicassoCloudReply reply )
	{
		if ( reply.ReviewsLeft >= 0 ) ReviewsLeft = reply.ReviewsLeft;
		if ( reply.ReviewEditsLeft >= 0 ) ReviewEditsLeft = reply.ReviewEditsLeft;
	}

	// Shares whose reviews are kept, the one read last at the end: the open share page's, and a few before it
	const int ReviewsKept = 8;
	List<string> _reviewsRead = new List<string>();

	// Share id's reviews were read now; the longest unread beyond ReviewsKept are let go (asked again if opened again)
	void ReadReviews( string id )
	{
		var count = _reviewsRead.Count;
		if ( count > 0 && _reviewsRead[count - 1] == id ) return;
		var at = _reviewsRead.IndexOf( id );
		if ( at >= 0 ) _reviewsRead.RemoveAt( at );
		_reviewsRead.Add( id );
		while ( _reviewsRead.Count > ReviewsKept )
		{
			var old = _reviewsRead[0];
			_reviewsRead.RemoveAt( 0 );
			_reviews.Remove( old );
			_myReviews.Remove( old );
			_myAsked.Remove( old );
		}
	}

	// Asks share id's reviews and your review again (after yours changed)
	void Again( string id )
	{
		_reviews.Remove( id );
		_myReviews.Remove( id );
		_myAsked.Remove( id );
		_system.Changed();
	}

	/// <summary>Posts or edits your review of share <paramref name="id"/>.</summary>
	public void Review( string id, int stars, string text )
	{
		System.Action<PicassoCloudReply> then = reply =>
		{
			if ( reply is not null ) Caps( reply );
			Again( id );
		};
		Act( "review", "id=" + id + "&rt=" + Math.Clamp( stars, 1, 5 ) + "&tx=" + _codec.Text64( text ?? "" ), then );
	}

	/// <summary>Deletes your review of share <paramref name="id"/>.</summary>
	public void Unreview( string id )
	{
		System.Action<PicassoCloudReply> then = reply => Again( id );
		Act( "unreview", "id=" + id, then );
	}

	/// <summary>Reports review <paramref name="reviewId"/> for <paramref name="reason"/>.</summary>
	public void ReportReview( string reviewId, string reason, string note )
	{
		Act( "reportreview", "rv=" + reviewId + "&r=" + Reason( reason ) + Note( note ), null );
	}

	// ---- Inbox and role

	/// <summary>Asks how many inbox items are unread.</summary>
	public void InboxRefresh()
	{
		if ( !Reachable() ) return;
		_unreadAt = RealTime.Now;
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			if ( reply is null || reply.Error != "" || reply.Unread == Unread ) return;
			Unread = reply.Unread;
			_system.Changed();
		};
		Request( "inbox", "do=unread", done );
	}

	/// <summary>Staff autocomplete: players whose name starts with <paramref name="prefix"/>; <paramref name="done"/> gets the reply (null when nothing came). Silent: no answer toast.</summary>
	public void Suggest( string prefix, System.Action<PicassoCloudReply> done )
	{
		if ( !Reachable() )
		{
			done?.Invoke( null );
			return;
		}
		System.Action<string> heard = text =>
		{
			if ( done is not null ) done( Read( text ) );
		};
		Request( "mod", "do=suggest&q=" + _codec.Text64( prefix ), heard );
	}

	/// <summary>Asks the server for your role, whether it links devices, and how many device links wait for you.</summary>
	public void Whoami()
	{
		if ( !Reachable() ) return;
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			if ( reply is null || reply.Error != "" ) return;
			Role = reply.Role ?? "";
			Linking = reply.Linking;
			Waiting = reply.Linking ? reply.Waiting : 0;
			Allow = reply.Allow;
			CanUse = reply.CanUse;
			CanStats = reply.CanStats;
			CanReportPlayers = reply.CanReportPlayers;
			AllowVersion++;
			_system.Changed();
		};
		Request( "whoami", "", done );
	}

	/// <summary>The words workshop staff allowed (folded), from the last whoami; empty until one answers.</summary>
	public List<string> Allow { get; private set; } = new List<string>();

	/// <summary>Goes up each time whoami brings the allowed words.</summary>
	public int AllowVersion { get; private set; }

	/// <summary>Whether this server counts uses (from whoami): an older one has no <c>use</c> op, and asking it would read as a miss.</summary>
	public bool CanUse { get; private set; }

	/// <summary>Whether this server takes the reason "other", report notes and player reports (from whoami).</summary>
	public bool CanReportPlayers { get; private set; }

	/// <summary>Whether this server keeps creator stats and hearts (from whoami): op=stats, op=fav and use's place.</summary>
	public bool CanStats { get; private set; }

	/// <summary>
	/// Asks for your creator stats over <paramref name="days"/> (30 or 90), for one share <paramref name="id"/> or all
	/// ("" ); <paramref name="heard"/> gets them, or null when they couldn't be had.
	/// </summary>
	public void AskStats( int days, string id, System.Action<PicassoCreatorStats> heard )
	{
		if ( !CanStats )
		{
			heard?.Invoke( null );
			return;
		}
		System.Action<string> done = text =>
		{
			PicassoCreatorStats stats = null;
			if ( !string.IsNullOrEmpty( text ) )
			{
				try
				{
					stats = Json.Deserialize<PicassoCreatorStats>( text );
				}
				catch ( Exception )
				{
					stats = null;
				}
			}
			if ( stats is not null ) stats.Normalise();
			heard?.Invoke( stats );
		};
		Request( "stats", "days=" + days + (string.IsNullOrEmpty( id ) ? "" : "&id=" + id), done );
	}

	// A heart given or taken back is counted quietly
	public override void Fav( string id, bool on )
	{
		if ( !CanStats ) return;
		System.Action<string> done = text => { };
		Request( "fav", "id=" + id + "&v=" + (on ? "1" : "0"), done );
	}

	// ---- Devices

	/// <summary>Device links waiting for approval (yours; for the admin, everyone's), from the last whoami.</summary>
	public int Waiting { get; private set; }

	/// <summary>
	/// Whether the server holds a new device for approval with a code (its DEVICE_LINKING), from the last hello or
	/// whoami (false until one answers). Off, a new device is let in at once and the Devices view, its link and the
	/// approval prompt stay hidden (their code stays for "on").
	/// </summary>
	public bool Linking { get; private set; }

	/// <summary>Your account's devices as last listed (<see cref="DevicesRefresh"/>).</summary>
	public List<PicassoCloudDevice> Devices { get; private set; } = new List<PicassoCloudDevice>();

	/// <summary>Lists your account's devices again.</summary>
	public void DevicesRefresh()
	{
		if ( !Reachable() ) return;
		System.Action<string> done = text =>
		{
			var reply = Read( text );
			if ( reply is null || reply.Error != "" ) return;
			foreach ( var device in reply.Devices )
				if ( device is not null ) device.At = device.At * 10000 + TicksAt1970;
			Devices = reply.Devices;
			_system.Changed();
		};
		Request( "devices", "do=list", done );
	}

	/// <summary>Links the waiting device whose key starts <paramref name="key"/>, with the code it shows.</summary>
	public void ApproveDevice( string key, string pin )
	{
		System.Action<PicassoCloudReply> then = reply =>
		{
			DevicesRefresh();
			Whoami();
		};
		Act( "devices", "do=approve&key=" + DeviceKey( key ) + "&pin=" + DevicePin( pin ), then );
	}

	/// <summary>Removes the device whose key starts <paramref name="key"/> (never the one you are using).</summary>
	public void RemoveDevice( string key )
	{
		System.Action<PicassoCloudReply> then = reply => DevicesRefresh();
		Act( "devices", "do=remove&key=" + DeviceKey( key ), then );
	}

	// The server takes 6 to 16 lower-case hex characters and a 6-digit code; anything else goes as nothing, refused there
	static string DeviceKey( string key )
	{
		var text = (key ?? "").Trim().ToLowerInvariant();
		if ( text.Length < 6 || text.Length > 16 ) return "";
		foreach ( var c in text )
			if ( !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f') ) return "";
		return text;
	}

	static string DevicePin( string pin )
	{
		var text = (pin ?? "").Trim();
		if ( text.Length != 6 ) return "";
		foreach ( var c in text )
			if ( c < '0' || c > '9' ) return "";
		return text;
	}
}
