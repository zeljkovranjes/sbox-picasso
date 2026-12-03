/// <summary>
/// Editing your character together (GameObjectSystem on every machine, StartUpdate 11). Players edit alone by default;
/// the owner of a character invites one nearby player at a time into Paint, Dresser or Customize, the invited player
/// accepts or declines (or blocks the inviter), the owner removes guests or ends whenever they like, and leaving ends
/// a guest's part. Guests' edits go through the host to the owner's machine only, where the section applies them as
/// the owner's own (caps, undo and saving stay the owner's); everyone then sees the result through the character's
/// usual sync. While editing together each member sees the others' cursors and the part they hold.
///
/// Sections call: <see cref="Register"/> (once, the owner's apply), <see cref="Send"/> (a guest's edit),
/// <see cref="Lock"/>/<see cref="Unlock"/>/<see cref="HolderName"/> (parts), <see cref="Cursor"/> (where the mouse
/// meets the character), <see cref="TargetBody"/> (whose character this machine edits) and
/// <see cref="PicassoCoEditButton"/> in the workspace bar.
/// </summary>
public sealed class PicassoCoEditSystem : GameObjectSystem
{
	const float LookSeconds = 1f;
	const float InviteShowSeconds = 60f;
	const string BlockedKey = "coedit/blocked";

	PicassoCoEditNet _net;
	float _lookedAt = -10f;
	string _sessionsText = null;
	int _serial;
	Dictionary<int, System.Action<string>> _waiting = new Dictionary<int, System.Action<string>>();
	Dictionary<string, System.Action<PicassoCoEditEdit>> _appliers = new Dictionary<string, System.Action<PicassoCoEditEdit>>();
	GameObject _taggedOwner;
	PicassoMenu _menu;
	float _menuLookedAt = -10f;
	string _wasGuestOf = "";
	PicassoCoEditOverlay _overlay;
	float _invitesCheckedAt;

