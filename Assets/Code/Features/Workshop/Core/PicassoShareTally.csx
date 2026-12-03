/// <summary>
/// The host's vote, report and use tables, by share id, apart from the shares themselves (a share keeps only the counts):
/// - votes: one per player per share; a new one replaces theirs, the same one again (or 0) takes it back;
/// - reports: one per player per share;
/// - uses (Wear, Use, Keep a copy): one per player per share, never the author's;
/// - a share's trend: each vote and use of the last 7 days, up 1 or down -1 (a use counts as up), weighted from 1
///   (now) to 0 (7 days ago);
/// - whether a share is to be held after reports: at least the policy's number of players reported it (5 by default),
///   and they are at least 20% of everyone who voted on or reported it (each player once), so a popular share needs more.
/// Times are UTC ticks of the host's clock. Engine-free.
/// </summary>
public sealed class PicassoShareTally
{
	const long TicksPerSecond = 10000000L;
	const double TrendSeconds = 7 * 86400.0;
	const double ReportersShare = 0.2;

	Dictionary<string, List<PicassoShareVote>> _votes = new Dictionary<string, List<PicassoShareVote>>();
	Dictionary<string, List<PicassoShareReport>> _reports = new Dictionary<string, List<PicassoShareReport>>();
	Dictionary<string, List<PicassoShareUse>> _uses = new Dictionary<string, List<PicassoShareUse>>();
	List<PicassoShareVote> _noVotes = new List<PicassoShareVote>();
	List<PicassoShareReport> _noReports = new List<PicassoShareReport>();
	List<PicassoShareUse> _noUses = new List<PicassoShareUse>();

	/// <summary>Takes the saved tables (rows naming shares not in <paramref name="shares"/> are dropped).</summary>
	public void Load( List<PicassoShareVote> votes, List<PicassoShareReport> reports, List<PicassoShareUse> uses, List<PicassoShare> shares )
	{
		_votes.Clear();
		_reports.Clear();
		_uses.Clear();
		var known = new HashSet<string>();
		foreach ( var share in shares ) known.Add( share.Id );
		if ( votes is not null )
			foreach ( var vote in votes )
				if ( vote is not null && known.Contains( vote.Share ) ) VotesOf( vote.Share, true ).Add( vote );
		if ( reports is not null )
			foreach ( var report in reports )
				if ( report is not null && known.Contains( report.Share ) ) ReportsOf( report.Share, true ).Add( report );
		if ( uses is not null )
			foreach ( var use in uses )
				if ( use is not null && known.Contains( use.Share ) && !HasUsed( use.Share, use.User ) ) UsesOf( use.Share, true ).Add( use );
	}

	/// <summary>Every use, to save.</summary>
	public List<PicassoShareUse> AllUses()
	{
		var all = new List<PicassoShareUse>();
		foreach ( var uses in _uses.Values ) all.AddRange( uses );
		return all;
	}

	/// <summary>Whether <paramref name="user"/> has used share <paramref name="id"/>.</summary>
	public bool HasUsed( string id, string user )
	{
		foreach ( var use in UsesOf( id, false ) )
			if ( use.User == user ) return true;
		return false;
	}

	/// <summary>
	/// <paramref name="user"/> uses <paramref name="share"/> at <paramref name="now"/>: counted once, never its author's;
	/// updates its count and trend. False when nothing changed.
	/// </summary>
	public bool Use( PicassoShare share, string user, long now )
	{
		if ( share.Author == user || HasUsed( share.Id, user ) ) return false;
		var use = new PicassoShareUse();
		use.Share = share.Id;
		use.User = user;
		use.At = now;
		UsesOf( share.Id, true ).Add( use );
		Count( share, now );
		return true;
	}

	/// <summary>Every vote, to save.</summary>
	public List<PicassoShareVote> AllVotes()
	{
		var all = new List<PicassoShareVote>();
		foreach ( var votes in _votes.Values ) all.AddRange( votes );
		return all;
	}

	/// <summary>Every report, to save.</summary>
	public List<PicassoShareReport> AllReports()
	{
		var all = new List<PicassoShareReport>();
		foreach ( var reports in _reports.Values ) all.AddRange( reports );
		return all;
	}

	/// <summary><paramref name="voter"/>'s vote on share <paramref name="id"/>: 1 up, -1 down, 0 none.</summary>
	public int VoteOf( string id, string voter )
	{
		foreach ( var vote in VotesOf( id, false ) )
			if ( vote.Voter == voter ) return vote.Value;
		return 0;
	}

	/// <summary>
	/// <paramref name="voter"/> votes on <paramref name="share"/> up (above 0) or down (below 0) at <paramref name="now"/>;
	/// the same vote again, or 0, takes theirs back. Updates the share's counts and trend; false when nothing changed.
	/// </summary>
	public bool Cast( PicassoShare share, string voter, int vote, long now )
	{
		var was = VoteOf( share.Id, voter );
		var value = vote > 0 ? 1 : vote < 0 ? -1 : 0;
		if ( value == was ) value = 0;
		if ( value == was ) return false;

		var votes = VotesOf( share.Id, true );
		for ( int i = votes.Count - 1; i >= 0; i-- )
			if ( votes[i].Voter == voter ) votes.RemoveAt( i );
		if ( value != 0 )
		{
			var cast = new PicassoShareVote();
			cast.Share = share.Id;
			cast.Voter = voter;
			cast.Value = value;
			cast.At = now;
			votes.Add( cast );
		}
		Count( share, now );
		return true;
	}

