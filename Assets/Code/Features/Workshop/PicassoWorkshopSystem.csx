/// <summary>
/// The server's workshop: outfits, effects, weapon and cosmetic skins, weapon effects and finishes players publish,
/// kept by the host and listed to everyone on the server.
/// - The host's side is <see cref="Host"/> (the library, publishing, changes, votes, reports: the only authority),
///   answering through <see cref="PicassoWorkshopNet"/>, which this system finds or (the host) spawns. The server-rules
///   feature sets <see cref="Policy"/> and uses the <c>Host…</c> calls below.
/// - Every player keeps the listing (no items, the host's counts), newest first, their own unlisted shares and votes,
///   the search words it holds (<see cref="Vocabulary"/>), and fetches an item only when it is needed. Nothing is sent
///   but when a player asks: no traffic per frame.
/// - <see cref="Apply"/> is the line to weapons and skins.
/// Scripts can't reach Facepunch's cloud database or the Steam Workshop, so what is published stays on this server.
/// </summary>
public sealed class PicassoWorkshopSystem : GameObjectSystem
{
	PicassoShareRules _rules = new PicassoShareRules();
	PicassoWorkshopNet _net;
	bool _asked;
	int _vocabularyVersion = -1;

	// What this player has heard: the listing, newest first, and by id; the items fetched; your votes
	List<PicassoShare> _listed = new List<PicassoShare>();
	Dictionary<string, PicassoShare> _byId = new Dictionary<string, PicassoShare>();
	Dictionary<string, string> _items = new Dictionary<string, string>();
	List<string> _asking = new List<string>();
	Dictionary<string, int> _votes = new Dictionary<string, int>();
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

	/// <summary>The host's side; idle anywhere else.</summary>
	public PicassoWorkshopHost Host { get; private set; } = new PicassoWorkshopHost();

	/// <summary>The line to weapons and skins.</summary>
	public PicassoWorkshopApply Apply { get; private set; } = new PicassoWorkshopApply();

	/// <summary>The server's rules as the host asks them (the server-rules feature sets its own).</summary>
	public PicassoWorkshopPolicy Policy
	{
		get => Host.Policy;
		set => Host.Policy = value ?? new PicassoWorkshopPolicy();
	}

	/// <summary>Goes up whenever the listing, a score, a vote, a fetched item or the answer changes.</summary>
	public int Version { get; private set; }

	/// <summary>Goes up only when the listing itself changes (not answers or votes): lists rebuild their search words on it.</summary>
	public int ListingVersion { get; private set; }

	/// <summary>The last thing to tell you (the host's answer, or what came of an action); empty for none.</summary>
	public string Answer { get; private set; } = "";

	/// <summary>Whether a listed share holds exactly this (<paramref name="fingerprint"/> from <see cref="PicassoFingerprint.Of"/>): the server's "effects from the workshop" rule.</summary>
	public bool IsShared( string fingerprint )
	{
		if ( string.IsNullOrEmpty( fingerprint ) ) return false;
		for ( int i = 0; i < _listed.Count; i++ )
			if ( _listed[i].Fingerprint == fingerprint ) return true;
		return false;
	}

	/// <summary>Your Steam id, as text: what your shares carry as their author and your votes are kept by.</summary>
	public string Me => Connection.Local is not null ? Connection.Local.SteamId.ToString() : "";

	bool IsHost => !Networking.IsActive || Networking.IsHost;

