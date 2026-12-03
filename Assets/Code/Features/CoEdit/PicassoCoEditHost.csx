/// <summary>
/// The host's side of co-editing. Every request is metered per connection (requests 10 a second after 20; invites 6
/// a minute; edits 20 a second after 40; cursors 15 a second), then checked: only the owner invites and removes, the
/// invited player must stand within <see cref="PicassoCoEditRules.Reach"/> when invited and when accepting, invites
/// end after a minute, at most three guests, a player is a guest in one session at a time, a guest's edit must be
/// from a guest of that owner, of a safe kind and size, and on a part nobody else holds. Edits go to the owner's
/// machine only, which applies them as its own. Sessions end when their owner leaves; guests who leave are taken out.
/// </summary>
public sealed class PicassoCoEditHost
{
	PicassoCoEditSystem _system;
	PicassoTokenBuckets _requests = new PicassoTokenBuckets( 10f, 20f );
	PicassoTokenBuckets _invites = new PicassoTokenBuckets( 0.1f, 6f );
	PicassoTokenBuckets _edits = new PicassoTokenBuckets( 20f, 40f );
	PicassoTokenBuckets _cursors = new PicassoTokenBuckets( 15f, 15f );
	PicassoCoEditSessions _sessions = new PicassoCoEditSessions();
	HashSet<string> _simulated = new HashSet<string>();
	bool _started;
	bool _dirty;
	float _checkedAt;

	public PicassoCoEditHost( PicassoCoEditSystem system )
	{
		_system = system;
	}

	/// <summary>The sessions as the host keeps them.</summary>
	public PicassoCoEditSessions Sessions => _sessions;

	/// <summary>Requests and edits dropped by the meter, and refused by the checks (for probes).</summary>
	public int Dropped { get; private set; }
	public int Refused { get; private set; }
	public int Delivered { get; private set; }

	public static long Now() => System.DateTime.UtcNow.Ticks / 10000000;

	public void Tick( float now )
	{
		var net = _system.Net;
		if ( net is null ) return;
		if ( !_started )
		{
			_started = true;
			_sessions = PicassoCoEditSessions.Read( net.Sessions ?? "" );
			_dirty = true;
		}
		if ( now - _checkedAt >= 1f )
		{
			_checkedAt = now;
			var clock = Now();
			net.Clock = clock;
			var connected = new HashSet<string>();
			foreach ( var c in Connection.All ) connected.Add( c.SteamId.ToString() );
			if ( Connection.Local is not null ) connected.Add( Connection.Local.SteamId.ToString() );
			foreach ( var steam in _simulated ) connected.Add( steam );
			for ( int i = _sessions.All.Count - 1; i >= 0; i-- )
			{
				var s = _sessions.All[i];
				if ( !connected.Contains( s.Owner ) )
				{
					_sessions.All.RemoveAt( i );
					_dirty = true;
					continue;
				}
				for ( int g = s.Guests.Count - 1; g >= 0; g-- )
				{
					if ( connected.Contains( s.Guests[g] ) ) continue;
					s.Remove( s.Guests[g] );
					_dirty = true;
				}
				if ( s.Prune( clock ) ) _dirty = true;
				if ( s.IsEmpty )
				{
					_sessions.All.RemoveAt( i );
					_dirty = true;
				}
			}
			_requests.Prune( now );
			_invites.Prune( now );
			_edits.Prune( now );
			_cursors.Prune( now );
		}
		if ( !_dirty ) return;
		_dirty = false;
		net.Sessions = _sessions.Write();
	}

	// ---- Requests

	public void Receive( Connection caller, string text )
	{
		if ( caller is null || !_system.IsHost ) return;
		if ( !caller.IsHost && !_requests.Take( caller.Id.ToString(), RealTime.Now ) )
		{
			Dropped++;
			return;
		}
		if ( string.IsNullOrEmpty( text ) || text.Length > 400 )
		{
			Dropped++;
			return;
		}
		var f = PicassoSceneText.Fields( text );
		var serial = (int)PicassoSceneText.Whole( PicassoSceneText.Get( f, "s" ), 0 );
		var answer = Handle( caller, caller.SteamId.ToString(), caller.DisplayName ?? "", f );
		if ( answer.StartsWith( "r=no" ) ) Refused++;
		else _dirty = true;
		Reply( caller, serial, answer );
	}

	void Reply( Connection to, int serial, string text )
	{
		if ( !Networking.IsActive || (Connection.Local is not null && to.Id == Connection.Local.Id) )
		{
			_system.Settle( serial, text );
			return;
		}
		var net = _system.Net;
		if ( net is null ) return;
		using ( Rpc.FilterInclude( to ) ) net.Answer( serial, text );
	}

	static string Ok() => "r=ok;";
	static string No( string why ) => "r=no;t=" + PicassoSceneText.Escape( why ) + ";";