	public PicassoCoEditSystem( Scene scene ) : base( scene )
	{
		Host = new PicassoCoEditHost( this );
		Presence = new PicassoCoEditPresence( this );
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 11, Update, "PicassoCoEdit" );
	}

	public PicassoCoEditHost Host { get; private set; }
	public PicassoCoEditPresence Presence { get; private set; }

	/// <summary>Every session, as the host last sent them.</summary>
	public PicassoCoEditSessions Sessions { get; private set; } = new PicassoCoEditSessions();

	/// <summary>Goes up whenever <see cref="Sessions"/> or <see cref="Invites"/> changed (bars rebuild on it).</summary>
	public int Changes { get; private set; }

	/// <summary>Invites waiting for an answer from this player.</summary>
	public List<PicassoCoEditInvite> Invites { get; private set; } = new List<PicassoCoEditInvite>();

	/// <summary>Edits applied here (for probes).</summary>
	public int Applied { get; private set; }

	public bool IsHost => !Networking.IsActive || Networking.IsHost;
	public PicassoCoEditNet Net => _net is not null && _net.IsValid() ? _net : null;
	public string Me => Connection.Local is null ? "" : Connection.Local.SteamId.ToString();

	/// <summary>The session you run (with guests or invites), or null.</summary>
	public PicassoCoEditSession Mine => Sessions.Of( Me );

	/// <summary>The session you are a guest in, or null.</summary>
	public PicassoCoEditSession Joined => Sessions.GuestIn( Me );

	/// <summary>Whether you edit someone else's character now.</summary>
	public bool IsGuest => Joined is not null;

	/// <summary>The session you are in either way, or null.</summary>
	public PicassoCoEditSession Session => Joined ?? Mine;

	/// <summary>Whether you edit together with anyone now (a guest, or an owner with guests).</summary>
	public bool Together
	{
		get
		{
			var s = Session;
			return s is not null && s.Guests.Count > 0;
		}
	}

	/// <summary>The host's clock (whole seconds): what invite and lock ends count in.</summary>
	public long Clock => Net is not null && Net.Clock > 0 ? Net.Clock : PicassoCoEditHost.Now();

	void Update()
	{
		if ( !Game.IsPlaying || Scene != Game.ActiveScene ) return;
		var now = RealTime.Now;
		if ( Net is null && now - _lookedAt >= LookSeconds )
		{
			_lookedAt = now;
			FindNet();
		}
		var net = Net;
		if ( net is not null && (net.Sessions ?? "") != _sessionsText )
		{
			_sessionsText = net.Sessions ?? "";
			Sessions = PicassoCoEditSessions.Read( _sessionsText );
			Changes++;
			SessionsChanged();
		}
		if ( IsHost ) Host.Tick( now );
		if ( Invites.Count > 0 && now - _invitesCheckedAt >= 1f )
		{
			_invitesCheckedAt = now;
			PruneInvites();
		}
		for ( int i = Invites.Count - 1; i >= 0; i-- )
		{
			if ( now - Invites[i].HeardAt < InviteShowSeconds ) continue;
			Invites.RemoveAt( i );
			Changes++;
		}
		GuestView( now );
		Presence.Tick( now );
		// The names beside the cursors are the overlay's
		if ( Presence.Visible && Presence.Peers.Count > 0 && (_overlay is null || !_overlay.IsValid()) ) _overlay = PicassoCoEditOverlay.Ensure( Scene );
	}

	void FindNet()
	{
		_net = Scene.GetAllComponents<PicassoCoEditNet>().FirstOrDefault();
		if ( _net is not null || !IsHost ) return;
		var holder = new GameObject( true, "Picasso co-edit" );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		_net = holder.Components.Create<PicassoCoEditNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
	}

	// You were taken out (removed, the owner ended or left): say so once
	void SessionsChanged()
	{
		var joined = Joined;
		var owner = joined is null ? "" : joined.Owner;
		if ( _wasGuestOf != "" && owner == "" ) Tell( "You're no longer editing with " + NameOr( _wasGuestOf ) + "." );
		_wasGuestOf = owner;
		// The owner's name as the session last had it: their connection may be gone when you are told
		if ( joined is not null && joined.OwnerName != "" ) _lastOwnerName = joined.OwnerName;
		PruneInvites();
	}

	// An invite the host took back (cancelled, ended, or you are now that owner's guest) goes; a new one waits a few
	// seconds for the sessions to catch up (the invite itself can arrive before the synced sessions that hold it)
	void PruneInvites()
	{
		var joined = Joined;
		for ( int i = Invites.Count - 1; i >= 0; i-- )
		{
			var invite = Invites[i];
			var taken = joined is not null && joined.Owner == invite.Owner;
			if ( !taken && RealTime.Now - invite.HeardAt < 3f ) continue;
			var s = Sessions.Of( invite.Owner );
			if ( !taken && s is not null && s.Invited.Contains( Me ) ) continue;
			Invites.RemoveAt( i );
			Changes++;
		}
	}

	string _lastOwnerName = "";
	string NameOr( string steam )
	{
		foreach ( var c in Connection.All )
			if ( c.SteamId.ToString() == steam ) return c.DisplayName ?? "them";
		return _lastOwnerName == "" ? "them" : _lastOwnerName;
	}

	// ---- Requests

	/// <summary>Sends request <paramref name="fields"/> to the host; <paramref name="answered"/> (may be null) gets "" or why not.</summary>
	public void Ask( string fields, System.Action<string> answered )
	{
		_serial++;
		if ( answered is not null ) _waiting[_serial] = answered;
		var text = "s=" + _serial + ";" + fields;
		if ( IsHost )
		{
			if ( Connection.Local is null ) Settle( _serial, "r=no;t=" + PicassoSceneText.Escape( "Editing together needs a multiplayer game." ) + ";" );
			else Host.Receive( Connection.Local, text );
			return;
		}
		var net = Net;
		if ( net is null )
		{
			Settle( _serial, "r=no;t=" + PicassoSceneText.Escape( "Not connected to the host yet." ) + ";" );
			return;
		}
		net.Request( text );
	}

	public void Answered( Connection from, int serial, string text )
	{
		if ( from is not null && !from.IsHost ) return;
		Settle( serial, text );
	}

	/// <summary>An answer arrived: its waiter gets "" (done) or the refusal's words.</summary>
	public void Settle( int serial, string text )
	{
		if ( !_waiting.ContainsKey( serial ) ) return;
		var answered = _waiting[serial];
		_waiting.Remove( serial );
		var f = PicassoSceneText.Fields( text ?? "" );
		var why = PicassoSceneText.Get( f, "r" ) == "ok" ? "" : PicassoSceneText.Get( f, "t" );
		if ( why == "" && PicassoSceneText.Get( f, "r" ) != "ok" ) why = "The host didn't answer.";
		answered.Invoke( why );
	}

	static string Field( string key, string value ) => key + "=" + PicassoSceneText.Escape( value ?? "" ) + ";";

	// ---- The owner

	/// <summary>Invites the player with Steam id <paramref name="steam"/> to edit your character in <paramref name="feature"/>.</summary>
	public void Invite( string steam, string feature, System.Action<string> answered ) => Ask( Field( "op", "invite" ) + Field( "f", feature ) + Field( "to", steam ), answered );

	/// <summary>Takes a guest (or an open invite) out of your session.</summary>
	public void Remove( string steam ) => Ask( Field( "op", "remove" ) + Field( "g", steam ), null );

	/// <summary>Ends your session: guests leave, your character keeps what was made.</summary>
	public void End()
	{
		if ( Mine is null ) return;
		Ask( Field( "op", "end" ), null );
	}

	// ---- The invited player

	/// <summary>An invite the host sent to this player only.</summary>
	public void InviteHeard( Connection from, string owner, string ownerName, string feature )
	{
		if ( from is not null && !from.IsHost ) return;
		if ( !PicassoSceneShare.IsSteam( owner ) || owner == Me || !PicassoCoEditRules.IsFeature( feature ) || IsBlocked( owner ) ) return;
		for ( int i = Invites.Count - 1; i >= 0; i-- )
			if ( Invites[i].Owner == owner ) Invites.RemoveAt( i );
		if ( Invites.Count >= 4 ) Invites.RemoveAt( 0 );
		var invite = new PicassoCoEditInvite();
		invite.Owner = owner;
		invite.OwnerName = PicassoCoEditRules.CleanName( ownerName );
		invite.Feature = feature;
		invite.HeardAt = RealTime.Now;
		Invites.Add( invite );
		Changes++;
		PicassoCoEditOverlay.Ensure( Scene );
	}

	/// <summary>Accepts <paramref name="owner"/>'s invite and opens their section on their character.</summary>
	public void Accept( string owner, System.Action<string> answered )
	{
		var invite = InviteFrom( owner );
		Forget( owner );
		Ask( Field( "op", "accept" ) + Field( "o", owner ), why =>
		{
			if ( why == "" && invite is not null )
			{
				_lastOwnerName = invite.OwnerName;
				OpenSection( invite.Feature );
			}
			if ( answered is not null ) answered.Invoke( why );
		} );
	}

	public void Decline( string owner )
	{
		Forget( owner );
		Ask( Field( "op", "decline" ) + Field( "o", owner ), null );
	}

	/// <summary>Declines and never shows this player's invites again (kept in your UI memory).</summary>
	public void Block( string owner )
	{
		Decline( owner );
		var list = PicassoUiMemory.Get( BlockedKey, "" );
		if ( !IsBlocked( owner ) ) PicassoUiMemory.Set( BlockedKey, list == "" ? owner : list + "," + owner );
	}

	public bool IsBlocked( string owner ) => ("," + PicassoUiMemory.Get( BlockedKey, "" ) + ",").Contains( "," + owner + "," );

	/// <summary>Leaves the session you are a guest in.</summary>
	public void Leave()
	{
		if ( Joined is null ) return;
		Ask( Field( "op", "leave" ), null );
	}

	PicassoCoEditInvite InviteFrom( string owner )
	{
		for ( int i = 0; i < Invites.Count; i++ )
			if ( Invites[i].Owner == owner ) return Invites[i];
		return null;
	}

	void Forget( string owner )
	{
		for ( int i = Invites.Count - 1; i >= 0; i-- )
			if ( Invites[i].Owner == owner ) Invites.RemoveAt( i );
		Changes++;
	}

	void OpenSection( string feature )
	{
		var menus = Scene.GetSystem<PicassoMenuSystem>();
		var menu = menus is null ? null : menus.OpenMenu();
		if ( menu is null ) return;
		menu.PickSection( feature );
		// Customize works on a copy shown on your own body; Paint and Dresser work on the owner's: fly to it
		if ( feature == "customize" ) return;
		var body = TargetBody();
		if ( body is null ) return;
		var box = PicassoCharacterBounds.Of( body );
		menu.FrameWorld( box.Center, MathF.Max( box.Size.z * 1.9f, 64f ) );
	}

	// ---- Sections' hooks

	/// <summary>
	/// The owner's side of <paramref name="feature"/>: <paramref name="apply"/> gets every guest's edit (on the main
	/// thread, on the owner's machine only) and applies it as the owner's own edit, with the owner's caps and undo.
	/// Registering again replaces it.
	/// </summary>
	public void Register( string feature, System.Action<PicassoCoEditEdit> apply )
	{
		if ( !PicassoCoEditRules.IsFeature( feature ) ) return;
		_appliers[feature] = apply;
	}

	/// <summary>Whether a section registered its apply for <paramref name="feature"/>.</summary>
	public bool Has( string feature ) => _appliers.ContainsKey( feature ?? "" );

	/// <summary>
	/// A guest's edit to the owner they edit with: <paramref name="kind"/> (lower-case letters and dots, the section's
	/// own), <paramref name="part"/> ("" or the part it touches, refused while someone else holds it) and
	/// <paramref name="payload"/> (the section's text, at most 64,000 characters). False when you aren't a guest.
	/// </summary>
	public bool Send( string kind, string part, string payload )
	{
		var s = Joined;
		var net = Net;
		if ( s is null || net is null ) return false;
		if ( IsHost ) Host.Edit( Connection.Local, s.Owner, kind, part, payload );
		else net.Edit( s.Owner, kind, part, payload );
		return true;
	}

	/// <summary>A guest's edit the host handed to this machine (it must be the owner's).</summary>
	public void Delivered( Connection from, string guest, string guestName, string feature, string kind, string part, string payload )
	{
		if ( from is not null && !from.IsHost ) return;
		var mine = Mine;
		if ( mine is null || !mine.Guests.Contains( guest ) || mine.Feature != feature ) return;
		if ( !_appliers.ContainsKey( feature ) ) return;
		var apply = _appliers[feature];
		if ( apply is null ) return;
		var edit = new PicassoCoEditEdit();
		edit.From = guest;
		edit.FromName = PicassoCoEditRules.CleanName( guestName );
		edit.Feature = feature;
		edit.Kind = kind ?? "";
		edit.Part = part ?? "";
		edit.Payload = payload ?? "";
		Applied++;
		apply.Invoke( edit );
	}

	/// <summary>Takes <paramref name="part"/> while you edit it (call again at least every few seconds while working; the host
	/// lets it go 8 s after the last). <paramref name="answered"/> (may be null) gets "" or who holds it.</summary>
	public void Lock( string part, System.Action<string> answered )
	{
		if ( Session is null || PicassoCoEditRules.CleanPart( part ) == "" ) return;
		Ask( Field( "op", "lock" ) + Field( "p", part ), answered );
	}

	public void Unlock( string part )
	{
		if ( Session is null || PicassoCoEditRules.CleanPart( part ) == "" ) return;
		Ask( Field( "op", "unlock" ) + Field( "p", part ), null );
	}

	/// <summary>Who else holds <paramref name="part"/> in your session ("" when nobody, or you).</summary>
	public string HolderName( string part )
	{
		var s = Session;
		if ( s is null ) return "";
		var holder = s.HolderOf( part, Clock );
		if ( holder == "" || holder == Me ) return "";
		var name = s.NameOf( holder );
		return name == "" ? "Someone" : name;
	}

	/// <summary>What to say when <paramref name="part"/> is held by someone else ("" when you may edit it).</summary>
	public string LockWords( string part )
	{
		var name = HolderName( part );
		return name == "" ? "" : name + " is editing " + part + ".";
	}

	/// <summary>Your cursor on the character (<paramref name="part"/> what it is over, "" for none), sent while together.</summary>
	public void Cursor( Vector3 at, string part ) => Presence.Send( at, part );

	/// <summary>
	/// The character this machine edits: the owner's shown body while you are a guest, else your own (null without one).
	/// </summary>
	public SkinnedModelRenderer TargetBody()
	{
		var s = Joined;
		var player = s is null ? PlayerOf( Me ) : PlayerOf( s.Owner );
		if ( player is null || player.Renderer is null ) return null;
		return PicassoCharacterWatch.ShownBodyOf( player.Renderer );
	}

	/// <summary>The player controller of Steam id <paramref name="steam"/>, or null.</summary>
	public PlayerController PlayerOf( string steam )
	{
		if ( steam == "" ) return null;
		foreach ( var p in Scene.GetAllComponents<PlayerController>() )
			if ( p.Network.Owner is not null && p.Network.Owner.SteamId.ToString() == steam ) return p;
		return null;
	}

	/// <summary>Players near you who could be invited (nearest first, at most 8; not you, not your guests).</summary>
	public List<Connection> Nearby()
	{
		var list = new List<Connection>();
		var me = PlayerOf( Me );
		if ( me is null ) return list;
		var mine = Mine;
		var found = new List<PlayerController>();
		foreach ( var p in Scene.GetAllComponents<PlayerController>() )
		{
			if ( p == me || p.Network.Owner is null ) continue;
			if ( mine is not null && mine.Guests.Contains( p.Network.Owner.SteamId.ToString() ) ) continue;
			if ( (p.WorldPosition - me.WorldPosition).Length > PicassoCoEditRules.Reach ) continue;
			found.Add( p );
		}
		// Nearest first (a plain selection: Breen has no Comparison delegate)
		for ( int n = 0; n < found.Count && n < 8; n++ )
		{
			var best = n;
			for ( int i = n + 1; i < found.Count; i++ )
				if ( (found[i].WorldPosition - me.WorldPosition).Length < (found[best].WorldPosition - me.WorldPosition).Length ) best = i;
			var swap = found[n];
			found[n] = found[best];
			found[best] = swap;
			list.Add( found[n].Network.Owner );
		}
		return list;
	}

	public void CursorHeard( Connection from, string who, string name, Vector3 at, string part ) => Presence.Heard( from, who, name, at, part );

	// ---- The guest's view

	// While you are a guest with the menu open, the owner's character shows in your studio (their object tagged for your camera only)
	void GuestView( float now )
	{
		if ( now - _menuLookedAt > 1f )
		{
			_menuLookedAt = now;
			_menu = Scene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		}
		var open = _menu is not null && _menu.IsValid() && _menu.GameObject.Enabled && _menu.Enabled;
		Presence.Visible = open && Together;
		GameObject want = null;
		var s = Joined;
		if ( open && s is not null )
		{
			var owner = PlayerOf( s.Owner );
			if ( owner is not null ) want = owner.GameObject;
		}
		if ( want == _taggedOwner ) return;
		if ( _taggedOwner is not null && _taggedOwner.IsValid() ) _taggedOwner.Tags.Remove( PicassoLines.StudioTag );
		_taggedOwner = want;
		if ( want is not null ) want.Tags.Add( PicassoLines.StudioTag );
	}

	/// <summary>Tells this player something (a toast in the open menu, else the overlay's line).</summary>
	public void Tell( string words )
	{
		var overlay = PicassoCoEditOverlay.Ensure( Scene );
		if ( overlay is not null ) overlay.Say( words );
	}
}
