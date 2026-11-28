/// <summary>
/// What one running effect needs for the effect-code additions, kept beside its <see cref="PicassoEffectRun"/>: the
/// scene's world (collision traces, decals, shares, the text check: <see cref="PicassoFxWorldSystem"/>), the effect's
/// budget of children a frame, the reader of its wearer (<c>Player</c>), the moment (<c>p</c>) its sprites'
/// <c>OnDie</c> / <c>OnHit</c> / <c>OnSpawn</c> functions read, its timers, synced random numbers, chains and anchors,
/// the surfaces its sprites come from, and what it draws itself (trails, connecting lines, chains: ribbons; texts).
/// Each frame <see cref="Begin"/> refills and points everything at the wearer, <see cref="Timers"/> runs what is due,
/// <see cref="Draw"/> draws.
/// </summary>
public sealed class PicassoFxRunExtras
{
	PicassoFxMachine _machine;
	PicassoFxWorldSystem _system;
	PicassoFxSceneWorld _world;
	PicassoFxSpawnBudget _budget = new PicassoFxSpawnBudget();
	PicassoFxWearerReader _reader = new PicassoFxWearerReader();
	PicassoFxRunAnchors _anchors = new PicassoFxRunAnchors();
	PicassoFxSurfaceSampler _sampler;
	GameObject _root;
	PicassoFxRibbons _ribbons;
	// Chains are things that hang (a tail, a cloth strip): drawn covering by their colour, where trails and lines glow
	PicassoFxRibbons _chains;
	PicassoFxTextDrawer _texts;
	int[] _calls;
	bool _readsSurface;
	float _surfaceAt = -1000f;
	string _seededFor;
	string _owner = "";
	PicassoPoseSystem _poses;
	PicassoFxBodyHider _hider = new PicassoFxBodyHider();
	// Batch 4: this effect's id among the wearer's (signals), whether it reads the outfit palette, the walls between the
	// camera and its occluding layers (looked at every OccludeSeconds, eased), the authoring overlay
	int _signalId;
	bool _readsPalette;
	float _occludeAt = -100f;
	bool _occluded;
	float _seen = 1f;
	bool _seenThisFrame;
	PicassoFxDebugOverlay _overlay;
	PicassoEffectsSystem _effects;
	// Batch 5: what finds the wearer's weapon parts and worn cosmetics the script names (null when it names none)
	PicassoFxGearFinder _gear;
	// Batch 6: what the script reads of the wearer's tools, seat, date and team, and the functions of the tools' events
	PicassoFxRigReader _rig = new PicassoFxRigReader();
	bool _readsTools;
	bool _readsSeat;
	bool _readsDate;
	bool _readsTeam;
	float _dateAt = -100f;
	int _onGrab = -1;
	int _onDrop = -1;
	int _onToolUse = -1;
	// Batch 7: whether the script reads the held weapon's skin colours
	bool _readsSkinPalette;

	/// <summary>The sprite moment the functions are given (one reused).</summary>
	public PicassoFxSpark Spark { get; private set; } = new PicassoFxSpark();

	/// <summary>Why a timer's function stopped the effect, and where (null: none did).</summary>
	public string Fault { get; private set; }

	/// <summary>Traces made in the scene so far (the authoring overlay counts this run's from the difference).</summary>
	public int TracesMade => _world is null ? 0 : _world.TracesMade;
	public int FaultLine { get; private set; }

