/// <summary>
/// The admin feature's line to the workshop, on every machine: it makes the workshop ask the server rules
/// (<see cref="PicassoAdminWorkshopPolicy"/>) who may publish, vote, report and fetch, and which cloud workshop to use
/// (the host's synced rules); on the host it serves the host-kept workshop's moderation screens: the shares players
/// reported, restoring or deleting one, blocking one with every copy, hiding an author's
/// work by their shares' fingerprints. Kept apart from <see cref="PicassoServerRulesSystem"/> so the rules every other
/// feature asks keep working while the workshop's scripts are being changed.
/// </summary>
public sealed class PicassoAdminWorkshop : GameObjectSystem
{
	// How often the host checks the workshop asks the rules (a reload or a new host replaces its policy)
	const float CheckSeconds = 1f;

	float _checkedAt = -100f;

	public PicassoAdminWorkshop( Scene scene ) : base( scene )
	{
		// Only in a game's scene: a reload in the editor can't carry a script listener across
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Install, "PicassoAdminWorkshop" );
	}

	PicassoWorkshopSystem Workshop => Scene.GetSystem<PicassoWorkshopSystem>();
	PicassoServerRulesSystem Rules => Scene.GetSystem<PicassoServerRulesSystem>();

	void Install()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene || RealTime.Now - _checkedAt < CheckSeconds ) return;
		_checkedAt = RealTime.Now;
		var workshop = Workshop;
		var rules = Rules;
		// On every machine: the host's workshop asks it; in the cloud every player's game asks it (the synced rules)
		if ( workshop is null || rules is null || workshop.Policy is PicassoAdminWorkshopPolicy ) return;
		workshop.Policy = new PicassoAdminWorkshopPolicy( rules );
	}

	/// <summary>Every share with reports or held back, most reported first (copies, items left out); empty off the host.</summary>
	public List<PicassoShare> Reported()
	{
		var workshop = Workshop;
		var flagged = workshop is null ? new List<PicassoShare>() : workshop.HostReported();
		// Most reported first, ties in the workshop's order (List.Sort's lambda can't be typed in a script)
		var shares = new List<PicassoShare>();
		foreach ( var share in flagged )
		{
			if ( share is null ) continue;
			var at = 0;
			while ( at < shares.Count && shares[at].Reported >= share.Reported ) at++;
			shares.Insert( at, share );
		}
		return shares;
	}

	/// <summary>Clears a reported share's reports and lists it again.</summary>
	public void Restore( PicassoShare share )
	{
		var workshop = Workshop;
		if ( share is null || workshop is null || !Rules.IsHost ) return;
		workshop.HostRestore( share.Id );
		Rules.Note( "Restored share", share.Name, share.Reported + " reports cleared" );
	}

	/// <summary>Deletes a share from the workshop for good (copies players kept stay theirs; block it to hide those).</summary>
	public void Remove( PicassoShare share )
	{
		var workshop = Workshop;
		if ( share is null || workshop is null || !Rules.IsHost ) return;
		workshop.HostRemove( share.Id );
		Rules.Note( "Deleted share", share.Name, "by " + share.AuthorName );
	}

	/// <summary>Blocks a share and every copy of it (by its fingerprint), for everyone, for <paramref name="duration"/>.</summary>
	public void Block( PicassoShare share, string duration )
	{
		if ( share is null || string.IsNullOrEmpty( share.Fingerprint ) ) return;
		Rules.Edits.BlockItem( share.Kind, share.Fingerprint, share.Name, share.Author, "", "", duration );
	}

	/// <summary>
	/// Hides and forbids the author's work of <paramref name="kinds"/> (empty: every kind) for
	/// <paramref name="duration"/>, with their shares' fingerprints so copies anyone wears hide too.
	/// </summary>
	public void HideAuthor( string author, string name, List<string> kinds, string duration )
	{
		var workshop = Workshop;
		var copies = new List<PicassoAdminBlock>();
		var shares = workshop is null ? new List<PicassoShare>() : workshop.HostSharesBy( author );
		foreach ( var share in shares )
		{
			if ( share is null || string.IsNullOrEmpty( share.Fingerprint ) ) continue;
			var copy = new PicassoAdminBlock();
			copy.Kind = share.Kind;
			copy.Key = share.Fingerprint;
			copy.Name = share.Name;
			copy.Author = author;
			copies.Add( copy );
		}
		Rules.Edits.FilterAuthor( author, name, kinds, duration, copies );
	}
}