	/// <summary>
	/// Probes only (one editor is one player): request <paramref name="text"/> as a simulated player
	/// <paramref name="steam"/> with no connection. The same checks run, except those that need a connection (where
	/// they stand, the server's rules); an invite may name a simulated player. Returns the answer record.
	/// </summary>
	public string Simulate( string steam, string name, string text )
	{
		if ( !_system.IsHost || !PicassoSceneShare.IsSteam( steam ) ) return No( "Host only." );
		_simulated.Add( steam );
		var answer = Handle( null, steam, name, PicassoSceneText.Fields( text ?? "" ) );
		if ( answer.StartsWith( "r=no" ) ) Refused++;
		else _dirty = true;
		return answer;
	}

	/// <summary>Probes only: forgets the simulated players (they count as gone at the next second).</summary>
	public void EndSimulation() => _simulated.Clear();

	/// <summary>Probes only: a simulated guest's edit (the same checks and delivery as <see cref="Edit"/>); true when delivered.</summary>
	public bool SimulateEdit( string steam, string name, string owner, string kind, string part, string payload ) => EditAs( steam, name, owner, kind, part, payload );

	// caller is null for a simulated player (probes)
	string Handle( Connection caller, string me, string name, Dictionary<string, string> f )
	{
		var op = PicassoSceneText.Get( f, "op" );
		var now = Now();
		if ( op == "invite" )
		{
			var feature = PicassoSceneText.Get( f, "f" );
			if ( !PicassoCoEditRules.IsFeature( feature ) ) return No( "This can't be shared." );
			var rules = _system.Scene.GetSystem<PicassoServerRulesSystem>();
			var refusal = rules is null || caller is null ? "" : rules.Refusal( "coedit", caller );
			if ( refusal != "" ) return No( refusal );
			if ( _sessions.GuestIn( me ) is not null ) return No( "Leave the session you're in first." );
			var to = PicassoSceneText.Get( f, "to" );
			var target = ConnectionOf( to );
			if ( caller is not null )
			{
				if ( target is null || target.Id == caller.Id ) return No( "This player isn't here." );
				if ( !Near( caller, target ) ) return No( "Stand nearer to them to invite them." );
				if ( !caller.IsHost && !_invites.Take( caller.Id.ToString(), RealTime.Now ) ) return No( "You're inviting too often. Wait a minute." );
			}
			else if ( !PicassoSceneShare.IsSteam( to ) ) return No( "This player isn't here." );
			var s = _sessions.Of( me );
			if ( s is null )
			{
				if ( _sessions.All.Count >= PicassoCoEditRules.MostSessions ) return No( "Too many people are editing together right now." );
				s = new PicassoCoEditSession();
				s.Owner = me;
				_sessions.All.Add( s );
			}
			s.OwnerName = PicassoCoEditRules.CleanName( name );
			if ( s.Feature != feature && s.Guests.Count > 0 ) return No( "End your session in " + s.Feature + " first." );
			s.Feature = feature;
			var why = s.Invite( to, target is null ? "Guest" : target.DisplayName ?? "", now );
			if ( why != "" ) return No( why );
			var net = _system.Net;
			if ( net is not null && target is not null )
			{
				if ( Connection.Local is not null && target.Id == Connection.Local.Id ) _system.InviteHeard( null, me, s.OwnerName, feature );
				else using ( Rpc.FilterInclude( target ) ) net.Invited( me, s.OwnerName, feature );
			}
			return Ok();
		}
		if ( op == "accept" )
		{
			var s = _sessions.Of( PicassoSceneText.Get( f, "o" ) );
			if ( s is null ) return No( "This invite has ended. Ask for a new one." );
			if ( _sessions.GuestIn( me ) is not null ) return No( "Leave the session you're in first." );
			var mine = _sessions.Of( me );
			if ( mine is not null && mine.Guests.Count > 0 ) return No( "End your own session first." );
			var owner = ConnectionOf( s.Owner );
			if ( caller is not null && (owner is null || !Near( caller, owner )) ) return No( "Stand nearer to " + (s.OwnerName == "" ? "them" : s.OwnerName) + " to edit with them." );
			var why = s.Accept( me, name, now );
			return why == "" ? Ok() : No( why );
		}
		if ( op == "decline" )
		{
			var s = _sessions.Of( PicassoSceneText.Get( f, "o" ) );
			if ( s is not null ) s.Decline( me );
			return Ok();
		}
		if ( op == "remove" )
		{
			var s = _sessions.Of( me );
			if ( s is not null ) s.Remove( PicassoSceneText.Get( f, "g" ) );
			return Ok();
		}
		if ( op == "leave" )
		{
			var s = _sessions.GuestIn( me );
			if ( s is not null ) s.Remove( me );
			return Ok();
		}
		if ( op == "end" )
		{
			var s = _sessions.Of( me );
			if ( s is not null ) _sessions.All.Remove( s );
			return Ok();
		}
		if ( op == "lock" || op == "unlock" )
		{
			var part = PicassoCoEditRules.CleanPart( PicassoSceneText.Get( f, "p" ) );
			var s = _sessions.GuestIn( me ) ?? _sessions.Of( me );
			if ( s is null || part == "" ) return No( "You aren't editing with anyone." );
			if ( op == "unlock" )
			{
				s.Unlock( part, me );
				return Ok();
			}
			var why = s.Lock( part, me, now );
			return why == "" ? Ok() : No( why );
		}
		return No( "Unknown request." );
	}

