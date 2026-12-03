/// <summary>
/// The host-kept workshop's store: asks this server's host through <see cref="PicassoWorkshopNet"/> (the host's
/// <see cref="PicassoWorkshopHost"/> decides and answers everyone). Finds the net, or (the host) makes it, and asks for
/// the listing once it is there and something wants it (<see cref="PicassoWorkshopSystem.ListingWanted"/>).
/// </summary>
public sealed class PicassoWorkshopServerStore : PicassoWorkshopStore
{
	const float RetrySeconds = 5f;

	PicassoWorkshopSystem _system;
	bool _asked;
	// When making the workshop's line last failed (-1: it didn't)
	double _failedAt = -1;

	public PicassoWorkshopServerStore( PicassoWorkshopSystem system )
	{
		_system = system;
	}

	/// <summary>The workshop's line, when there is one.</summary>
	public PicassoWorkshopNet Net { get; private set; }

	static bool IsHost() => !Networking.IsActive || Networking.IsHost;

	public override bool Reachable() => Net is not null && Net.IsValid();

	public override void Tick( double now )
	{
		if ( Net is null || !Net.IsValid() )
		{
			_asked = false;
			Net = _system.Scene.GetAllComponents<PicassoWorkshopNet>().FirstOrDefault();
			if ( Net is null && IsHost() )
			{
				// After a script reload in running play the net's type can't be made (its initializer throws until play
				// restarts): try again every few seconds, not every frame, and leave no half-made object behind
				if ( _failedAt >= 0 && now - _failedAt < RetrySeconds ) return;
				var line = new GameObject( true, "Picasso Workshop" );
				try
				{
					Net = line.Components.Create<PicassoWorkshopNet>();
				}
				catch ( Exception e )
				{
					line.Destroy();
					Net = null;
					if ( _failedAt < 0 ) Log.Warning( $"Picasso workshop: couldn't start the workshop's line (restart play after a script reload): {e.Message}" );
					_failedAt = now;
					return;
				}
				_failedAt = -1;
				if ( Networking.IsActive ) line.NetworkSpawn();
			}
			if ( Net is null ) return;
		}

		if ( _asked || !_system.ListingWanted ) return;
		AskList();
	}

	public override void AskList()
	{
		if ( !Reachable() ) return;
		_asked = true;
		_system.StartListing();
		Net.AskList();
	}

	/// <summary>The first want asks at once (the host answers every change as it happens, so nothing is asked again).</summary>
	public override void Refresh()
	{
		if ( !_asked ) AskList();
	}

	public override void AskItem( string id )
	{
		if ( Reachable() ) Net.AskItem( id );
		else _system.HeardItem( id, "" );
	}

	public override void Publish( string json )
	{
		if ( Reachable() ) Net.Publish( json );
		else _system.Tell( "The workshop isn't reachable on this server yet." );
	}

	public override void Edit( string id, string name, string description )
	{
		if ( Reachable() ) Net.Edit( id, name, description );
	}

	public override void Unpublish( string id )
	{
		if ( Reachable() ) Net.Unpublish( id );
	}

	public override void Republish( string id )
	{
		if ( Reachable() ) Net.Republish( id );
	}

	public override void Delete( string id )
	{
		if ( Reachable() ) Net.DeleteShare( id );
	}

	public override void Vote( string id, int vote )
	{
		if ( Reachable() ) Net.Vote( id, vote );
		else _system.Tell( "The workshop isn't reachable on this server yet." );
	}

	// A host-kept workshop keeps no notes: the reason goes alone
	public override void Report( string id, string reason, string note )
	{
		if ( Reachable() ) Net.Report( id, reason );
	}

	public override void Use( string id )
	{
		if ( Reachable() ) Net.Use( id );
	}

	public override void Close() => _asked = true;
}