	public PicassoFxRunExtras( PicassoFxMachine machine, Scene scene, GameObject root, string source )
	{
		_machine = machine;
		_root = root;
		_system = scene.GetSystem<PicassoFxWorldSystem>();
		_world = _system is null ? null : _system.World;
		_machine.Extras.World = _world;
		if ( _system is not null ) _machine.Extras.Crowd = _system.Crowd;
		_machine.Extras.Random.Effect = PicassoFxSyncedRandom.Hash( source );
		_calls = new int[machine.Program.FunctionStarts.Length];
		_readsSurface = source.Contains( "Player.Surface" );
		_poses = scene.GetSystem<PicassoPoseSystem>();
		_effects = scene.GetSystem<PicassoEffectsSystem>();
		_readsPalette = source.Contains( "Look." );
		_readsSkinPalette = source.Contains( "SkinPalette" );
		_anchors.Chains = machine.Extras.Chains;
		var gear = machine.Extras.Gears;
		if ( gear.PartCount > 0 || gear.WornCount > 0 || source.Contains( "Weapon.Part" ) || source.Contains( "Wear." ) )
		{
			_gear = new PicassoFxGearFinder( scene, gear, machine.Extras );
			_anchors.Gear = _gear;
		}
		// Batch 6: the tools, the seat, the date and the team colour are read only for a script that names them
		_anchors.Seat = machine.Extras.Rig.Seat;
		_onGrab = machine.FunctionOf( "OnGrab" );
		_onDrop = machine.FunctionOf( "OnDrop" );
		_onToolUse = machine.FunctionOf( "OnToolUse" );
		_readsTools = _onGrab >= 0 || _onDrop >= 0 || _onToolUse >= 0 || source.Contains( "Grabbing" ) || source.Contains( "BeamEnd" )
			|| source.Contains( "GrabbedSize" ) || source.Contains( "ToolMode" );
		_readsSeat = source.Contains( "Seat" ) || source.Contains( "InVehicle" ) || source.Contains( "Joint.Vehicle" );
		_readsDate = source.Contains( "Date." );
		_readsTeam = source.Contains( "TeamColor" );
		var surfaces = false;
		foreach ( var layer in machine.Effect.Layers )
		{
			var e = layer.Swarm.Extras;
			e.World = _world;
			e.Budget = _budget;
			if ( layer.ComesFrom >= PicassoFxExtraNames.ComesFromBody && layer.ComesFrom <= PicassoFxExtraNames.ComesFromWeapon ) surfaces = true;
		}
		// Layers whose ComesFrom a script sets later are found by Begin
		if ( surfaces && _system is not null ) UseSampler();
	}

	void UseSampler()
	{
		_sampler = new PicassoFxSurfaceSampler( _system.Surfaces );
		foreach ( var layer in _machine.Effect.Layers ) layer.Swarm.Extras.Surfaces = _sampler;
	}

	/// <summary>
	/// A new frame for <paramref name="actor"/>'s effect on <paramref name="body"/>: the wearer read, budgets refilled,
	/// forces' joints placed, chains moved, anchors handed to the body. <paramref name="heavy"/> is the network's heavy
	/// step for another player's run (null for your own: yours may sample a model at once).
	/// </summary>
	public void Begin( PicassoFxActor actor, PicassoFxBody body, PicassoFxEffect effect, PicassoAppearanceSystem heavy )
	{
		var extras = _machine.Extras;
		_reader.Read( extras.Wearer, actor, effect );
		_owner = actor.Id;
		extras.Owner = actor.Id;
		extras.Anchor = effect.Anchor;
		extras.Crowd.Wearer = effect.Anchor;
		_budget.Refill();
		if ( _world is not null ) _world.ForOwner( actor.Id );
		Seeds( actor );
		Surface( effect );
		Emote( actor );
		Aim( actor );
		React( actor, effect );
		Craft( actor, effect );
		// The body's dissolve: the overlay is driven in the effect, the body hidden here (one at a time: the overlay's owner)
		extras.Shows.StepFade();
		_hider.Hide( body.Renderer, extras.Shows.Fade.BodyHidden && (actor.OverlayOwner is null || actor.OverlayOwner.Effect == effect) );

		var layers = effect.Layers;
		var surfaces = false;
		for ( int i = 0; i < layers.Count; i++ )
		{
			var layer = layers[i];
			var e = layer.Swarm.Extras;
			e.Owner = actor.Id;
			e.Time = effect.T;
			e.CallDepth = 0;
			if ( layer.ComesFrom >= PicassoFxExtraNames.ComesFromBody ) surfaces = true;
			var x = layer.Extras;
			if ( x.AttractKind != PicassoFxLayerExtras.AttractJointTarget ) continue;
			body.Locate( x.AttractJoint );
			x.AttractAt = body.At;
		}

		if ( surfaces && _sampler is null && _system is not null ) UseSampler();
		if ( _sampler is not null && !body.Pinned )
		{
			var mayBuild = heavy is null;
			// Another player's model is sampled on the frame's one heavy step
			if ( !mayBuild && _sampler.Wants ) mayBuild = heavy.TakeHeavy();
			_sampler.Use( actor, body.Renderer, mayBuild );
		}

		// Chains hang from their joints, then their tips are anchors
		var chains = extras.Chains;
		for ( int i = 0; i < chains.Count; i++ )
		{
			var chain = chains[i];
			chain.Step( body.Place( chain.Joint ), body.Facing, body.Scale, effect.Dt );
		}
		_anchors.Facing = body.Facing;
		if ( _gear is not null ) _gear.Use( actor );
		body.Anchors = _anchors;
		Rig( actor, body, effect );
	}

