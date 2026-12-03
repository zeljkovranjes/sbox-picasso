/// <summary>
/// Engine-free checks of co-editing's sessions: invites end and are capped, only an invited player gets in, removing
/// takes a guest's locks, part locks name who holds them and lapse, and the synced text round-trips and refuses
/// strangers' and bad entries.
/// </summary>
public static class PicassoCoEditSessionTests
{
	const string Ann = "76561198000000001";
	const string Ben = "76561198000000002";
	const string Cid = "76561198000000003";
	const string Dee = "76561198000000004";
	const string Eve = "76561198000000005";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var s = new PicassoCoEditSession();
		s.Owner = Ann;
		s.OwnerName = "Ann";
		s.Feature = "paint";

		// Nobody gets in uninvited; an invite ends after a minute
		Flag( failures, "uninvited accept", s.Accept( Ben, "Ben", 100 ) != "", true );
		Flag( failures, "invite self", s.Invite( Ann, "Ann", 100 ) != "", true );
		Same( failures, "invite Ben", s.Invite( Ben, "Ben", 100 ), "" );
		Flag( failures, "late accept", s.Accept( Ben, "Ben", 100 + PicassoCoEditSession.InviteSeconds + 1 ) != "", true );
		Count( failures, "late accept used the invite", s.Invited.Count, 0 );
		s.Invite( Ben, "Ben", 200 );
		Same( failures, "accept in time", s.Accept( Ben, "Ben", 230 ), "" );
		Flag( failures, "Ben is a guest", s.IsMember( Ben ), true );
		Flag( failures, "invite a guest again", s.Invite( Ben, "Ben", 231 ) != "", true );

		// At most three guests and open invites together
		Same( failures, "invite Cid", s.Invite( Cid, "Cid", 240 ), "" );
		Same( failures, "invite Dee", s.Invite( Dee, "Dee", 240 ), "" );
		Flag( failures, "fourth refused", s.Invite( Eve, "Eve", 240 ) != "", true );
		Count( failures, "decline", RunDecline( s ), 1 );

		// Pruning drops ended invites
		Flag( failures, "prune changed", s.Prune( 240 + PicassoCoEditSession.InviteSeconds + 1 ), true );
		Count( failures, "invites gone", s.Invited.Count, 0 );

		// Locks: who holds a part, refusal names them, lapse, and only members
		Same( failures, "Ben locks torso", s.Lock( "torso", Ben, 300 ), "" );
		Same( failures, "holder", s.HolderOf( "torso", 301 ), Ben );
		Same( failures, "Ann refused", s.Lock( "torso", Ann, 301 ), "Ben is editing torso." );
		Flag( failures, "stranger refused", s.Lock( "legs", Eve, 301 ) != "", true );
		Same( failures, "lapsed", s.HolderOf( "torso", 300 + PicassoCoEditSession.LockSeconds + 1 ), "" );
		Same( failures, "Ann takes lapsed", s.Lock( "torso", Ann, 300 + PicassoCoEditSession.LockSeconds + 1 ), "" );
		Same( failures, "Ben locks head", s.Lock( "head", Ben, 320 ), "" );
		Same( failures, "unlock by other does nothing", RunUnlock( s, "head", Ann, 321 ), Ben );
		s.Remove( Ben );
		Flag( failures, "removed Ben", s.IsMember( Ben ), false );
		Same( failures, "removed Ben's locks", s.HolderOf( "head", 321 ), "" );

		// Text round trip, and a stranger's or a bad line refused or cleaned
		s.Invite( Ben, "Ben, the; |painter", 400 );
		s.Accept( Ben, "Ben, the; |painter", 401 );
		s.Invite( Cid, "Cid", 402 );
		s.Lock( "left arm", Ben, 403 );
		var sessions = new PicassoCoEditSessions();
		sessions.All.Add( s );
		var back = PicassoCoEditSessions.Read( sessions.Write() );
		Count( failures, "one session", back.All.Count, 1 );
		var r = back.Of( Ann );
		Flag( failures, "owner read", r is not null, true );
		if ( r is not null )
		{
			Same( failures, "feature", r.Feature, "paint" );
			Flag( failures, "guest", r.Guests.Count == 1 && r.Guests[0] == Ben, true );
			Flag( failures, "invite", r.Invited.Count == 1 && r.InviteEnds[0] == 402 + PicassoCoEditSession.InviteSeconds, true );
			Same( failures, "lock", r.HolderOf( "left arm", 404 ), Ben );
			Flag( failures, "guest in", back.GuestIn( Ben ) == r, true );
		}
		Count( failures, "bad feature", PicassoCoEditSessions.Read( "o=" + Ann + ";f=scenes;g=;i=;l=;" ).All.Count, 0 );
		Count( failures, "bad owner", PicassoCoEditSessions.Read( "o=abc;f=paint;g=;i=;l=;" ).All.Count, 0 );
		var odd = PicassoCoEditSessions.Read( "o=" + Ann + ";f=paint;g=" + Ben + ",Ben;i=;l=torso," + Eve + ",999|../x\\y," + Ben + ",999;" );
		Flag( failures, "stranger's lock dropped", odd.All.Count == 1 && odd.All[0].LockParts.Count == 0, true );
		Count( failures, "remove player ends own session", RunRemovePlayer( sessions ), 0 );

		// Rules
		Flag( failures, "kind ok", PicassoCoEditRules.SafeKind( "paint.stroke" ), true );
		Flag( failures, "kind bad", PicassoCoEditRules.SafeKind( "Paint Stroke" ), false );
		Same( failures, "part bad", PicassoCoEditRules.CleanPart( "a;b" ), "" );
		return failures;
	}

	static int RunDecline( PicassoCoEditSession s )
	{
		s.Decline( Cid );
		return s.Invited.Count;
	}

	static string RunUnlock( PicassoCoEditSession s, string part, string who, long now )
	{
		s.Unlock( part, who );
		return s.HolderOf( part, now );
	}

	static int RunRemovePlayer( PicassoCoEditSessions sessions )
	{
		sessions.RemovePlayer( Ann );
		return sessions.All.Count;
	}

	static void Same( List<string> failures, string what, string got, string wanted )
	{
		if ( got != wanted ) failures.Add( what + ": got '" + got + "', wanted '" + wanted + "'" );
	}

	static void Flag( List<string> failures, string what, bool got, bool wanted )
	{
		if ( got != wanted ) failures.Add( what + ": got " + got + ", wanted " + wanted );
	}

	static void Count( List<string> failures, string what, int got, int wanted )
	{
		if ( got != wanted ) failures.Add( what + ": got " + got + ", wanted " + wanted );
	}
}