	/// <summary>Whether <paramref name="reporter"/> has reported share <paramref name="id"/>.</summary>
	public bool HasReported( string id, string reporter )
	{
		foreach ( var report in ReportsOf( id, false ) )
			if ( report.Reporter == reporter ) return true;
		return false;
	}

	/// <summary><paramref name="reporter"/> reports <paramref name="share"/>; false when they had already.</summary>
	public bool Report( PicassoShare share, string reporter, string reason, long now )
	{
		if ( HasReported( share.Id, reporter ) ) return false;
		var report = new PicassoShareReport();
		report.Share = share.Id;
		report.Reporter = reporter;
		report.Reason = reason;
		report.At = now;
		ReportsOf( share.Id, true ).Add( report );
		share.Reported = ReportsOf( share.Id, false ).Count;
		return true;
	}

	/// <summary>Takes back every report of <paramref name="share"/>.</summary>
	public void ClearReports( PicassoShare share )
	{
		_reports.Remove( share.Id );
		share.Reported = 0;
	}

	/// <summary>How many reported share <paramref name="id"/> for <paramref name="reason"/>.</summary>
	public int ReportsFor( string id, string reason )
	{
		var count = 0;
		foreach ( var report in ReportsOf( id, false ) )
			if ( report.Reason == reason ) count++;
		return count;
	}

	/// <summary>Forgets share <paramref name="id"/>'s votes, reports and uses (it was deleted).</summary>
	public void Forget( string id )
	{
		_votes.Remove( id );
		_reports.Remove( id );
		_uses.Remove( id );
	}

	/// <summary>Sets <paramref name="share"/>'s ups, downs, uses, trend (at <paramref name="now"/>) and report count from the tables.</summary>
	public void Count( PicassoShare share, long now )
	{
		var ups = 0;
		var downs = 0;
		var trend = 0.0;
		foreach ( var vote in VotesOf( share.Id, false ) )
		{
			if ( vote.Value > 0 ) ups++;
			else downs++;
			trend += vote.Value * Recent( now, vote.At );
		}
		var uses = UsesOf( share.Id, false );
		foreach ( var use in uses ) trend += Recent( now, use.At );
		share.Ups = ups;
		share.Downs = downs;
		share.Uses = uses.Count;
		share.Trend = (float)trend;
		share.Reported = ReportsOf( share.Id, false ).Count;
	}

	// How much something done at <paramref name="at"/> counts towards the trend at <paramref name="now"/>: 1 now, 0 a week ago
	static double Recent( long now, long at )
	{
		var age = (now - at) / (double)TicksPerSecond;
		if ( age < 0 ) age = 0;
		return age < TrendSeconds ? 1.0 - age / TrendSeconds : 0.0;
	}

	/// <summary>Whether share <paramref name="id"/> is to be held: at least <paramref name="reportersToHold"/> reporters, 20% of its voters and reporters.</summary>
	public bool ShouldHold( string id, int reportersToHold )
	{
		var reports = ReportsOf( id, false );
		var reporters = reports.Count;
		if ( reporters < reportersToHold ) return false;

		var everyone = reporters;
		foreach ( var vote in VotesOf( id, false ) )
			if ( !HasReported( id, vote.Voter ) ) everyone++;
		return reporters >= everyone * ReportersShare;
	}

	/// <summary>The shares <paramref name="voter"/> voted <paramref name="value"/> (1 or -1) on, by id.</summary>
	public List<string> VotedBy( string voter, int value )
	{
		var ids = new List<string>();
		foreach ( var votes in _votes.Values )
			foreach ( var vote in votes )
				if ( vote.Voter == voter && vote.Value == value ) ids.Add( vote.Share );
		return ids;
	}

	List<PicassoShareVote> VotesOf( string id, bool make )
	{
		if ( _votes.ContainsKey( id ) ) return _votes[id];
		if ( !make ) return _noVotes;
		var votes = new List<PicassoShareVote>();
		_votes[id] = votes;
		return votes;
	}

	List<PicassoShareReport> ReportsOf( string id, bool make )
	{
		if ( _reports.ContainsKey( id ) ) return _reports[id];
		if ( !make ) return _noReports;
		var reports = new List<PicassoShareReport>();
		_reports[id] = reports;
		return reports;
	}

	List<PicassoShareUse> UsesOf( string id, bool make )
	{
		if ( _uses.ContainsKey( id ) ) return _uses[id];
		if ( !make ) return _noUses;
		var uses = new List<PicassoShareUse>();
		_uses[id] = uses;
		return uses;
	}
}