	// Player.Emote: what the emote wheel plays on the wearer now, as every machine knows it
	void Emote( PicassoFxActor actor )
	{
		var emote = _poses is null ? "" : _poses.EmoteOf( actor.Id ) ?? "";
		if ( emote.Length > PicassoFxCaps.EmoteMostLength ) emote = emote.Substring( 0, PicassoFxCaps.EmoteMostLength );
		_machine.Extras.Wearer.Emote = emote;
	}

	// Player.AimDirection from the synced eye angles; Player.AimPoint looked for only once a script reads it
	void Aim( PicassoFxActor actor )
	{
		var w = _machine.Extras.Wearer;
		var player = actor.Controller;
		if ( !player.IsValid() ) return;
		var eye = player.EyeTransform;
		var direction = eye.Rotation.Forward;
		w.AimDirection = direction;
		if ( !w.WantsAim || _system is null ) return;
		w.AimPoint = _system.AimPoint( actor.Id, actor.IsLocal, eye.Position, direction );
	}

	// Batch 4: the wearer's signals, outfit palette and light level, each only when the script uses them
	void React( PicassoFxActor actor, PicassoFxEffect effect )
	{
		var reacts = _machine.Extras.Reacts;
		var signals = actor.Signals;
		if ( _signalId == 0 ) _signalId = signals.Join();
		reacts.Signals = signals;
		reacts.SignalFrom = _signalId;
		signals.Begin( Time.Now );
		_seenThisFrame = false;
		if ( _system is null ) return;
		if ( _readsPalette ) _system.PaletteOf( actor.Id, reacts.Palette );
		if ( reacts.World.Wanted ) reacts.World.Light = _system.LightAt( actor.Id, effect.Anchor + new Vector3( 0f, 0f, 40f ) );
	}

	// Batch 6: the wearer's tools and seat, the date and the team colour, each only when the script reads them; then
	// where each recording's joint is now (after the anchors, so a recording may follow a chain's tip or the seat)
	void Rig( PicassoFxActor actor, PicassoFxBody body, PicassoFxEffect effect )
	{
		var rig = _machine.Extras.Rig;
		if ( _readsTools ) _rig.Tools( actor, rig.State );
		if ( _readsSeat ) _rig.Seat( actor, rig.State, rig.Seat );
		var now = Time.Now;
		if ( _readsDate && (now - _dateAt >= 1f || now < _dateAt) )
		{
			_dateAt = now;
			rig.Date.Read( System.DateTime.Now );
		}
		// Sandbox has no teams: the team colour is the outfit's first colour (gathered with Look's when both are read)
		if ( _readsTeam && !_readsPalette && _system is not null ) _system.PaletteOf( actor.Id, _machine.Extras.Reacts.Palette );

		var recordings = rig.Recordings;
		for ( int i = 0; i < recordings.Count; i++ )
		{
			var rec = recordings[i];
			var at = body.Place( rec.Joint >= 0 ? rec.Joint : effect.JointId );
			rec.Record( effect.T, at.x, at.y, at.z );
		}
	}

	/// <summary>Whether the script has <c>OnToolUse</c> (your toolgun clicks are then sent to other players as shots are).</summary>
	public bool HearsToolUse => _onToolUse >= 0;

	/// <summary>Runs <c>OnGrab</c>, <c>OnDrop</c> and <c>OnToolUse</c> for this frame (a toolgun click is a shot with the toolgun) inside <paramref name="budget"/> instructions; returns how many they used.</summary>
	public int RigEvents( PicassoFxActor actor, int budget )
	{
		if ( !_readsTools ) return 0;
		var s = _machine.Extras.Rig.State;
		var used = 0;
		if ( s.Grabbed ) used += RunEvent( _onGrab, budget - used );
		if ( s.Dropped ) used += RunEvent( _onDrop, budget - used );
		if ( _onToolUse < 0 ) return used;
		for ( int i = 0; i < actor.EventCount && used < budget; i++ )
		{
			var e = actor.Events[i];
			if ( e.Kind == PicassoFxEvent.Shoot && PicassoFxWeapon.Matches( e.Text, "toolgun" ) ) used += RunEvent( _onToolUse, budget - used );
		}
		return used;
	}

