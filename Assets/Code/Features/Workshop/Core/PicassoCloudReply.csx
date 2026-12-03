/// <summary>
/// One answer of the cloud workshop, as its JSON reads (the workshop's ops' fields in one shape: scripts can't
/// declare generic readers). <see cref="Error"/> is set when the server refused, in words for the player. Plain data.
/// </summary>
public sealed class PicassoCloudReply
{
	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	/// <summary>What to tell the player after a change.</summary>
	public string Answer { get; set; } = "";

	// hello, whoami
	public bool Known { get; set; }
	public bool Registered { get; set; }
	/// <summary>The server doesn't know this Steam id's device: say hello again with its key.</summary>
	public bool Register { get; set; }
	/// <summary>This device waits for an active device of the account to approve it, with <see cref="Code"/>.</summary>
	public bool Pending { get; set; }
	public string Code { get; set; } = "";
	public string Role { get; set; } = "";
	/// <summary>whoami: device links waiting for you (yours; for the admin, everyone's).</summary>
	public int Waiting { get; set; }
	/// <summary>hello, whoami: whether the server holds new devices for approval (DEVICE_LINKING); true when it doesn't say.</summary>
	public bool Linking { get; set; } = true;
	/// <summary>whoami: the words workshop staff allowed (folded), for the game's own word check.</summary>
	public List<string> Allow { get; set; } = new List<string>();
	/// <summary>whoami: the server counts uses (its <c>use</c> op exists; an older server leaves this out).</summary>
	public bool CanUse { get; set; }
	/// <summary>whoami: the server keeps creator stats and hearts (op=stats, op=fav, use's place).</summary>
	public bool CanStats { get; set; }
	/// <summary>whoami: the server takes the reason "other", report notes (tx) and player reports (op=reportplayer).</summary>
	public bool CanReportPlayers { get; set; }
	/// <summary>fav: the share's hearts now.</summary>
	public int Favourites { get; set; }

	// devices
	public List<PicassoCloudDevice> Devices { get; set; } = new List<PicassoCloudDevice>();

	/// <summary>Staff autocomplete hits (<c>mod do=suggest</c>).</summary>
	public List<PicassoCloudSuggestion> Users { get; set; } = new List<PicassoCloudSuggestion>();

	// ping
	public string Name { get; set; } = "";
	public int Total { get; set; }
	public int Most { get; set; }
	public int Version { get; set; }

	// list, share
	public List<PicassoShare> Shares { get; set; } = new List<PicassoShare>();
	public bool More { get; set; }
	/// <summary>The cursor of the next page ("" for none).</summary>
	public string Next { get; set; } = "";
	public List<PicassoShare> Own { get; set; } = new List<PicassoShare>();
	/// <summary>Ids of the shares you voted up and down, comma separated.</summary>
	public string Up { get; set; } = "";
	public string Down { get; set; } = "";

	// publish
	public string Upload { get; set; } = "";

	/// <summary>A commit's pieces the server doesn't have yet (their indexes): resend them and commit again.</summary>
	public List<int> Missing { get; set; } = new List<int>();

	// a share's change, item, vote
	public PicassoShare Share { get; set; }
	public string Id { get; set; } = "";
	public string Item { get; set; } = "";
	public string Removed { get; set; } = "";
	public int Ups { get; set; }
	public int Downs { get; set; }
	public int Vote { get; set; }
	/// <summary>A use's answer: how many players use the share now.</summary>
	public int Uses { get; set; }
	public bool Held { get; set; }

	/// <summary>The share a refused publish would duplicate (its id and name), so it can be opened.</summary>
	public string Existing { get; set; } = "";
	public string ExistingName { get; set; } = "";

	/// <summary>Seconds until a full window lets you again.</summary>
	public int Wait { get; set; }

	/// <summary>Publishing is paused for this account: until when (ms; -1 until staff lift it; 0 not paused).</summary>
	public long Paused { get; set; }

	// reviews
	public List<PicassoShareReview> Reviews { get; set; } = new List<PicassoShareReview>();
	public PicassoShareReview Review { get; set; }
	public float Average { get; set; }
	public int Count { get; set; }
	public List<int> Histogram { get; set; } = new List<int>();
	public string ReviewState { get; set; } = "";
	public int ReviewsLeft { get; set; } = -1;
	public int ReviewEditsLeft { get; set; } = -1;
	public int ReviewChars { get; set; }

	// inbox
	public int Unread { get; set; }

	/// <summary>
	/// Makes the answer safe to loop over (audit PICA-004): null lists empty, null entries out, each list cut to the most
	/// a real answer holds.
	/// </summary>
	public void Normalise()
	{
		if ( Devices is null ) Devices = new List<PicassoCloudDevice>();
		Devices.RemoveAll( x => x is null );
		if ( Devices.Count > 50 ) Devices.RemoveRange( 50, Devices.Count - 50 );
		if ( Users is null ) Users = new List<PicassoCloudSuggestion>();
		Users.RemoveAll( x => x is null );
		if ( Users.Count > 8 ) Users.RemoveRange( 8, Users.Count - 8 );
		if ( Shares is null ) Shares = new List<PicassoShare>();
		Shares.RemoveAll( x => x is null );
		if ( Shares.Count > 100 ) Shares.RemoveRange( 100, Shares.Count - 100 );
		if ( Own is null ) Own = new List<PicassoShare>();
		Own.RemoveAll( x => x is null );
		if ( Own.Count > 2000 ) Own.RemoveRange( 2000, Own.Count - 2000 );
		if ( Reviews is null ) Reviews = new List<PicassoShareReview>();
		Reviews.RemoveAll( x => x is null );
		if ( Reviews.Count > 100 ) Reviews.RemoveRange( 100, Reviews.Count - 100 );
		if ( Missing is null ) Missing = new List<int>();
		if ( Missing.Count > 64 ) Missing.RemoveRange( 64, Missing.Count - 64 );
		if ( Histogram is null ) Histogram = new List<int>();
		if ( Histogram.Count > 5 ) Histogram.RemoveRange( 5, Histogram.Count - 5 );
		if ( Allow is null ) Allow = new List<string>();
		Allow.RemoveAll( x => string.IsNullOrEmpty( x ) || x.Length > 32 );
		if ( Allow.Count > 200 ) Allow.RemoveRange( 200, Allow.Count - 200 );
	}
}
