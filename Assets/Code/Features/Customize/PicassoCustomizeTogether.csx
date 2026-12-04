/// <summary>
/// Customising a character together (co-editing, <see cref="PicassoCoEditSystem"/>, feature "customize"); a
/// GameObjectSystem on every machine, after CoEdit (StartUpdate 12).
///
/// The guest: once in an owner's Customize session, the owner's look (as their sync shows it here) becomes
/// <see cref="PicassoLookSystem"/>'s working copy (<see cref="PicassoLookSystem.BeginGuest"/>). Every Customize
/// control edits it, it shows on the guest's own body on this machine only, and each save (0.5 s after a change)
/// goes to the owner as "look.set" with the whole look as JSON, eyes included. Nothing is sent as the guest's own look
/// or written to their file. Between the guest's edits, the copy follows the owner's newer look. Leaving, being
/// removed, or the session ending puts the guest's own look back exactly. It needs the same character model on both
/// sides (a look is made for one model).
///
/// The owner: a "look.set" from a guest is read like a network look (at most <see cref="PicassoAppearanceSystem.LookCap"/>
/// characters, eye designs included) and worn
/// (<see cref="PicassoLookSystem.Wear"/>, which saves and sends it). A toast says who changed it, with Undo back to
/// the look before that guest's burst of changes.
/// </summary>
public sealed class PicassoCustomizeTogether : GameObjectSystem
{
	const string Feature = "customize";
	// As the network's look section: a look others can see can be edited together (CoEdit's payload takes 64,000)
	const int MostLook = PicassoAppearanceSystem.LookCap;
	// The owner's newer look waits until the guest has paused this long
	const float PauseSeconds = 1.5f;
	// Changes from one guest closer together than this are one Undo
	const float BurstSeconds = 4f;
	// How long the owner's look may take to arrive before the guest is told and leaves
	const float WaitSeconds = 5f;

	bool _hooked;
	string _pulled = "";
	float _joinedAt = -1f;
	string _burstFrom = "";
	float _appliedAt = -100f;
	string _undoJson = "";

	public PicassoCustomizeTogether( Scene scene ) : base( scene )
	{
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 12, Update, "PicassoCustomizeTogether" );
	}

	void Update()
	{
		if ( !PicassoGameScene.Is( Scene ) ) return;
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		var looks = Scene.GetSystem<PicassoLookSystem>();
		if ( co is null || looks is null ) return;
		if ( !_hooked )
		{
			_hooked = true;
			System.Action<PicassoCoEditEdit> apply = Apply;
			co.Register( Feature, apply );
			System.Action<string> saved = Saved;
			looks.GuestSaved = saved;
		}

		var s = co.Joined;
		var owner = s is not null && s.Feature == Feature ? s.Owner : "";
		if ( owner == "" )
		{
			// Left, removed, or the session ended: your own look back, exactly
			if ( looks.IsGuest ) looks.EndGuest();
			_joinedAt = -1f;
			_pulled = "";
			return;
		}

		var ownerLook = OwnerLook( co, looks, owner );
		if ( !looks.IsGuest )
		{
			if ( _joinedAt < 0f ) _joinedAt = RealTime.Now;
			var name = s.OwnerName == "" ? "them" : s.OwnerName;
			var body = co.TargetBody();
			if ( body is not null && body.Model is not null && looks.Character != "" && !PicassoCharacterBinding.Same( body.Model.ResourcePath, looks.Character ) )
			{
				co.Tell( "Customising together needs the same character as " + name + "." );
				co.Leave();
				return;
			}
			if ( ownerLook is null )
			{
				if ( RealTime.Now - _joinedAt < WaitSeconds ) return;
				co.Tell( name + "'s look hasn't arrived. Try again in a moment." );
				co.Leave();
				return;
			}
			looks.BeginGuest( ownerLook );
			_pulled = Json.Serialize( ownerLook );
			return;
		}

		// Between your edits, the copy follows the owner's look (their own changes, other guests')
		if ( ownerLook is null || looks.SavePending || RealTime.Now - looks.GuestSavedAt < PauseSeconds ) return;
		var json = Json.Serialize( ownerLook );
		if ( json == _pulled ) return;
		_pulled = json;
		looks.GuestRefresh( ownerLook );
	}

	// The owner's look as their sync shows it on this machine (null until it has arrived)
	static PicassoLook OwnerLook( PicassoCoEditSystem co, PicassoLookSystem looks, string owner )
	{
		foreach ( var c in Connection.All )
			if ( c.SteamId.ToString() == owner ) return looks.LookOf( c.Id.ToString() );
		return null;
	}

	// A guest's save: the whole working copy to the owner
	void Saved( string json )
	{
		var co = Scene.GetSystem<PicassoCoEditSystem>();
		if ( co is null || !co.IsGuest ) return;
		var compact = PicassoNetJson.Compact( json );
		if ( compact.Length > MostLook )
		{
			co.Tell( "This look is too large to send." );
			return;
		}
		_pulled = "";
		co.Send( "look.set", "", compact );
	}

	// The owner's machine: a guest's look, read as a network look, worn as yours (saved and sent by Wear)
	void Apply( PicassoCoEditEdit edit )
	{
		if ( edit.Kind != "look.set" || edit.Payload.Length > MostLook ) return;
		var looks = Scene.GetSystem<PicassoLookSystem>();
		if ( looks is null || looks.IsGuest ) return;
		PicassoLook look = null;
		try
		{
			look = Json.Deserialize<PicassoLook>( edit.Payload );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: a look from {edit.FromName} couldn't be read: {e.Message}" );
		}
		if ( look is null ) return;

		var now = RealTime.Now;
		var newBurst = edit.From != _burstFrom || now - _appliedAt > BurstSeconds;
		if ( newBurst )
		{
			_burstFrom = edit.From;
			_undoJson = Json.Serialize( looks.Look );
		}
		_appliedAt = now;
		looks.StopTryOn();
		looks.Wear( look );
		if ( !newBurst ) return;
		var undoJson = _undoJson;
		System.Action undo = () =>
		{
			var back = Json.Deserialize<PicassoLook>( undoJson );
			if ( back is not null ) looks.Wear( back );
		};
		var overlay = PicassoCoEditOverlay.Ensure( Scene );
		if ( overlay is not null ) overlay.Toast( (edit.FromName == "" ? "A guest" : edit.FromName) + " changed your look", "Undo", undo );
	}
}