	int RunEvent( int function, int budget )
	{
		if ( function < 0 || budget <= 0 ) return 0;
		Seed( function );
		if ( !_machine.Call( function, 0, budget ) && Fault is null )
		{
			Fault = _machine.Fault;
			FaultLine = _machine.FaultLine;
		}
		return _machine.Used;
	}

	/// <summary>
	/// A layer riding a recording (<c>layer.Path = rec</c>) at <paramref name="place"/>, facing
	/// <paramref name="facing"/>: its path is filled again from where the recording was, in the layer's frame
	/// (x right, y up, z out, inches at the body's size). Nothing for any other layer.
	/// </summary>
	public void Ride( PicassoFxLayer layer, Vector3 place, Rotation facing, float scale )
	{
		var rig = _machine.Extras.Rig;
		var riders = rig.Riders;
		for ( int i = 0; i < riders.Count; i++ )
		{
			if ( riders[i] != layer ) continue;
			var path = rig.RiderPaths[i];
			// Its Path was set to something else since
			if ( layer.Extras.Path != path ) return;
			var rec = rig.RiderRecordings[i];
			var back = facing.Inverse;
			var size = MathF.Max( 0.01f, scale );
			var count = Math.Min( rec.Count, PicassoFxCaps.PathMostPoints );
			path.Begin();
			for ( int k = 0; k < count; k++ )
			{
				var d = back * (rec.Point( k ) - place);
				path.Add( -d.y / size, d.z / size, d.x / size );
			}
			return;
		}
	}

	// Batch 7: each flipbook's frame and each pattern's turn from the shared clock (every screen shows the same), and the
	// held weapon's skin colours only when the script reads them
	void Craft( PicassoFxActor actor, PicassoFxEffect effect )
	{
		var layers = effect.Layers;
		for ( int i = 0; i < layers.Count; i++ )
		{
			var x = layers[i].Extras;
			var craft = x.Craft;
			if ( craft is null )
			{
				// A flipbook set as a picture plays at the default pace
				if ( x.Pixels is null || x.Pixels.Frames is null ) continue;
				craft = new PicassoFxCraftLayer();
				x.Craft = craft;
			}
			var book = craft.PatternPixels is not null ? craft.PatternPixels : x.Pixels;
			craft.Frame = book is null ? 0 : PicassoFxCraftLayer.FrameAt( effect.Clock, craft.Fps, book.FrameCount );
			craft.PatternTurn = craft.PatternSpin == 0f ? 0f : (float)(((double)effect.Clock * craft.PatternSpin) % 360.0);
		}
		if ( !_readsSkinPalette || _system is null ) return;
		var player = actor.Controller.IsValid() ? actor.Controller.GameObject : null;
		_system.SkinPaletteOf( actor.Id, player, actor.IsLocal, _machine.Extras.Crafts.SkinPalette );
	}

	/// <summary>
	/// How much of an occluding layer at <paramref name="place"/> shows from <paramref name="camera"/> (eased, 0 to 1):
	/// one look for the whole effect every <see cref="PicassoFxCaps.OccludeSeconds"/>, from the wearer's trace budget.
	/// </summary>
	public float Seen( Vector3 place, CameraComponent camera, float dt )
	{
		if ( _seenThisFrame ) return _seen;
		_seenThisFrame = true;
		var now = Time.Now;
		if ( _world is not null && camera.IsValid() && (now - _occludeAt >= PicassoFxCaps.OccludeSeconds || now < _occludeAt) )
		{
			_occludeAt = now;
			_occluded = _world.Blocked( camera.WorldPosition, place );
		}
		_seen = PicassoFxFade.Ease( _seen, _occluded ? 0f : 1f, dt, PicassoFxCaps.OccludeEaseSeconds );
		return _seen;
	}

	/// <summary>
	/// Draws the authoring overlay when it is wanted: <paramref name="actor"/> is you, the code window is open, and the
	/// script set <c>Debug.Show</c> or the window's overlay button is on. Nothing else runs while it isn't.
	/// </summary>
	public void Overlay( PicassoFxActor actor, PicassoFxBody body, PicassoFxEffect effect )
	{
		if ( !OverlayWanted( actor ) ) return;
		var debug = _machine.Extras.Reacts.Debug;
		if ( _overlay is null ) _overlay = new PicassoFxDebugOverlay();
		debug.Decals = _world is null ? 0 : _world.Book.CountOf( _owner );
		_overlay.Draw( _root.Scene, body, effect, debug, _machine.Extras.Chains );
	}

