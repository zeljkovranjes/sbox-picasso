/// <summary>
/// The server workshop's line between players: one networked object the host owns. Players ask the host (publish,
/// list, fetch an item, unpublish, publish again, delete, vote); the host's <see cref="PicassoWorkshopHost"/> decides
/// everything, by <c>Rpc.Caller</c>, and answers everyone; each player's <see cref="PicassoWorkshopSystem"/> keeps what
/// it hears. Nothing is sent but on a player's ask.
/// </summary>
public sealed class PicassoWorkshopNet : Component
{
	PicassoWorkshopSystem Workshop => Scene.GetSystem<PicassoWorkshopSystem>();

	/// <summary>Publish a <see cref="PicassoShare"/> (JSON, its item included).</summary>
	[Rpc.Host]
	public void Publish( string json ) => Workshop.Host.Publish( this, json, Rpc.Caller );

	/// <summary>Send everyone the listing, and the caller their unpublished shares and votes.</summary>
	[Rpc.Host]
	public void AskList() => Workshop.Host.SendList( this, Rpc.Caller );

	[Rpc.Host]
	public void AskItem( string id ) => Workshop.Host.SendItem( this, id, Rpc.Caller );

	/// <summary>Hide the caller's share <paramref name="id"/> from everyone else, keeping it.</summary>
	[Rpc.Host]
	public void Unpublish( string id ) => Workshop.Host.Unpublish( this, id, Rpc.Caller );

	/// <summary>Publish the caller's unpublished share <paramref name="id"/> again.</summary>
	[Rpc.Host]
	public void Republish( string id ) => Workshop.Host.Republish( this, id, Rpc.Caller );

	/// <summary>Delete the caller's share <paramref name="id"/> for good.</summary>
	[Rpc.Host]
	public void DeleteShare( string id ) => Workshop.Host.Delete( this, id, Rpc.Caller );

	/// <summary>The caller's vote on share <paramref name="id"/>: 1 up, -1 down (the same again takes it back), 0 none.</summary>
	[Rpc.Host]
	public void Vote( string id, int vote ) => Workshop.Host.Vote( this, id, vote, Rpc.Caller );

	/// <summary>The caller used share <paramref name="id"/> (Wear, Use, Keep a copy): counted once per player.</summary>
	[Rpc.Host]
	public void Use( string id ) => Workshop.Host.Use( this, id, Rpc.Caller );

	/// <summary>Rename and redescribe the caller's share <paramref name="id"/>.</summary>
	[Rpc.Host]
	public void Edit( string id, string name, string description ) => Workshop.Host.Edit( this, id, name, description, Rpc.Caller );

	/// <summary>The caller reports share <paramref name="id"/> for <paramref name="reason"/> (offensive, broken, stolen, spam).</summary>
	[Rpc.Host]
	public void Report( string id, string reason ) => Workshop.Host.Moderation.Report( this, Workshop.Host.Policy, id, reason, Rpc.Caller );

	/// <summary>Published shares, without items (a <see cref="PicassoShareList"/>, at most 50).</summary>
	[Rpc.Broadcast]
	public void Listed( string json ) => Workshop.Heard( json );

	/// <summary>The host: sends <paramref name="author"/> their unlisted shares (a <see cref="PicassoShareList"/>), only them.</summary>
	public void OwnListed( string author, string json )
	{
		var to = Player( author );
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Own( author, json );
	}

	[Rpc.Broadcast]
	public void Own( string author, string json ) => Workshop.HeardOwn( author, json );

	/// <summary>Share <paramref name="id"/>'s item ("" for none); kept only by whoever asked.</summary>
	[Rpc.Broadcast]
	public void Sent( string id, string item ) => Workshop.HeardItem( id, item );

	/// <summary>Share <paramref name="id"/> was unpublished: gone for everyone but its author.</summary>
	[Rpc.Broadcast]
	public void Unlisted( string id ) => Workshop.HeardUnlisted( id );

	/// <summary>Share <paramref name="id"/> was deleted for good.</summary>
	[Rpc.Broadcast]
	public void Removed( string id ) => Workshop.HeardRemoved( id );

	/// <summary>The host: tells <paramref name="author"/> (a Steam id, as text) <paramref name="message"/>, only them.</summary>
	public void Answered( string author, string message )
	{
		var to = Player( author );
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Answer( author, message );
	}

	[Rpc.Broadcast]
	public void Answer( string author, string message ) => Workshop.HeardAnswer( author, message );

	// The connection of the player with Steam id <paramref name="steamId"/>, or null when they aren't on the server
	static Connection Player( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection;
		var local = Connection.Local;
		return local is not null && local.SteamId.ToString() == steamId ? local : null;
	}

	/// <summary>Share <paramref name="id"/>'s votes now, after <paramref name="voter"/> voted <paramref name="vote"/>.</summary>
	[Rpc.Broadcast]
	public void Scored( string id, int ups, int downs, string voter, int vote ) => Workshop.HeardScore( id, ups, downs, voter, vote );

	/// <summary>How many players use share <paramref name="id"/> now.</summary>
	[Rpc.Broadcast]
	public void Used( string id, int uses ) => Workshop.HeardUses( id, uses );

	/// <summary><paramref name="voter"/>'s votes: the ids they voted up and down, comma separated.</summary>
	[Rpc.Broadcast]
	public void Votes( string voter, string ups, string downs ) => Workshop.HeardVotes( voter, ups, downs );
}