	// ---- Edits

	/// <summary>A guest's edit: checked, then handed to the owner's machine only.</summary>
	public void Edit( Connection caller, string owner, string kind, string part, string payload )
	{
		if ( caller is null || !_system.IsHost ) return;
		if ( !caller.IsHost && !_edits.Take( caller.Id.ToString(), RealTime.Now ) )
		{
			Dropped++;
			return;
		}
		EditAs( caller.SteamId.ToString(), caller.DisplayName ?? "", owner, kind, part, payload );
	}

	bool EditAs( string me, string name, string owner, string kind, string part, string payload )
	{
		var s = _sessions.Of( owner ?? "" );
		payload = payload ?? "";
		part = part ?? "";
		var cleanPart = part == "" ? "" : PicassoCoEditRules.CleanPart( part );
		if ( s is null || !s.Guests.Contains( me ) || !PicassoCoEditRules.SafeKind( kind ) || payload.Length > PicassoCoEditRules.MostPayload || (part != "" && cleanPart == "") )
		{
			Refused++;
			return false;
		}
		if ( cleanPart != "" )
		{
			var holder = s.HolderOf( cleanPart, Now() );
			if ( holder != "" && holder != me )
			{
				Refused++;
				return false;
			}
		}
		var to = ConnectionOf( owner );
		if ( to is null ) return false;
		Delivered++;
		if ( Connection.Local is not null && to.Id == Connection.Local.Id )
		{
			_system.Delivered( null, me, name, s.Feature, kind, cleanPart, payload );
			return true;
		}
		var net = _system.Net;
		if ( net is null ) return false;
		using ( Rpc.FilterInclude( to ) ) net.Deliver( me, name, s.Feature, kind, cleanPart, payload );
		return true;
	}

	/// <summary>A member's cursor: metered, relayed to the other members of their session only.</summary>
	public void Cursor( PicassoCoEditNet net, Connection caller, Vector3 at, string part )
	{
		if ( caller is null || !_system.IsHost || net is null || !net.IsValid() ) return;
		if ( !caller.IsHost && !_cursors.Take( caller.Id.ToString(), RealTime.Now ) ) return;
		if ( float.IsNaN( at.x + at.y + at.z ) || float.IsInfinity( at.x + at.y + at.z ) || at.Length > 65536f ) return;
		var me = caller.SteamId.ToString();
		var s = _sessions.GuestIn( me ) ?? _sessions.Of( me );
		if ( s is null || s.IsEmpty ) return;
		part = PicassoCoEditRules.CleanPart( part ?? "" );
		var members = new HashSet<string>();
		members.Add( s.Owner );
		foreach ( var g in s.Guests ) members.Add( g );
		members.Remove( me );
		if ( Connection.Local is not null && members.Contains( Connection.Local.SteamId.ToString() ) ) _system.CursorHeard( null, me, caller.DisplayName ?? "", at, part );
		// One targeted send per other member (at most three): Breen can't hand Rpc.FilterInclude a Predicate
		var name = caller.DisplayName ?? "";
		foreach ( var c in Connection.All )
		{
			if ( c.IsHost || !members.Contains( c.SteamId.ToString() ) ) continue;
			using ( Rpc.FilterInclude( c ) ) net.CursorRelay( me, name, at, part );
		}
	}

	// ---- Helpers

	static Connection ConnectionOf( string steam )
	{
		if ( string.IsNullOrEmpty( steam ) ) return null;
		if ( Connection.Local is not null && Connection.Local.SteamId.ToString() == steam ) return Connection.Local;
		foreach ( var c in Connection.All )
			if ( c.SteamId.ToString() == steam ) return c;
		return null;
	}

	// Whether two players' bodies stand within reach (either without a body: refused)
	bool Near( Connection a, Connection b )
	{
		var pa = BodyOf( a );
		var pb = BodyOf( b );
		return pa is not null && pb is not null && (pa.WorldPosition - pb.WorldPosition).Length <= PicassoCoEditRules.Reach;
	}

	PlayerController BodyOf( Connection c )
	{
		foreach ( var p in _system.Scene.GetAllComponents<PlayerController>() )
			if ( p.Network.Owner is not null && p.Network.Owner.Id == c.Id ) return p;
		return null;
	}
}
