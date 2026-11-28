/// <summary>
/// What the menu's service notice says, and when it asks. Engine-free: the notice panel feeds it answers and the clock.
/// - Asking: at once when the menu opens, then every <see cref="PollSeconds"/> while it stays open, never while it is
///   closed. An answer that doesn't come (a timeout, the engine's placeholder picture) is asked again after
///   <see cref="RetrySeconds"/>; two in a row mean the workshop can't be reached, which is a state of its own.
/// - Lines: one per service that isn't ok, down before degraded, at most <see cref="MostLines"/>; the rest is
///   <see cref="More"/> ("and 1 more").
/// - Dismissing hides it until what it says changes (a service's state, or the service list); recovery of everything
///   clears the dismissal, so the next trouble shows again.
/// </summary>
public sealed class PicassoServiceBoard
{
	public const double PollSeconds = 120.0;
	public const double RetrySeconds = 20.0;
	public const int MostLines = 2;
	public const string Unreachable = "The Picasso workshop is offline right now. Workshop, Inbox and Moderation wait until it's back; everything else works.";

	List<PicassoServiceState> _troubled = new List<PicassoServiceState>();
	bool _asking;
	double _nextAt;
	int _misses;
	string _dismissed = "";
	bool _offline;

	/// <summary>Whether the menu is open (asking only then).</summary>
	public bool Open { get; private set; }

	/// <summary>Every service in trouble, worst first (the unreachable workshop alone when it can't be reached).</summary>
	public List<PicassoServiceState> Troubled => _troubled;

	/// <summary>The lines shown (at most <see cref="MostLines"/>).</summary>
	public List<PicassoServiceState> Lines { get; private set; } = new List<PicassoServiceState>();

	/// <summary>Services in trouble beyond the lines shown.</summary>
	public int More { get; private set; }

	/// <summary>"down", "degraded", or "" when everything is ok.</summary>
	public string Worst { get; private set; } = "";

	/// <summary>What is shown, as text: changes whenever a service's state does ("" when all is ok).</summary>
	public string Key { get; private set; } = "";

	/// <summary>Counts changes to what is shown (the panel rebuilds its lines when it moves).</summary>
	public int Version { get; private set; }

	/// <summary>Whether the notice shows: something in trouble, and not dismissed as it is.</summary>
	public bool Shown => Key != "" && Key != _dismissed;

	/// <summary>Whether the last two asks went unanswered.</summary>
	public bool CantReach => _misses >= 2;

	/// <summary>"and 1 more" / "and 2 more", or "" when every service in trouble has its line.</summary>
	public string MoreText => More > 0 ? "and " + More + " more" : "";

	/// <summary>The menu opened: ask at once.</summary>
	public void Opened( double now )
	{
		Open = true;
		_asking = false;
		_nextAt = now;
	}

	/// <summary>The menu closed: no more asking; an answer still on its way is ignored.</summary>
	public void Closed()
	{
		Open = false;
		_asking = false;
	}

	/// <summary>Whether it is time to ask.</summary>
	public bool Due( double now ) => Open && !_offline && !_asking && now >= _nextAt;

	/// <summary>
	/// The shared offline state (<see cref="PicassoCloudReach"/>): offline shows the unreachable line at once and asks
	/// nothing itself (the workshop's own checks do); back online asks at once.
	/// </summary>
	public void Offline( bool offline, double now )
	{
		if ( offline == _offline ) return;
		_offline = offline;
		_asking = false;
		var troubled = new List<PicassoServiceState>();
		if ( offline )
		{
			_misses = Math.Max( _misses, 2 );
			troubled.Add( Away() );
		}
		else
		{
			_misses = 0;
			_nextAt = now;
		}
		Show( troubled );
	}

	static PicassoServiceState Away()
	{
		var away = new PicassoServiceState();
		away.Name = "Workshop";
		away.State = "down";
		away.Message = Unreachable;
		return away;
	}

	/// <summary>A question went out.</summary>
	public void Asked()
	{
		_asking = true;
	}

	/// <summary>The answer came (null: none came, or it couldn't be read).</summary>
	public void Heard( PicassoServiceStatusReply reply, double now )
	{
		if ( !Open ) return;
		_asking = false;
		var troubled = new List<PicassoServiceState>();
		if ( reply is null || !reply.Ok )
		{
			_misses++;
			_nextAt = now + (_misses == 1 ? RetrySeconds : PollSeconds);
			// One miss may be a blip: what was known stays until the second
			if ( !CantReach ) return;
			troubled.Add( Away() );
		}
		else
		{
			_misses = 0;
			_nextAt = now + PollSeconds;
			foreach ( var service in reply.Services ?? new List<PicassoServiceState>() )
				if ( service is not null && service.State == "down" ) troubled.Add( service );
			foreach ( var service in reply.Services ?? new List<PicassoServiceState>() )
				if ( service is not null && service.State == "degraded" ) troubled.Add( service );
		}
		Show( troubled );
	}

	/// <summary>Hides the notice until what it says changes.</summary>
	public void Dismiss()
	{
		_dismissed = Key;
		Version++;
	}

	void Show( List<PicassoServiceState> troubled )
	{
		var key = "";
		foreach ( var service in troubled ) key += service.Name + ":" + service.State + ":" + service.Message + "|";
		_troubled = troubled;
		if ( key == Key ) return;
		Key = key;
		// Everything recovered: the next trouble shows again, even if it is the same as the one dismissed
		if ( key == "" ) _dismissed = "";
		Worst = troubled.Count == 0 ? "" : troubled[0].State;
		var lines = new List<PicassoServiceState>();
		for ( int i = 0; i < troubled.Count && i < MostLines; i++ ) lines.Add( troubled[i] );
		Lines = lines;
		More = troubled.Count - lines.Count;
		Version++;
	}
}
