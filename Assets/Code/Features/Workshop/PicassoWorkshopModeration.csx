/// <summary>
/// The host's moderation of the workshop, owned by <see cref="PicassoWorkshopHost"/>:
/// - reports: one per player per share (never on one's own, nor on a share that isn't listed), with a reason; at most 5
///   in 10 minutes and 20 a day per player;
/// - holding: a share is held (hidden from everyone but its author and the host) once <see cref="PicassoShareTally.ShouldHold"/>
///   says so with the policy's number of reporters; held for the policy's hours of the host's running time (24 by
///   default) it is deleted; the author's first edit clears its reports (see <see cref="PicassoWorkshopHost.Edit"/>);
/// - the host's own view and actions for the server-rules page: restore, remove, the shares to look at.
/// </summary>
public sealed class PicassoWorkshopModeration
{
	// Held time is counted (and saved) this often
	const double TickSeconds = 10.0;

	PicassoShareRules _rules = new PicassoShareRules();
	PicassoWorkshopLibrary _library;
	PicassoShareLimiter _reports;
	PicassoShareLimiter _dailyReports;
	double _lastTick = -1;

	public PicassoWorkshopModeration( PicassoWorkshopLibrary library )
	{
		_library = library;
		_reports = _rules.ReportLimiter();
		_dailyReports = _rules.DailyReportLimiter();
	}

	/// <summary><paramref name="caller"/> reports share <paramref name="id"/> for <paramref name="reason"/>.</summary>
	public void Report( PicassoWorkshopNet net, PicassoWorkshopPolicy policy, string id, string reason, Connection caller )
	{
		if ( caller is null ) return;
		var reporter = caller.SteamId.ToString();
		var refusal = policy.Refusal( "report", caller );
		if ( refusal != "" )
		{
			net.Answered( reporter, refusal );
			return;
		}
		var now = RealTime.Now;
		if ( !_reports.Allows( reporter, now ) || !_dailyReports.Allows( reporter, now ) )
		{
			net.Answered( reporter, "You've reported a lot lately: wait a while." );
			return;
		}

		var share = _library.Find( id );
		if ( share is null || !share.IsListed() ) return;
		if ( share.Author == reporter )
		{
			net.Answered( reporter, "You can't report your own." );
			return;
		}
		if ( !_rules.IsReason( reason ) ) return;
		if ( !_library.Tally.Report( share, reporter, reason, System.DateTime.UtcNow.Ticks ) )
		{
			net.Answered( reporter, "You've reported that already." );
			return;
		}

		if ( _library.Tally.ShouldHold( share.Id, policy.ReportsToHold() ) )
		{
			share.Held = true;
			share.HeldSeconds = 0;
			net.Unlisted( share.Id );
		}
		_library.Save();
		net.Answered( reporter, "Thanks: “" + share.Name + "” is reported." );
	}

	/// <summary>Each frame on the host: counts held shares' time, deletes those held too long.</summary>
	public void Tick( PicassoWorkshopNet net, PicassoWorkshopPolicy policy, double now )
	{
		if ( !_library.Loaded ) return;
		if ( _lastTick < 0 ) _lastTick = now;
		if ( now - _lastTick < TickSeconds ) return;

		var elapsed = now - _lastTick;
		_lastTick = now;
		var limit = policy.HeldHours() * 3600.0;
		var any = false;
		var shares = _library.Shares;
		for ( int i = shares.Count - 1; i >= 0; i-- )
		{
			var share = shares[i];
			if ( !share.Held ) continue;
			any = true;
			share.HeldSeconds += elapsed;
			if ( limit <= 0 || share.HeldSeconds < limit ) continue;

			var gone = share.Id;
			_library.Remove( gone );
			if ( net is not null && net.IsValid() ) net.Removed( gone );
		}
		if ( any ) _library.SaveSoon( now );
	}

	/// <summary>The host restores share <paramref name="id"/>: its reports cleared, listed again (unless its author unpublished it).</summary>
	public void Restore( PicassoWorkshopNet net, string id )
	{
		var share = _library.Find( id );
		if ( share is null ) return;
		_library.Tally.ClearReports( share );
		share.Held = false;
		share.HeldSeconds = 0;
		_library.Save();
		PicassoWorkshopHost.Announce( net, share );
	}

	/// <summary>The host deletes share <paramref name="id"/> for good.</summary>
	public void Remove( PicassoWorkshopNet net, string id )
	{
		if ( _library.Find( id ) is null ) return;
		_library.Remove( id );
		if ( net is not null && net.IsValid() ) net.Removed( id );
	}

	/// <summary>Copies (no items) of every share with reports or not listed, for the host's moderation.</summary>
	public List<PicassoShare> Flagged()
	{
		var found = new List<PicassoShare>();
		foreach ( var share in _library.Shares )
			if ( share.Reported > 0 || !share.IsListed() ) found.Add( Copy( share ) );
		return found;
	}

	/// <summary>Copies (no items) of every share by <paramref name="author"/>.</summary>
	public List<PicassoShare> By( string author )
	{
		var found = new List<PicassoShare>();
		foreach ( var share in _library.Shares )
			if ( share.Author == author ) found.Add( Copy( share ) );
		return found;
	}

	/// <summary>How many reported share <paramref name="id"/> for each reason, in words ("3 spam, 1 broken").</summary>
	public string Reasons( string id )
	{
		var text = "";
		foreach ( var reason in _rules.ReportReasons )
		{
			var count = _library.Tally.ReportsFor( id, reason );
			if ( count > 0 ) text = (text == "" ? "" : text + ", ") + count + " " + reason;
		}
		return text;
	}

	static PicassoShare Copy( PicassoShare share )
	{
		var copy = share.Listing( true );
		copy.Fingerprint = share.Fingerprint;
		copy.HeldSeconds = share.HeldSeconds;
		copy.ReportsCleared = share.ReportsCleared;
		return copy;
	}
}