	/// <summary>Whether the overlay is drawn for this run now (so the run counts what it costs only then).</summary>
	public bool OverlayWanted( PicassoFxActor actor ) => actor.IsLocal && _effects is not null && _effects.Editing is not null
		&& (_machine.Extras.Reacts.Debug.Show || (_system is not null && _system.OverlayOn));

	/// <summary>Gives the wearer's body back (the effect stopped).</summary>
	public void Stop()
	{
		_machine.Extras.Shows.Fade.Reset();
		_hider.Hide( null, false );
	}

	// The synced random numbers' wearer: everyone's id for them (yours is your connection's, as others know you)
	void Seeds( PicassoFxActor actor )
	{
		// A run's wearer never changes: the id is worked out once (yours only once you are connected)
		if ( _seededFor is not null && _seededFor != "" ) return;
		var id = actor.IsLocal ? (Connection.Local is null ? "" : Connection.Local.Id.ToString()) : actor.Id;
		_seededFor = id;
		_machine.Extras.Random.Wearer = PicassoFxSyncedRandom.Hash( id );
	}

	// Player.Surface: the ground under the wearer, looked at a few times a second (one trace from the wearer's budget)
	void Surface( PicassoFxEffect effect )
	{
		if ( !_readsSurface ) return;
		var w = _machine.Extras.Wearer;
		if ( !w.OnGround )
		{
			w.Surface = "";
			return;
		}
		if ( effect.InWater )
		{
			w.Surface = "water";
			return;
		}
		var now = effect.T;
		if ( now - _surfaceAt < PicassoFxCaps.SurfaceProbeSeconds && now >= _surfaceAt ) return;
		_surfaceAt = now;
		var at = effect.Anchor;
		w.Surface = _world is not null && _world.Probe( at.x, at.y, at.z + 8f, at.x, at.y, at.z - 16f ) ? _world.HitSurface : "";
	}

	/// <summary>Starts the synced random numbers for this call of <paramref name="function"/> (each call of a function starts them again, alike on every machine).</summary>
	public void Seed( int function )
	{
		if ( function < 0 || function >= _calls.Length ) return;
		_machine.Extras.Random.ForCall( function, _calls[function]++ );
	}

	/// <summary>Runs the timers due now, inside <paramref name="budget"/> instructions; returns how many they used.</summary>
	public int Timers( float now, int budget )
	{
		var timers = _machine.Extras.Timers;
		var due = timers.Due( now );
		var used = 0;
		for ( int i = 0; i < due && used < budget; i++ )
		{
			var function = timers.Fired[i];
			Seed( function );
			if ( !_machine.Call( function, 0, budget - used ) && Fault is null )
			{
				Fault = _machine.Fault;
				FaultLine = _machine.FaultLine;
			}
			used += _machine.Used;
		}
		return used;
	}

	/// <summary>Points <see cref="Spark"/> at moment <paramref name="m"/> of <paramref name="layer"/>, and makes sprites the function makes one generation below it.</summary>
	public void Take( PicassoFxLayer layer, int m )
	{
		var e = layer.Swarm.Extras;
		var p = Spark;
		p.Layer = layer;
		p.Moment = e.MomentKind[m];
		p.Position = new Vector3( e.MX[m], e.MY[m], e.MZ[m] );
		p.Velocity = new Vector3( e.MVx[m], e.MVy[m], e.MVz[m] );
		p.Normal = new Vector3( e.MNx[m], e.MNy[m], e.MNz[m] );
		p.Colour = new Color( e.MR[m], e.MG[m], e.MB[m], 1f );
		p.Seed = e.MSeed[m];
		p.Age = e.MAge[m];
		p.Life = e.MLife[m];
		p.Depth = e.MDepth[m];
		SetCallDepth( e.MDepth[m] + 1 );
	}

	/// <summary>Back to the layers' own generation after a moment's function ran.</summary>
	public void Done() => SetCallDepth( 0 );

	void SetCallDepth( int depth )
	{
		var layers = _machine.Effect.Layers;
		for ( int i = 0; i < layers.Count; i++ ) layers[i].Swarm.Extras.CallDepth = depth;
	}

