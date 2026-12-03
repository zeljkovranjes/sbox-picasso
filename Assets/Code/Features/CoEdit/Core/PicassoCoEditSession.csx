/// <summary>
/// One co-edit session, engine-free: an owner editing their own character in one section (<see cref="Feature"/>:
/// "paint", "dresser" or "customize") with the guests they invited and who accepted. Nobody joins uninvited: an
/// invite names one player and ends after <see cref="InviteSeconds"/>; at most <see cref="MostGuests"/> guests and
/// open invites together; the owner can remove a guest any time. Part locks: whoever edits a part holds it for
/// <see cref="LockSeconds"/>, renewed while they work; others are told who holds it. Times are whole seconds of one
/// clock (the host's). Kept by the host and synced as one line per session (<see cref="Write"/>).
/// </summary>
public sealed class PicassoCoEditSession
{
	public const int MostGuests = 3;
	public const long InviteSeconds = 60;
	public const long LockSeconds = 8;

	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	public string Feature { get; set; } = "";
	public List<string> Guests { get; set; } = new List<string>();
	public List<string> GuestNames { get; set; } = new List<string>();
	public List<string> Invited { get; set; } = new List<string>();
	public List<string> InvitedNames { get; set; } = new List<string>();
	public List<long> InviteEnds { get; set; } = new List<long>();
	public List<string> LockParts { get; set; } = new List<string>();
	public List<string> LockHolders { get; set; } = new List<string>();
	public List<long> LockEnds { get; set; } = new List<long>();

	public bool IsMember( string steam ) => steam != "" && (steam == Owner || Guests.Contains( steam ));

	/// <summary>Whether nobody is with the owner and nobody is invited (the session can go).</summary>
	public bool IsEmpty => Guests.Count == 0 && Invited.Count == 0;

	/// <summary>A member's name ("" when unknown).</summary>
	public string NameOf( string steam )
	{
		if ( steam == Owner ) return OwnerName;
		var at = Guests.IndexOf( steam );
		if ( at >= 0 && at < GuestNames.Count ) return GuestNames[at];
		at = Invited.IndexOf( steam );
		return at >= 0 && at < InvitedNames.Count ? InvitedNames[at] : "";
	}

	/// <summary>Invites <paramref name="guest"/>; why not, in words, or "".</summary>
	public string Invite( string guest, string name, long now )
	{
		if ( guest == "" || guest == Owner ) return "You can't invite yourself.";
		if ( Guests.Contains( guest ) ) return (name == "" ? "They are" : name + " is") + " already editing with you.";
		var at = Invited.IndexOf( guest );
		if ( at >= 0 )
		{
			InviteEnds[at] = now + InviteSeconds;
			return "";
		}
		if ( Guests.Count + Invited.Count >= MostGuests ) return "At most " + MostGuests + " players can edit with you at once.";
		Invited.Add( guest );
		InvitedNames.Add( PicassoCoEditRules.CleanName( name ) );
		InviteEnds.Add( now + InviteSeconds );
		return "";
	}

	/// <summary><paramref name="guest"/> accepts their invite; why not, or "".</summary>
	public string Accept( string guest, string name, long now )
	{
		var at = Invited.IndexOf( guest );
		if ( at < 0 ) return "This invite has ended. Ask for a new one.";
		var ended = InviteEnds[at] < now;
		RemoveInvite( at );
		if ( ended ) return "This invite has ended. Ask for a new one.";
		if ( Guests.Count >= MostGuests ) return "This session is full.";
		Guests.Add( guest );
		GuestNames.Add( PicassoCoEditRules.CleanName( name ) );
		return "";
	}

	public void Decline( string guest )
	{
		var at = Invited.IndexOf( guest );
		if ( at >= 0 ) RemoveInvite( at );
	}

	/// <summary>Takes <paramref name="steam"/> out: their place, their invite and every lock they hold.</summary>
	public void Remove( string steam )
	{
		var at = Guests.IndexOf( steam );
		if ( at >= 0 )
		{
			Guests.RemoveAt( at );
			if ( at < GuestNames.Count ) GuestNames.RemoveAt( at );
		}
		Decline( steam );
		for ( int i = LockHolders.Count - 1; i >= 0; i-- )
			if ( LockHolders[i] == steam ) RemoveLock( i );
	}

	/// <summary>Who holds <paramref name="part"/> now (a Steam id), "" when nobody.</summary>
	public string HolderOf( string part, long now )
	{
		var at = LockParts.IndexOf( part );
		return at >= 0 && LockEnds[at] >= now ? LockHolders[at] : "";
	}

	/// <summary><paramref name="who"/> takes (or keeps) <paramref name="part"/>; why not, or "".</summary>
	public string Lock( string part, string who, long now )
	{
		if ( !IsMember( who ) ) return "You aren't editing this character.";
		if ( part == "" ) return "";
		var holder = HolderOf( part, now );
		if ( holder != "" && holder != who ) return HeldWords( part, holder );
		var at = LockParts.IndexOf( part );
		if ( at >= 0 )
		{
			LockHolders[at] = who;
			LockEnds[at] = now + LockSeconds;
			return "";
		}
		if ( LockParts.Count >= PicassoCoEditRules.MostLocks ) return "Too many parts are being edited at once.";
		LockParts.Add( part );
		LockHolders.Add( who );
		LockEnds.Add( now + LockSeconds );
		return "";
	}