	void Frame()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		Connect();
		if ( IsHost ) Host.Tick( _net, RealTime.Now );
	}

	// Finds the workshop's line, or (the host) makes it; asks for the listing once it is there
	void Connect()
	{
		if ( _net is null || !_net.IsValid() )
		{
			_asked = false;
			_net = Scene.GetAllComponents<PicassoWorkshopNet>().FirstOrDefault();
			if ( _net is null && IsHost )
			{
				// After a script reload in running play the net's type can't be made (its initializer throws until play
				// restarts): try again every few seconds, not every frame, and leave no half-made object behind
				if ( _failedAt >= 0f && RealTime.Now - _failedAt < RetrySeconds ) return;
				var line = new GameObject( true, "Picasso Workshop" );
				try
				{
					_net = line.Components.Create<PicassoWorkshopNet>();
				}
				catch ( Exception e )
				{
					line.Destroy();
					_net = null;
					if ( _failedAt < 0f ) Log.Warning( $"Picasso workshop: couldn't start the workshop's line (restart play after a script reload): {e.Message}" );
					_failedAt = RealTime.Now;
					return;
				}
				_failedAt = -1f;
				if ( Networking.IsActive ) line.NetworkSpawn();
			}
			if ( _net is null ) return;
		}

		if ( _asked ) return;
		_asked = true;
		_listed.Clear();
		_byId.Clear();
		_votes.Clear();
		_heardAll = false;
		_askedAt = RealTime.Now;
		_net.AskList();
	}

	// When making the workshop's line last failed (-1: it didn't), and how long to wait before trying again
	float _failedAt = -1f;
	const float RetrySeconds = 5f;

	// The listing was asked for at this time; the host ends every listing with your votes
	float _askedAt = -1f;
	bool _heardAll;
	const float LoadingSeconds = 5f;

	/// <summary>Whether the listing is still on its way (lists show skeletons meanwhile); at most a few seconds.</summary>
	public bool Loading => !_heardAll && (_askedAt < 0f || RealTime.Now - _askedAt < LoadingSeconds);

	bool Reachable => _net is not null && _net.IsValid();

	/// <summary>Shows <paramref name="message"/> where the host's answers show.</summary>
	public void Tell( string message )
	{
		Answer = message ?? "";
		Answers++;
		Version++;
	}

	/// <summary>Goes up with every answer, the same words again too (pages toast each one).</summary>
	public int Answers { get; private set; }

	/// <summary>The shares that show for <paramref name="query"/>, in its order.</summary>
	public List<PicassoShare> Find( PicassoShareQuery query )
	{
		var found = new List<PicassoShare>();
		foreach ( var share in _listed )
			if ( _rules.Shows( share, query ) ) found.Add( share );
		_rules.Sort( found, query.Order );
		return found;
	}

	/// <summary>The listed share <paramref name="id"/>, or null.</summary>
	public PicassoShare Share( string id ) => _byId.ContainsKey( id ) ? _byId[id] : null;

	/// <summary>The values the search can suggest, from the listing you hold.</summary>
	public PicassoShareVocabulary Vocabulary
	{
		get
		{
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

	/// <summary>Votes share <paramref name="id"/> up (1) or down (-1); the host takes the same vote again as taking it back.</summary>
	public void Vote( string id, int vote )
	{
		if ( Reachable ) _net.Vote( id, vote );
		else Tell( "The workshop isn't reachable on this server yet." );
	}

	/// <summary>Reports share <paramref name="id"/> for <paramref name="reason"/> (offensive, broken, stolen, spam).</summary>
	public void Report( string id, string reason )
	{
		if ( Reachable ) _net.Report( id, reason );
	}

	/// <summary>
	/// Publishes <paramref name="item"/> (the thing's own JSON) as a share of <paramref name="kind"/>, for character
	/// <paramref name="model"/> (outfits) or <paramref name="target"/> (skins, weapon effects), on body part
	/// <paramref name="part"/> (effects); the host answers in <see cref="Answer"/>.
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
		if ( refusal != "" )
		{
			Tell( refusal );
			return;
		}
		if ( !Reachable )
		{
			Tell( "The workshop isn't reachable on this server yet." );
			return;
		}

		Tell( "Publishing…" );
		_net.Publish( Json.Serialize( share ) );
	}

	/// <summary>Renames and redescribes your share <paramref name="id"/>.</summary>
	public void Edit( string id, string name, string description )
	{
		if ( Reachable ) _net.Edit( id, name ?? "", description ?? "" );
	}

	/// <summary>Unpublishes your share <paramref name="id"/>: hidden from everyone else, kept for you to publish again.</summary>
	public void Unpublish( string id )
	{
		if ( Reachable ) _net.Unpublish( id );
	}

	/// <summary>Publishes your unpublished share <paramref name="id"/> again.</summary>
	public void Republish( string id )
	{
		if ( Reachable ) _net.Republish( id );
	}

	/// <summary>Deletes your share <paramref name="id"/> for good. Copies players took stay theirs.</summary>
	public void DeleteShare( string id )
	{
		if ( Reachable ) _net.DeleteShare( id );
	}

	/// <summary>The item of share <paramref name="id"/> if it has been fetched, else null (and it is asked for once).</summary>
	public string ItemOf( string id )
	{
		if ( _items.ContainsKey( id ) ) return _items[id];
		if ( !_asking.Contains( id ) && Reachable )
		{
			_asking.Add( id );
			_net.AskItem( id );
		}
		return null;
	}

	/// <summary>Whether share <paramref name="id"/>'s item is being fetched.</summary>
	public bool IsFetching( string id ) => _asking.Contains( id );

	/// <summary>The item of share <paramref name="id"/> if it has been fetched, else null; never asks.</summary>
	public string Fetched( string id ) => _items.ContainsKey( id ) ? _items[id] : null;

	/// <summary>Remembers what you looked like before outfit share <paramref name="id"/> was added, to put back on Remove.</summary>
	public void RememberBefore( string id, PicassoOutfit before ) => _before[id] = before;

	/// <summary>What you looked like before outfit share <paramref name="id"/> was added (this session), or null.</summary>
	public PicassoOutfit Before( string id ) => _before.ContainsKey( id ) ? _before[id] : null;

	/// <summary>Forgets what was remembered for share <paramref name="id"/>.</summary>
	public void ForgetBefore( string id ) => _before.Remove( id );

	// ---- The host's own calls (the server-rules page); nothing anywhere else ----

	/// <summary>The host: copies (no items) of every share with reports or not listed.</summary>
	public List<PicassoShare> HostModeration() => IsHost ? Host.Moderation.Flagged() : new List<PicassoShare>();

	/// <summary>The host: the same as <see cref="HostModeration"/>.</summary>
	public List<PicassoShare> HostReported() => HostModeration();

	/// <summary>The host: copies (no items) of every share by <paramref name="author"/> (a Steam id, as text).</summary>
	public List<PicassoShare> HostSharesBy( string author ) => IsHost ? Host.Moderation.By( author ) : new List<PicassoShare>();

	/// <summary>The host: how many reported share <paramref name="id"/> for each reason, in words.</summary>
	public string HostReportReasons( string id ) => IsHost ? Host.Moderation.Reasons( id ) : "";

	/// <summary>The host: clears share <paramref name="id"/>'s reports and lists it again.</summary>
	public void HostRestore( string id )
	{
		if ( IsHost ) Host.Moderation.Restore( _net, id );
	}

	/// <summary>The host: deletes share <paramref name="id"/> for good.</summary>
	public void HostRemove( string id )
	{
		if ( IsHost ) Host.Moderation.Remove( _net, id );
	}

	// ---- Heard from the host ----

	/// <summary>Heard part of the listing (or one share): new shares are kept, known ones replaced by what the host says now.</summary>
	public void Heard( string json )
	{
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

		foreach ( var share in heard.Shares )
		{
			if ( share is null || string.IsNullOrEmpty( share.Id ) ) continue;
			share.Item = "";
			share.Model = share.Model ?? "";
			share.Target = share.Target ?? "";
			share.Part = share.Part ?? "";
			if ( _byId.ContainsKey( share.Id ) )
			{
				for ( int i = 0; i < _listed.Count; i++ )
					if ( _listed[i].Id == share.Id ) _listed[i] = share;
			}
			else
			{
				_rules.Insert( _listed, share );
			}
			_byId[share.Id] = share;
		}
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

	/// <summary>Heard share <paramref name="id"/>'s item: kept when you asked for it.</summary>
	public void HeardItem( string id, string item )
	{
		if ( !_asking.Remove( id ) ) return;
		if ( !string.IsNullOrEmpty( item ) ) _items[id] = item;
		Version++;
	}

	/// <summary>Heard share <paramref name="id"/> was deleted (or left the listing, for everyone else): forgotten.</summary>
	public void HeardRemoved( string id )
	{
		for ( int i = _listed.Count - 1; i >= 0; i-- )
			if ( _listed[i].Id == id ) _listed.RemoveAt( i );
		_byId.Remove( id );
		_items.Remove( id );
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