	/// <summary>The function a moment kind runs on <paramref name="layer"/>, or -1.</summary>
	public static int FunctionOf( PicassoFxLayer layer, int kind )
	{
		var x = layer.Extras;
		return kind == PicassoFxLayerExtras.OnDieMoment ? x.OnDie : kind == PicassoFxLayerExtras.OnHitMoment ? x.OnHit : x.OnSpawn;
	}

	// ---- Drawing

	/// <summary>
	/// Draws the run's own things this frame, each held to the player's and the scene's shares: trails and connecting
	/// lines of its sprite layers, its chains, its texts. In first person only what stays in view is drawn (hands,
	/// weapon, places in the world).
	/// </summary>
	public void Draw( PicassoFxBody body, PicassoFxEffect effect, bool firstPerson, float dt )
	{
		var extras = _machine.Extras;
		extras.Texts.Step( dt );
		if ( !_root.IsValid() || _system is null ) return;
		var shares = _system.Shares;
		var wanted = extras.Chains.Count > 0 || extras.Texts.Count > 0;
		if ( extras.Rig.Arcs.Count > 0 || extras.Rig.Recordings.Count > 0 ) wanted = true;
		for ( int i = 0; i < effect.Layers.Count && !wanted; i++ )
		{
			var x = effect.Layers[i].Extras;
			wanted = x.Trail > 0f || x.Connect > 0f || x.Text != "";
		}
		if ( !wanted && _ribbons is null ) return;

		if ( _ribbons is null )
		{
			_ribbons = _root.Components.Create<PicassoFxRibbons>();
			_texts = new PicassoFxTextDrawer( _root );
		}
		_ribbons.Clear();
		_texts.Begin();

		var scale = body.Scale;
		for ( int i = 0; i < effect.Layers.Count; i++ )
		{
			var layer = effect.Layers[i];
			var x = layer.Extras;
			if ( layer.Kind != PicassoFxLayer.KindSprite || layer.Off ) continue;
			var joint = effect.JointOf( layer );
			var seen = !firstPerson || PicassoFxJoints.SeenInFirstPerson( joint ) || layer.Swarm.EmitsAtPlaces;
			if ( !seen ) continue;
			if ( x.Trail > 0f ) Trails( layer, shares, scale );
			if ( x.Connect > 0f ) Lines( layer, shares, scale );
		}

		if ( extras.Chains.Count > 0 && _chains is null )
		{
			_chains = _root.Components.Create<PicassoFxRibbons>();
			_chains.Blend( false );
		}
		if ( _chains is not null ) _chains.Clear();
		for ( int i = 0; i < extras.Chains.Count && !firstPerson; i++ ) Chain( extras.Chains[i], shares, scale, effect.Hidden );
		Texts( body, effect, shares, firstPerson );
		Arcs( body, effect, shares, firstPerson );
		Recordings( effect, shares, scale, firstPerson );
		_ribbons.Draw();
		if ( _chains is not null ) _chains.Draw();
		_texts.Finish();
	}

	// Each trailed sprite: a ribbon from where it is back through its points, thinning and fading
	void Trails( PicassoFxLayer layer, PicassoFxShares shares, float scale )
	{
		var s = layer.Swarm;
		var e = s.Extras;
		var trailed = Math.Min( s.Count, PicassoFxCaps.TrailedPerLayer );
		for ( int i = 0; i < trailed; i++ )
		{
			var n = e.TrailCount[i];
			if ( n < 1 || s.OutAlpha[i] <= 0.01f ) continue;
			var points = shares.Take( _owner, PicassoFxShares.TrailPoints, n + 1 );
			if ( points < 2 || !_ribbons.Begin() ) return;
			var width = MathF.Max( 0.05f, s.OutSize[i] * 0.5f );
			var colour = new Color( s.OutR[i], s.OutG[i], s.OutB[i], s.OutAlpha[i] );
			_ribbons.Point( e.WorldOf( s, i ), colour, width );
			for ( int k = 0; k < points - 1; k++ )
			{
				var fade = 1f - (k + 1f) / points;
				_ribbons.Point( e.TrailPoint( i, k ), new Color( colour.r, colour.g, colour.b, colour.a * fade ), width * (0.3f + 0.7f * fade) );
			}
			_ribbons.End();
		}
	}