	public void Unlock( string part, string who )
	{
		var at = LockParts.IndexOf( part );
		if ( at >= 0 && LockHolders[at] == who ) RemoveLock( at );
	}

	/// <summary>What a player reads when someone else holds <paramref name="part"/>.</summary>
	public string HeldWords( string part, string holder )
	{
		var name = NameOf( holder );
		return (name == "" ? "Someone" : name) + " is editing " + (part == "" ? "this" : part) + ".";
	}

	/// <summary>Drops ended invites and locks; true when anything went.</summary>
	public bool Prune( long now )
	{
		var changed = false;
		for ( int i = Invited.Count - 1; i >= 0; i-- )
		{
			if ( InviteEnds[i] >= now ) continue;
			RemoveInvite( i );
			changed = true;
		}
		for ( int i = LockParts.Count - 1; i >= 0; i-- )
		{
			if ( LockEnds[i] >= now ) continue;
			RemoveLock( i );
			changed = true;
		}
		return changed;
	}

	void RemoveInvite( int at )
	{
		Invited.RemoveAt( at );
		if ( at < InvitedNames.Count ) InvitedNames.RemoveAt( at );
		if ( at < InviteEnds.Count ) InviteEnds.RemoveAt( at );
	}

	void RemoveLock( int at )
	{
		LockParts.RemoveAt( at );
		LockHolders.RemoveAt( at );
		LockEnds.RemoveAt( at );
	}

	// ---- Text

	public string Write()
	{
		var b = new System.Text.StringBuilder( 160 );
		b.Append( "o=" ).Append( PicassoSceneText.Escape( Owner ) ).Append( ';' );
		b.Append( "on=" ).Append( PicassoSceneText.Escape( OwnerName ) ).Append( ';' );
		b.Append( "f=" ).Append( PicassoSceneText.Escape( Feature ) ).Append( ';' );
		b.Append( "g=" ).Append( Join( Guests, GuestNames, null ) ).Append( ';' );
		b.Append( "i=" ).Append( Join( Invited, InvitedNames, InviteEnds ) ).Append( ';' );
		b.Append( "l=" );
		for ( int i = 0; i < LockParts.Count; i++ )
			b.Append( i == 0 ? "" : "|" ).Append( PicassoSceneText.Escape( LockParts[i].Replace( "|", "/" ).Replace( ",", "/" ) ) ).Append( ',' ).Append( LockHolders[i] ).Append( ',' ).Append( LockEnds[i] );
		b.Append( ';' );
		return b.ToString();
	}

	static string Join( List<string> ids, List<string> names, List<long> ends )
	{
		var b = new System.Text.StringBuilder();
		for ( int i = 0; i < ids.Count; i++ )
		{
			if ( i > 0 ) b.Append( '|' );
			b.Append( ids[i] ).Append( ',' ).Append( PicassoSceneText.Escape( (i < names.Count ? names[i] : "").Replace( "|", "/" ).Replace( ",", " " ) ) );
			if ( ends is not null ) b.Append( ',' ).Append( i < ends.Count ? ends[i] : 0 );
		}
		return b.ToString();
	}

	/// <summary>A session from <see cref="Write"/>'s line, made safe; null without a good owner and feature.</summary>
	public static PicassoCoEditSession Read( string line )
	{
		var f = PicassoSceneText.Fields( line );
		var s = new PicassoCoEditSession();
		s.Owner = PicassoSceneText.Get( f, "o" );
		s.Feature = PicassoSceneText.Get( f, "f" );
		if ( !PicassoSceneShare.IsSteam( s.Owner ) || !PicassoCoEditRules.IsFeature( s.Feature ) ) return null;
		s.OwnerName = PicassoCoEditRules.CleanName( PicassoSceneText.Get( f, "on" ) );
		foreach ( var entry in Entries( PicassoSceneText.Get( f, "g" ) ) )
		{
			var p = entry.Split( ',' );
			if ( p.Length < 2 || !PicassoSceneShare.IsSteam( p[0] ) || s.Guests.Contains( p[0] ) || s.Guests.Count >= MostGuests ) continue;
			s.Guests.Add( p[0] );
			s.GuestNames.Add( PicassoCoEditRules.CleanName( p[1] ) );
		}
		foreach ( var entry in Entries( PicassoSceneText.Get( f, "i" ) ) )
		{
			var p = entry.Split( ',' );
			if ( p.Length < 3 || !PicassoSceneShare.IsSteam( p[0] ) || s.Invited.Contains( p[0] ) || s.Guests.Count + s.Invited.Count >= MostGuests ) continue;
			s.Invited.Add( p[0] );
			s.InvitedNames.Add( PicassoCoEditRules.CleanName( p[1] ) );
			s.InviteEnds.Add( PicassoSceneText.Whole( p[2], 0 ) );
		}
		foreach ( var entry in Entries( PicassoSceneText.Get( f, "l" ) ) )
		{
			var p = entry.Split( ',' );
			if ( p.Length < 3 || s.LockParts.Count >= PicassoCoEditRules.MostLocks ) continue;
			var part = PicassoCoEditRules.CleanPart( p[0] );
			if ( part == "" || !s.IsMember( p[1] ) || s.LockParts.Contains( part ) ) continue;
			s.LockParts.Add( part );
			s.LockHolders.Add( p[1] );
			s.LockEnds.Add( PicassoSceneText.Whole( p[2], 0 ) );
		}
		return s;
	}

	static string[] Entries( string text ) => string.IsNullOrEmpty( text ) ? new string[0] : text.Split( '|' );
}