	// Lines between the first sprites closer than Connect, fading as they part
	void Lines( PicassoFxLayer layer, PicassoFxShares shares, float scale )
	{
		var s = layer.Swarm;
		var e = s.Extras;
		var most = layer.Extras.Connect * scale;
		var mostSquared = most * most;
		var considered = Math.Min( s.Count, PicassoFxCaps.ConnectConsidered );
		var lines = 0;
		var c = layer.Colour;
		for ( int a = 0; a < considered; a++ )
		{
			var pa = e.WorldOf( s, a );
			for ( int b = a + 1; b < considered; b++ )
			{
				if ( lines >= PicassoFxCaps.ConnectLinesPerLayer ) return;
				var pb = e.WorldOf( s, b );
				var d = (pa - pb).LengthSquared;
				if ( d > mostSquared ) continue;
				if ( shares.Take( _owner, PicassoFxShares.ConnectLines, 1 ) == 0 || !_ribbons.Begin() ) return;
				lines++;
				var alpha = (1f - MathF.Sqrt( d ) / most) * MathF.Min( s.OutAlpha[a], s.OutAlpha[b] ) * c.a;
				var colour = new Color( (s.OutR[a] + s.OutR[b]) * 0.5f, (s.OutG[a] + s.OutG[b]) * 0.5f, (s.OutB[a] + s.OutB[b]) * 0.5f, alpha );
				var width = MathF.Max( 0.05f, layer.Width * scale * 0.5f );
				_ribbons.Point( pa, colour, width );
				_ribbons.Point( pb, colour, width );
				_ribbons.End();
			}
		}
	}

	void Chain( PicassoFxChain chain, PicassoFxShares shares, float scale, bool hidden )
	{
		if ( chain.Off || hidden ) return;
		var segments = shares.Take( _owner, PicassoFxShares.ChainSegments, chain.Segments );
		if ( segments < 1 || !_chains.Begin() ) return;
		for ( int k = 0; k <= segments; k++ )
		{
			var f = (float)k / chain.Segments;
			var colour = new Color( chain.Colour.r + (chain.ColourEnd.r - chain.Colour.r) * f, chain.Colour.g + (chain.ColourEnd.g - chain.Colour.g) * f,
				chain.Colour.b + (chain.ColourEnd.b - chain.Colour.b) * f, chain.Colour.a + (chain.ColourEnd.a - chain.Colour.a) * f );
			_chains.Point( chain.Point( k ), colour, (chain.Width + (chain.WidthEnd - chain.Width) * f) * scale );
		}
		_chains.End();
	}

	// Layers' texts at their place, then popped ones: each checked (words, links) and held to the player's share
	void Texts( PicassoFxBody body, PicassoFxEffect effect, PicassoFxShares shares, bool firstPerson )
	{
		var now = Time.Now;
		var gate = _system.Gate;
		if ( !effect.Hidden )
		{
			for ( int i = 0; i < effect.Layers.Count; i++ )
			{
				var layer = effect.Layers[i];
				var text = layer.Extras.Text;
				if ( text == "" || layer.Off ) continue;
				var joint = effect.JointOf( layer );
				if ( firstPerson && !PicassoFxJoints.SeenInFirstPerson( joint ) ) continue;
				if ( gate.Ask( _owner, text, now ) != PicassoFxTextGate.Shown ) continue;
				if ( shares.Take( _owner, PicassoFxShares.Texts, 1 ) == 0 ) return;
				body.Locate( joint );
				var place = body.At + body.Facing * body.Fit( joint, effect.Offset + layer.Offset );
				var c = layer.Colour;
				_texts.Show( text, place, new Color( c.r, c.g, c.b, c.a * layer.Shown ), layer.Size * body.Scale );
			}
		}

		var popped = _machine.Extras.Texts;
		for ( int i = 0; i < popped.Count; i++ )
		{
			if ( gate.Ask( _owner, popped.Words[i], now ) != PicassoFxTextGate.Shown ) continue;
			if ( shares.Take( _owner, PicassoFxShares.Texts, 1 ) == 0 ) return;
			var c = popped.Colours[i];
			_texts.Show( popped.Words[i], new Vector3( popped.X[i], popped.Y[i], popped.Z[i] ), new Color( c.r, c.g, c.b, popped.Alpha( i ) ), popped.Sizes[i] );
		}
	}

	// ---- Batch 6: lightning and recorded trails

	// Each arc between its ends (held to the reach caps), in the shape of the shared clock's beat: the coloured bolt,
	// a thin white core along it, then its branches; each segment taken from the player's and the scene's shares
	void Arcs( PicassoFxBody body, PicassoFxEffect effect, PicassoFxShares shares, bool firstPerson )
	{
		var arcs = _machine.Extras.Rig.Arcs;
		if ( arcs.Count == 0 || effect.Hidden ) return;
		var random = _machine.Extras.Random;
		var scale = body.Scale;
		for ( int i = 0; i < arcs.Count; i++ )
		{
			var arc = arcs[i];
			if ( arc.Off ) continue;
			// In first person only an arc with an end in view (a hand, the weapon, a place)
			if ( firstPerson && !SeenEnd( arc.FromJoint ) && !SeenEnd( arc.ToJoint ) ) continue;
			var from = arc.FromJoint >= 0 ? body.Place( arc.FromJoint ) : arc.FromPlace;
			var to = arc.ToJoint >= 0 ? body.Place( arc.ToJoint ) : arc.ToPlace;
			if ( !arc.Frame( from, to, effect.Anchor, scale ) ) continue;
			arc.Shape( random.Wearer, random.Effect, arc.BeatAt( effect.Clock ) );
			var c = arc.Colour;
			var width = arc.Width * PicassoFxCaps.CleanScale( scale );
			if ( !Bolt( arc, -1, shares, c, width ) ) return;
			if ( !Bolt( arc, -1, shares, new Color( 1f, 1f, 1f, c.a ), width * 0.35f ) ) return;
			for ( int b = 0; b < arc.BranchCount; b++ )
				if ( !Bolt( arc, b, shares, new Color( c.r, c.g, c.b, c.a * 0.8f ), width * 0.5f ) ) return;
		}
	}

	static bool SeenEnd( int joint ) => joint < 0 || PicassoFxJoints.SeenInFirstPerson( joint );

	// The bolt (branch -1) or a branch as one ribbon, thinner at its ends; false once the shares run out
	bool Bolt( PicassoFxArc arc, int branch, PicassoFxShares shares, Color colour, float width )
	{
		var points = branch < 0 ? arc.PointCount : arc.BranchPoints[branch];
		if ( points < 2 ) return true;
		var segments = shares.Take( _owner, PicassoFxShares.ArcSegments, points - 1 );
		if ( segments < 1 || !_ribbons.Begin() ) return false;
		for ( int k = 0; k <= segments; k++ )
		{
			var f = (float)k / (points - 1);
			var taper = branch < 0 ? 0.6f + 0.4f * MathF.Sin( MathF.PI * f ) : 1f - 0.8f * f;
			_ribbons.Point( branch < 0 ? arc.Point( k ) : arc.BranchPoint( branch, k ), colour, width * taper );
		}
		_ribbons.End();
		return segments == points - 1;
	}

	// Each recording with a Width: a ribbon from its joint back through where it was, thinning and fading to its end colour
	void Recordings( PicassoFxEffect effect, PicassoFxShares shares, float scale, bool firstPerson )
	{
		var recordings = _machine.Extras.Rig.Recordings;
		if ( effect.Hidden ) return;
		for ( int i = 0; i < recordings.Count; i++ )
		{
			var rec = recordings[i];
			if ( rec.Off || rec.Width <= 0f || rec.Count < 2 ) continue;
			if ( firstPerson && !PicassoFxJoints.SeenInFirstPerson( rec.Joint >= 0 ? rec.Joint : effect.JointId ) ) continue;
			var points = shares.Take( _owner, PicassoFxShares.TrailPoints, rec.Count );
			if ( points < 2 || !_ribbons.Begin() ) return;
			var c = rec.Colour;
			var e = rec.HasColourEnd ? rec.ColourEnd : new Color( c.r, c.g, c.b, 0f );
			var width = rec.Width * PicassoFxCaps.CleanScale( scale );
			for ( int k = 0; k < points; k++ )
			{
				var f = (float)k / (points - 1);
				_ribbons.Point( rec.Point( k ), new Color( c.r + (e.r - c.r) * f, c.g + (e.g - c.g) * f, c.b + (e.b - c.b) * f, c.a + (e.a - c.a) * f ), width * (1f - 0.7f * f) );
			}
			_ribbons.End();
		}
	}
}
