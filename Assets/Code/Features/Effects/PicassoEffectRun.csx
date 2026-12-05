/// <summary>
/// One effect running on a character (yours or another player's): its script's machine, the effect it built, and an object per layer under
/// one local root. Each frame it reads the body and its player (<see cref="PicassoFxActor"/>) for the script's inputs
/// and events, runs the events and <c>OnUpdate</c>, moves the sprites and runs their particle function, all within one
/// instruction budget, then places its layers (held to the player's effects budget) and its tracers. Besides the
/// player's events it finds its own from the body: jumps, landings, footsteps (each foot's height, with hysteresis),
/// impacts, a weapon taken out or put away, going idle and waking; each marks its moment on the effect for layers'
/// <c>When</c>. It lays the effect's face (<see cref="PicassoFxFaceDrawer"/>) and body overlay
/// (<see cref="PicassoFxBodyOverlay"/>) over the wearer, one of each a player. A script that faults keeps what it last
/// set; <see cref="Error"/> says what went wrong and where.
/// </summary>
public sealed class PicassoEffectRun
{
	/// <summary>How many instructions building an effect may take (the script's top, once).</summary>
	public const int BuildBudget = 30000;
	/// <summary>Seconds without moving or turning before <c>OnIdle</c> (and <c>OnWake</c> when they move again).</summary>
	public const float IdleSeconds = 10f;
	/// <summary>Speed lost in one frame that counts as an impact (<c>OnImpact</c>), inches a second.</summary>
	public const float ImpactSpeed = 400f;

	// Moving: faster than this along the ground (inches a second)
	const float MovingSpeed = 10f;
	// Jumping: leaving the ground at least this fast upwards
	const float JumpSpeed = 50f;
	// A foot is down below this height over the ground and lifted above the other, inches at the citizen's size
	const float FootDown = 4f;
	const float FootUp = 7f;
	// How far a step or a landing looks down for the surface, inches
	const float SurfaceReach = 24f;

	PicassoFxMachine _machine;
	PicassoFxShapeGeometry _geometry = new PicassoFxShapeGeometry();
	PicassoFxParticle _particle = new PicassoFxParticle();
	PicassoFxShot _shot = new PicassoFxShot();
	PicassoFxHurt _hurt = new PicassoFxHurt();
	PicassoFxStep _step = new PicassoFxStep();
	PicassoFxLand _land = new PicassoFxLand();
	GameObject _root;
	List<PicassoFxLayerObject> _objects = new List<PicassoFxLayerObject>();
	PicassoFxTracerDrawer _tracers;
	PicassoFxFaceDrawer _face = new PicassoFxFaceDrawer();
	PicassoFxBodyOverlay _overlay = new PicassoFxBodyOverlay();
	PicassoFxActor _actor;
	PicassoFxRunExtras _extras;

	int _onUpdate;
	int _onJump;
	int _onLand;
	int _onStartMoving;
	int _onStopMoving;
	int _onCrouch;
	int _onUncrouch;
	int _onSprint;
	int _onStopSprint;
	int _onKeyDown;
	int _onFootstep;
	int _onImpact;
	int _onEquip;
	int _onHolster;
	int _onIdle;
	int _onWake;
	int _onBeat;
	int _onEmote;
	string _lastEmote = "";
	int _onSignal;
	// When this frame's tick started (RealTime, seconds) for the authoring overlay's timing (Stopwatch is unavailable)
	double _watchStart;
	// By PicassoFxEvent kind: the function each runs, -1 for none
	int[] _onEvent = new int[PicassoFxEvent.Kinds];
	// The event functions declared to take their event as an object (OnHurt( Hurt h ), OnLand( Land l ), OnFootstep( Step s ))
	bool _hurtObject;
	bool _landObject;
	bool _stepObject;
	// Whether the script reads held keys (Key.Held, Key.HeldFor), so your keys are polled even without a key function
	bool _readsKeys;

	bool _wasGrounded = true;
	bool _wasMoving;
	bool _wasCrouching;
	bool _wasSprinting;
	bool _wasIdle;
	float _lastFall;
	float _lastSpeed;
	string _lastWeapon = "";
	float _startedAt;
	// Each foot: down on the ground (hysteresis between FootDown and FootUp); and the steps' bucket (FootstepsPerSecond)
	bool _leftDown = true;
	bool _rightDown = true;
	float _steps = PicassoFxCaps.FootstepsPerSecond;

	/// <summary>The library effect's id (or "preview").</summary>
	public string Id { get; private set; }

	/// <summary>The script it runs.</summary>
	public string Source { get; private set; }

	public PicassoFxProgram Program { get; private set; }

	/// <summary>The effect as built; empty until <see cref="Build"/>.</summary>
	public PicassoFxEffect Effect { get; private set; } = new PicassoFxEffect();

	public bool IsBuilt { get; private set; }

	/// <summary>Whether its events, <c>OnUpdate</c> and particle functions run (the server's rules can turn scripts off: then it shows as built).</summary>
	public bool ScriptsRun { get; set; } = true;

	/// <summary>Why it runs on you (see <see cref="PicassoEffectsSystem"/>): 0 worn (or another player's), 1 the held weapon's, 2 an outfit tried on.</summary>
	public int Role { get; set; }

	/// <summary>Its top object in the scene ("Picasso effect: …"), or null before it is built.</summary>
	public GameObject Root => _root;

	/// <summary>What went wrong (compiling, building or running), with its line; null when nothing has.</summary>
	public string Error { get; private set; }
	public int ErrorLine { get; private set; }

	/// <summary>What the script printed.</summary>
	public List<string> Printed => _machine is null ? new List<string>() : _machine.Printed;

	/// <summary>The wearer's overrides of the effect's knobs (<see cref="PicassoFxParams"/>' text): set before <see cref="Build"/>, they are what <c>Param( ... )</c> gives.</summary>
	public string ParamOverrides { get; set; } = "";

	/// <summary>The knobs the script declared and their values now; null before it is built.</summary>
	public PicassoFxParams Params => _machine is null ? null : _machine.Extras.Reacts.Params;

	/// <summary>
	/// While true it stands still (the effects workspace's preview paused): its time stops, no events, timers,
	/// <c>OnUpdate</c> or particle functions run, sprites stay where they are, and everything stays drawn.
	/// </summary>
	public bool Paused { get; set; }

	/// <summary>Whether it is shown as in first person whatever the camera (the effects workspace's first-person preview): layers your first-person view can't see take <c>viewer</c>.</summary>
	public bool FirstPerson { get; set; }

	/// <summary>Whether its last tick drew anything: a sprite out, a light, trail, shape, beam or afterimage shown, its face or body overlay (for a still to wait for).</summary>
	public bool ShowsAnything { get; private set; }

	/// <summary>How many afterimage copies its last tick showed (for a still to wait for).</summary>
	public int GhostsShown { get; private set; }

	/// <summary>
	/// A preview of the whole effect (a still, the workspace's "show all"): its wearer reads as running (moving and
	/// sprinting at <see cref="PretendSpeed"/>), every layer shows as if its trigger were on
	/// (<see cref="PicassoFxEffect.PreviewAll"/>), its scripts hear a steady round of events (<see cref="PreviewEvents"/>,
	/// one every <see cref="PreviewEventSeconds"/>), trail layers ride a short loop round their joint so they draw a
	/// ribbon, and afterimages drift away as a running body leaves them.
	/// </summary>
	public bool PreviewAll
	{
		get => Effect.PreviewAll;
		set => Effect.PreviewAll = value;
	}
	const float PretendSpeed = 250f;
	/// <summary>The events a preview's scripts hear, in turn: none that ends or hides an effect (death, stop moving).</summary>
	public static List<string> PreviewEvents() => new List<string> { "startmoving", "sprint", "jump", "land", "shoot", "hit", "hurt", "reload", "kill", "crouch" };
	public const float PreviewEventSeconds = 0.5f;
	// A preview trail's loop round its joint: inches sideways and up, and turns a second (a sideways figure-eight)
	const float PreviewSwayWide = 12f;
	const float PreviewSwayHigh = 6f;
	const float PreviewSwayTurns = 0.7f;
	int _previewEvent;
	float _previewEventAt;
	// How fast a pretending body's afterimages trail away (inches a second), back and to its right (RightShare of it),
	// so a camera three quarters from the front sees them beside the body rather than hidden behind it
	const float PretendTrail = 120f;
	const float PretendRightShare = 0.6f;
	// Where a sound from code plays: this high over the body's feet (inches)
	const float SoundHeight = 40f;

	/// <summary>The scene object's prop its script changes (<c>Prop</c>), set before <see cref="Build"/> for a run on a scene object; null elsewhere (a stand-in nothing draws).</summary>
	public PicassoFxProp Prop { get; set; }

	/// <summary>The thing its script reads and asks (<c>Thing</c>), set before <see cref="Build"/> for a run on a scene object; null elsewhere (a still one nothing reads).</summary>
	public PicassoFxThing Thing { get; set; }

	/// <summary>Who plays this run's sounds (the effects system's, set each frame it is stepped); null: silent (a still).</summary>
	public PicassoFxSoundPlayer Sounds { get; set; }

	// Events asked for by name (Fire), heard at the next tick that isn't paused
	List<string> _fired = new List<string>();
	const int MostFired = 8;
	// A pretend shot's reach (inches), and a pretend landing's speed and hurt's damage
	const float FiredShotReach = 600f;
	const float FiredFallSpeed = 400f;
	const float FiredDamage = 25f;

	/// <summary>
	/// Makes it hear <paramref name="name"/> at its next tick as if it happened (the effects workspace's buttons): "shoot",
	/// "jump", "land", "reload", "kill", "hit", "hurt", "death", "respawn", "crouch", "uncrouch", "sprint", "stopsprint",
	/// "startmoving", "stopmoving". Others are ignored.
	/// </summary>
	public void Fire( string name )
	{
		var word = (name ?? "").Trim().ToLowerInvariant();
		if ( FiredKind( word ) < 0 || _fired.Count >= MostFired ) return;
		_fired.Add( word );
	}

	// A fired name's PicassoFxEvent kind, 0 for the body's own moments, -1 for none
	static int FiredKind( string word )
	{
		switch ( word )
		{
			case "shoot": return PicassoFxEvent.Shoot;
			case "reload": return PicassoFxEvent.Reload;
			case "kill": return PicassoFxEvent.Kill;
			case "hit": return PicassoFxEvent.Hit;
			case "hurt": return PicassoFxEvent.Hurt;
			case "death": return PicassoFxEvent.Death;
			case "respawn": return PicassoFxEvent.Respawn;
			case "jump":
			case "land":
			case "crouch":
			case "uncrouch":
			case "sprint":
			case "stopsprint":
			case "startmoving":
			case "stopmoving": return 0;
		}
		return -1;
	}

	public PicassoEffectRun( string id, string source, PicassoFxProgram program )
	{
		Id = id;
		Source = source;
		Program = program;
		for ( int i = 0; i < PicassoFxEvent.Kinds; i++ ) _onEvent[i] = -1;
		if ( !program.IsGood ) SetError( program.Errors[0].Message, program.Errors[0].Line );
	}

	/// <summary>Runs the script's top and makes the layers' objects in <paramref name="scene"/>. False when it can't run.</summary>
	public bool Build( PicassoFxLibrary library, Scene scene )
	{
		IsBuilt = true;
		if ( !Program.IsGood ) return false;

		_machine = new PicassoFxMachine( library, Program, Effect );
		if ( Prop is not null ) _machine.Extras.Props.Prop = Prop;
		if ( Thing is not null ) _machine.Extras.Things.Thing = Thing;
		_machine.Extras.Reacts.Params.Overrides = ParamOverrides;
		// Batch 5: the saved effects it may blend are the wearer's own: yours from your library, another player's (Caps
		// set) from the scripts their effect carries; never anything looked up later
		if ( Source.Contains( "Effect.Blend" ) )
		{
			var effects = scene.GetSystem<PicassoEffectsSystem>();
			_machine.Extras.Gears.Sources = Caps is null ? PicassoFxGearBlendText.SourcesFor( Source, effects is null ? null : effects.Library ) : PicassoFxGearBlendText.Embedded( Source );
		}
		if ( !_machine.Build( BuildBudget ) )
		{
			SetError( _machine.Fault, _machine.FaultLine );
			return false;
		}
		_machine.Extras.Gears.Sealed = true;

		_onUpdate = _machine.FunctionOf( "OnUpdate" );
		_onJump = _machine.FunctionOf( "OnJump" );
		_onLand = _machine.FunctionOf( "OnLand" );
		_onStartMoving = _machine.FunctionOf( "OnStartMoving" );
		_onStopMoving = _machine.FunctionOf( "OnStopMoving" );
		_onCrouch = _machine.FunctionOf( "OnCrouch" );
		_onUncrouch = _machine.FunctionOf( "OnUncrouch" );
		_onSprint = _machine.FunctionOf( "OnSprint" );
		_onStopSprint = _machine.FunctionOf( "OnStopSprint" );
		_onKeyDown = _machine.FunctionOf( "OnKeyDown" );
		_onFootstep = _machine.FunctionOf( "OnFootstep" );
		_onImpact = _machine.FunctionOf( "OnImpact" );
		_onEquip = _machine.FunctionOf( "OnEquip" );
		_onHolster = _machine.FunctionOf( "OnHolster" );
		_onIdle = _machine.FunctionOf( "OnIdle" );
		_onWake = _machine.FunctionOf( "OnWake" );
		_onBeat = _machine.FunctionOf( "OnBeat" );
		_onEmote = _machine.FunctionOf( "OnEmote" );
		_onSignal = _machine.FunctionOf( "OnSignal" );
		for ( int kind = 1; kind < PicassoFxEvent.Kinds; kind++ ) _onEvent[kind] = _machine.FunctionOf( PicassoFxEvent.FunctionOf( kind ) );
		_hurtObject = Program.ObjectEvents.Contains( "OnHurt" );
		_landObject = Program.ObjectEvents.Contains( "OnLand" );
		_stepObject = Program.ObjectEvents.Contains( "OnFootstep" );
		_readsKeys = Source.Contains( "Key.Held" );
		_startedAt = Time.Now;

		_root = scene.CreateObject( true );
		_root.Name = "Picasso effect: " + (Effect.Name == "" ? Id : Effect.Name);
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		foreach ( var layer in Effect.Layers ) _objects.Add( new PicassoFxLayerObject( _root, layer ) );
		_extras = new PicassoFxRunExtras( _machine, scene, _root, Source );
		_tracers = new PicassoFxTracerDrawer( _root );
		return true;
	}

	/// <summary>
	/// Whether the script wants events of <paramref name="kind"/> (see <see cref="PicassoFxEvent"/>), once built: a
	/// function for them, or for keys also <c>OnKeyDown</c> or reading held keys.
	/// </summary>
	public bool Listens( int kind )
	{
		if ( kind <= 0 || kind >= PicassoFxEvent.Kinds || !ScriptsRun || _machine is null ) return false;
		if ( _onEvent[kind] >= 0 ) return true;
		// Batch 6: OnToolUse hears your toolgun's clicks as shots, so they are sent to other players' copies too
		if ( kind == PicassoFxEvent.Shoot && _extras is not null && _extras.HearsToolUse ) return true;
		if ( kind == PicassoFxEvent.Key ) return _onKeyDown >= 0 || _readsKeys || _onEvent[PicassoFxEvent.KeyUp] >= 0;
		if ( kind == PicassoFxEvent.KeyUp ) return _readsKeys || _onKeyDown >= 0 || _onEvent[PicassoFxEvent.Key] >= 0;
		return false;
	}

	/// <summary>How many objects it shows on (its root and one per layer), for checks.</summary>
	public int ObjectCount => _root.IsValid() ? 1 + _objects.Count : 0;

	/// <summary>The totals another player's runs share (<see cref="PicassoFxCaps"/>: sprites simulated and shown, layers, drawn layers, lights, beams, afterimages, overlays); null for your own.</summary>
	public PicassoFxCaps Caps { get; set; }

	/// <summary>Another player's: the network's one heavy step a frame (<see cref="PicassoAppearanceSystem.TakeHeavy"/>), taken to make an afterimage or overlay copy; null for your own.</summary>
	public PicassoAppearanceSystem Heavy { get; set; }

	/// <summary>
	/// Moves it on one frame on <paramref name="body"/> for <paramref name="actor"/> (inputs and this frame's events);
	/// scripts get at most <paramref name="budget"/> instructions (0: they pause, the layers still follow the body); its
	/// layers take from <paramref name="allowance"/> (and <see cref="Caps"/>). Returns how many instructions they used.
	/// </summary>
	public int Tick( PicassoFxBody body, PicassoFxActor actor, CameraComponent camera, float dt, int budget, PicassoFxAllowance allowance )
	{
		if ( _machine is null || !_root.IsValid() ) return 0;

		_actor = actor;
		var left = budget;
		// The authoring overlay counts what this run costs, only while it is drawn
		var watching = _extras.OverlayWanted( actor );
		if ( watching ) _watchStart = RealTime.NowDouble;
		var tracesBefore = _extras.TracesMade;
		var spritesShown = 0;
		var spriteCap = 0;
		var lightsShown = 0;
		// Paused: its clock stands (started that much later), nothing moves on and no script runs; it stays drawn
		var paused = Paused;
		if ( paused )
		{
			// Its clock stands exactly where it is: started that much later
			_startedAt = Time.Now - Effect.T;
			dt = 0f;
		}
		Read( actor, dt );
		// Where the body is, before the script runs: its bursts and tracers stay within reach of it
		body.Locate( PicassoFxJoints.Ground );
		var ground = body.At;
		Effect.Anchor = ground;
		Effect.Tracers.Anchor = ground;
		Effect.Tracers.Muzzle = Effect.Weapon.Muzzle;
		_extras.Begin( actor, body, Effect, Heavy );
		Effect.Step();
		if ( !paused ) Feet( body, ground, dt );
		if ( !paused && PreviewAll ) PreviewRound();
		if ( !paused && ScriptsRun )
		{
			left -= Events( actor, body, ground, left );
			if ( _fired.Count > 0 ) left -= Fired( body, left, true );
			// Timers and sequences due now (After, Every, Sequence)
			left -= _extras.Timers( Effect.T, left );
			if ( _extras.Fault is not null ) SetError( _extras.Fault, _extras.FaultLine );
			if ( _onUpdate >= 0 && left > 0 )
			{
				_machine.ArgumentNumber( 0, dt );
				left -= Run( _onUpdate, 1, left );
			}
		}
		else if ( !paused )
		{
			MarkMoments( actor );
			if ( _fired.Count > 0 ) Fired( body, left, false );
		}

		var scale = body.Scale;
		var hidden = Effect.Hidden;
		var firstPerson = FirstPerson || InFirstPerson( actor );
		var anything = false;
		var ghosts = 0;
		var sounds = _machine.Extras.Sounds;
		for ( int i = 0; i < Effect.Layers.Count; i++ )
		{
			var layer = Effect.Layers[i];
			var joint = Effect.JointOf( layer );
			// Its rhythm first: a spin turns its frame round the joint, a jiggle moves it
			PicassoFxLook.Rhythm( layer, Effect.T );
			// A bolted layer sits and turns with its joint itself; others ride the joint facing the way the body does
			var bolted = Effect.BoltedOf( layer );
			body.Locate( joint );
			var frame = bolted ? body.Turn : body.Facing;
			if ( layer.LookTurn != 0f ) frame = frame * Rotation.FromYaw( layer.LookTurn );
			var place = (bolted ? body.BoltedAt : body.At) + frame * body.Fit( joint, Effect.Offset + layer.Offset + layer.LookShift );
			// A preview's trail rides a short loop round its joint, so it draws a ribbon on a body that stands still
			if ( PreviewAll && layer.Kind == PicassoFxLayer.KindTrail ) place += PreviewSway( frame, Effect.T, scale );
			var facing = Facing( layer.Facing, frame, place, camera );
			PicassoFxLook.Show( layer, Effect, joint, place, dt );
			layer.Extras.DrawnAt = place;
			layer.Extras.DrawnFacing = facing;
			// Batch 6: a layer riding a recording gets its path from where the recording was, in this frame
			_extras.Ride( layer, place, facing, scale );
			// Behind a wall from the camera: one look for the effect every few frames, eased (no popping)
			layer.Extras.Seen = layer.Extras.Occlude ? _extras.Seen( place, camera, dt ) : 1f;

			if ( layer.Kind == PicassoFxLayer.KindGhost )
			{
				var shownGhost = !hidden && !layer.Off && allowance.TakeLayer( layer.Kind ) && (Caps is null || Caps.TakeLayer( layer.Kind ));
				var drift = PreviewAll ? (body.Facing.Forward + body.Facing.Right * PretendRightShare) * PretendTrail : Vector3.Zero;
				var ghostCopies = _objects[i].ShowGhost( layer, Effect, body, actor, shownGhost, allowance, Caps, Heavy, drift );
				ghosts += ghostCopies;
				if ( ghostCopies > 0 ) anything = true;
				if ( PicassoFxSoundCalls.LayerStarts( layer, Effect, joint, ghostCopies > 0 ) && !hidden && !paused ) sounds.QueueLayer( layer, i );
				_objects[i].HideFromViewer( firstPerson );
				continue;
			}

			var swarm = layer.HasSwarm;
			if ( swarm )
			{
				// A line (or beam) runs to its ToJoint; a shot from its muzzle to where it ended
				layer.Swarm.HasLineEnd = layer.ToJointId >= 0;
				if ( layer.Swarm.HasLineEnd ) layer.Swarm.LineEnd = body.Place( layer.ToJointId );
				layer.Swarm.HasShot = Effect.HasShot;
				layer.Swarm.ShotFrom = Effect.ShotFrom;
				layer.Swarm.ShotTo = Effect.ShotTo;
			}

			// A sprite layer steps all its sprites or none: past its player's (and everyone's) simulation cap it freezes, unseen
			var simulated = !swarm || Simulate( layer, allowance );
			// Paused: the sprites stay as they were last stepped, still drawn
			if ( swarm && simulated && !paused )
			{
				layer.Swarm.Step( layer, dt, place, facing, scale, _geometry, !hidden, bolted );
				if ( ScriptsRun && layer.ParticleFunction >= 0 ) left -= Particles( layer, left );
				if ( ScriptsRun && layer.Swarm.Extras.MomentCount > 0 ) left -= Moments( layer, left );
			}

			// A hidden effect keeps showing the sprites already out (bursts), not its kept sprites or other layers
			var visible = layer.Kind == PicassoFxLayer.KindSprite ? simulated && !(hidden && layer.Keep > 0) && layer.Swarm.Count > 0
				: layer.Kind == PicassoFxLayer.KindBeam ? simulated && !hidden && !layer.Off && layer.Shown > 0f && layer.Swarm.Count > 1
				: !hidden && !layer.Off && layer.Shown > 0f;
			var allowed = visible && allowance.TakeLayer( layer.Kind ) && (Caps is null || Caps.TakeLayer( layer.Kind ));
			if ( allowed && layer.Kind == PicassoFxLayer.KindBeam ) allowed = allowance.TakeBeam() && (Caps is null || Caps.TakeBeam());
			// Mirror and radial copies draw each sprite again: every copy takes a sprite
			var copies = layer.Kind == PicassoFxLayer.KindSprite ? layer.Extras.CopyCount : 1;
			var sprites = allowed && layer.Kind == PicassoFxLayer.KindSprite ? allowance.TakeSprites( layer.Swarm.Count * copies ) : 0;
			if ( Caps is not null ) sprites = Caps.TakeSprites( sprites );
			sprites /= copies;
			if ( allowed && (layer.Kind != PicassoFxLayer.KindSprite || sprites > 0) ) anything = true;
			if ( PicassoFxSoundCalls.LayerStarts( layer, Effect, joint, allowed ) && !hidden && !paused ) sounds.QueueLayer( layer, i );
			var turn = facing * Rotation.From( layer.Turn.x, layer.Turn.y, layer.Turn.z ) * Rotation.FromRoll( Effect.T * layer.Spin );
			_objects[i].Owner = actor.Id;
			_objects[i].CameraAt = camera.IsValid() ? camera.WorldPosition : place;
			_objects[i].Show( layer, place, facing, turn, scale, allowed, sprites );
			var spriteLights = allowed && sprites > 0 ? TakeLights( layer.Extras.Lights, allowance ) : 0;
			_objects[i].ShowLights( layer, place, facing, scale, spriteLights );
			if ( watching )
			{
				spritesShown += sprites * copies;
				if ( layer.Kind == PicassoFxLayer.KindSprite ) spriteCap += PicassoFxSwarm.Most * copies;
				lightsShown += spriteLights + (allowed && layer.Kind == PicassoFxLayer.KindLight ? 1 : 0);
			}
			// Sparks put at world places (where a shot hit) stay in view, as the hands' and the weapon's effects do, and so do
			// sprites coming from the weapon's surface (the first-person model's, in first person)
			_objects[i].HideFromViewer( firstPerson && !PicassoFxJoints.SeenInFirstPerson( joint ) && !(swarm && (layer.Swarm.EmitsAtPlaces || layer.ComesFrom == PicassoFxExtraNames.ComesFromWeapon)) );
		}

		// What the effect-code additions draw themselves: trails, connecting lines, chains, texts
		_extras.Draw( body, Effect, firstPerson, dt );
		PlaySounds( actor, camera );

		// The layers saw this frame's moments
		Effect.Moments = 0;
		Effect.Feet = 0;

		Effect.Tracers.Step( dt );
		_tracers.Draw( Effect.Tracers, scale );
		Wearer( body, actor, dt );
		ShowsAnything = anything || (!Effect.Hidden && (Effect.Face.Active || Effect.Overlay.Drawn));
		GhostsShown = ghosts;
		if ( watching )
		{
			var debug = _machine.Extras.Reacts.Debug;
			debug.Instructions = budget - left;
			debug.Budget = budget;
			debug.Sprites = spritesShown;
			debug.SpriteCap = spriteCap;
			debug.Lights = lightsShown;
			debug.Traces = _extras.TracesMade - tracesBefore;
			var ms = (float)((RealTime.NowDouble - _watchStart) * 1000.0);
			debug.Milliseconds = debug.Milliseconds <= 0f ? ms : debug.Milliseconds + (ms - debug.Milliseconds) * 0.1f;
			_extras.Overlay( actor, body, Effect );
		}
		return budget - left;
	}

	// A preview's next event, one every PreviewEventSeconds, in turn
	void PreviewRound()
	{
		var t = Effect.T;
		if ( t < _previewEventAt ) return;
		var events = PreviewEvents();
		Fire( events[_previewEvent % events.Count] );
		_previewEvent++;
		_previewEventAt = t + PreviewEventSeconds;
	}

	// Where a preview's trail is pulled to now, in the body's frame: a sideways figure-eight round its joint
	static Vector3 PreviewSway( Rotation frame, float t, float scale )
	{
		var a = t * PreviewSwayTurns * MathF.PI * 2f;
		return (frame.Right * (MathF.Sin( a ) * PreviewSwayWide) + frame.Up * (MathF.Sin( a * 2f ) * PreviewSwayHigh)) * scale;
	}

	// What the script and the layers asked to play this frame, through the listener's limits (PicassoFxSoundPlayer); a
	// still or a paused preview plays nothing
	void PlaySounds( PicassoFxActor actor, CameraComponent camera )
	{
		var calls = _machine.Extras.Sounds;
		if ( calls.Pending == 0 ) return;
		if ( Sounds is not null && !Paused && camera.IsValid() )
		{
			var listener = camera.WorldPosition;
			for ( int i = 0; i < calls.Pending; i++ )
			{
				var call = calls.PendingAt( i );
				var at = call.Layer >= 0 && call.Layer < Effect.Layers.Count ? Effect.Layers[call.Layer].Extras.DrawnAt : Effect.Anchor + Vector3.Up * SoundHeight;
				Sounds.Play( actor.Id, actor.IsLocal, call, at, listener );
			}
		}
		calls.Clear();
	}

	// The face and the body overlay over the wearer: one of each a player (the first run to ask has it until it lets go)
	void Wearer( PicassoFxBody body, PicassoFxActor actor, float dt )
	{
		var renderer = body.Renderer;
		Effect.Face.Step( dt );
		Effect.Overlay.Step( dt );

		var wantsFace = Effect.Face.Active && !Effect.Hidden;
		if ( wantsFace && actor.FaceOwner is null ) actor.FaceOwner = this;
		if ( actor.FaceOwner == this )
		{
			if ( wantsFace && renderer.IsValid() ) _face.Apply( renderer, Effect.Face );
			else
			{
				_face.Restore();
				actor.FaceOwner = null;
			}
		}

		var wantsOverlay = Effect.Overlay.Drawn && !Effect.Hidden;
		if ( wantsOverlay && actor.OverlayOwner is null ) actor.OverlayOwner = this;
		if ( actor.OverlayOwner == this )
		{
			var drawn = wantsOverlay && renderer.IsValid() && (Caps is null || Caps.TakeOverlay());
			_overlay.Draw( renderer, Effect.Overlay, drawn, Heavy );
			if ( !wantsOverlay ) actor.OverlayOwner = null;
		}
	}

	// Whether this is your own character seen through Sandbox's first-person camera (not third person, not the menu's
	// camera, which turns ThirdPerson on and camera controls off while it is held)
	static bool InFirstPerson( PicassoFxActor actor )
	{
		var player = actor.Controller;
		return player.IsValid() && !player.IsProxy && player.UseCameraControls && !player.ThirdPerson;
	}

	// The script's inputs from the body and its player this frame
	void Read( PicassoFxActor actor, float dt )
	{
		var e = Effect;
		e.T = Time.Now - _startedAt;
		e.Dt = dt;
		e.Health = actor.Health;
		e.Alive = actor.Alive;
		e.Sprinting = actor.Sprinting;
		e.Weapon = actor.Weapon;
		e.Keys = actor.Keys;
		e.Clock = Time.Now;
		e.IdleTime = actor.IdleTime;
		e.InWater = actor.InWater;
		e.WaterDepth = actor.WaterDepth;
		if ( PreviewAll )
		{
			e.Moving = true;
			e.Sprinting = true;
			e.Grounded = true;
			e.Speed = PretendSpeed;
			e.Velocity = Vector3.Forward * PretendSpeed;
			return;
		}
		var player = actor.Controller;
		if ( !player.IsValid() ) return;

		var velocity = player.Velocity;
		e.Velocity = velocity;
		e.Speed = velocity.Length;
		e.Grounded = player.IsOnGround;
		e.Crouching = player.IsDucking;
		e.Moving = velocity.WithZ( 0f ).Length > MovingSpeed;
	}

	// Footsteps from the feet's heights over the ground: a foot that was lifted and comes down while walking on the
	// ground is a step (at most FootstepsPerSecond a second)
	void Feet( PicassoFxBody body, Vector3 ground, float dt )
	{
		var e = Effect;
		_steps = MathF.Min( _steps + dt * PicassoFxCaps.FootstepsPerSecond, 2f );
		var scale = body.Scale;
		var left = body.Place( PicassoFxJoints.LeftFoot ).z - ground.z;
		var right = body.Place( PicassoFxJoints.RightFoot ).z - ground.z;
		var walking = e.Grounded && e.Moving;
		if ( _leftDown && left > FootUp * scale ) _leftDown = false;
		else if ( !_leftDown && left < FootDown * scale )
		{
			_leftDown = true;
			if ( walking ) Stepped( PicassoFxWhen.LeftFoot );
		}
		if ( _rightDown && right > FootUp * scale ) _rightDown = false;
		else if ( !_rightDown && right < FootDown * scale )
		{
			_rightDown = true;
			if ( walking ) Stepped( PicassoFxWhen.RightFoot );
		}
	}

	void Stepped( int foot )
	{
		if ( _steps < 1f ) return;
		_steps -= 1f;
		Effect.Feet = Effect.Feet | foot;
		Effect.Happened( PicassoFxWhen.OnFootstep );
	}

	// The moments of this frame without running any function (scripts off): layers' When still sees them
	void MarkMoments( PicassoFxActor actor )
	{
		var e = Effect;
		if ( _wasGrounded && !e.Grounded && e.Velocity.z > JumpSpeed ) e.Happened( PicassoFxWhen.OnJump );
		if ( !_wasGrounded && e.Grounded ) e.Happened( PicassoFxWhen.OnLand );
		if ( e.Moving != _wasMoving ) e.Happened( e.Moving ? PicassoFxWhen.OnStartMoving : PicassoFxWhen.OnStopMoving );
		if ( e.Crouching != _wasCrouching ) e.Happened( e.Crouching ? PicassoFxWhen.OnCrouch : PicassoFxWhen.OnUncrouch );
		if ( e.Sprinting && !_wasSprinting ) e.Happened( PicassoFxWhen.OnSprint );
		if ( _lastSpeed - e.Speed >= ImpactSpeed ) e.Happened( PicassoFxWhen.OnImpact );
		var weapon = e.Weapon.Name ?? "";
		if ( weapon != _lastWeapon ) e.Happened( weapon == "" ? PicassoFxWhen.OnHolster : PicassoFxWhen.OnEquip );
		Remember( weapon );
		for ( int i = 0; i < actor.EventCount; i++ ) Mark( actor.Events[i] );
	}

	void Remember( string weapon )
	{
		var e = Effect;
		_wasGrounded = e.Grounded;
		_wasMoving = e.Moving;
		_wasCrouching = e.Crouching;
		_wasSprinting = e.Sprinting;
		_lastFall = MathF.Max( 0f, -e.Velocity.z );
		_lastSpeed = e.Speed;
		_lastWeapon = weapon;
	}

	// The events asked for by name (Fire), as if they happened: each marks its moment, and (scripts running) goes to its
	// function; a shot from the muzzle (the right hand without a weapon) along the aim (the body's facing), no hit
	int Fired( PicassoFxBody body, int budget, bool scripts )
	{
		var e = Effect;
		var used = 0;
		for ( int i = 0; i < _fired.Count; i++ )
		{
			var word = _fired[i];
			var kind = FiredKind( word );
			if ( kind > 0 )
			{
				var happened = new PicassoFxEvent();
				happened.Kind = kind;
				if ( kind == PicassoFxEvent.Shoot )
				{
					var armed = (e.Weapon.Name ?? "") != "";
					var from = armed ? e.Weapon.Muzzle : body.Place( PicassoFxJoints.RightHand );
					var aim = armed && e.Weapon.Aim.LengthSquared > 0.0001f ? e.Weapon.Aim.Normal : body.Facing.Forward;
					happened.From = from;
					happened.To = from + aim * FiredShotReach;
					happened.Text = e.Weapon.Name ?? "";
				}
				else if ( kind == PicassoFxEvent.Hit || kind == PicassoFxEvent.Hurt )
				{
					happened.Text = "torso";
					happened.Part = "torso";
					if ( kind == PicassoFxEvent.Hurt ) happened.Number = FiredDamage;
				}
				Mark( happened );
				if ( scripts && used < budget ) used += Deliver( happened, budget - used );
				continue;
			}

			var moment = -1;
			var function = -1;
			if ( word == "jump" ) { moment = PicassoFxWhen.OnJump; function = _onJump; }
			else if ( word == "crouch" ) { moment = PicassoFxWhen.OnCrouch; function = _onCrouch; }
			else if ( word == "uncrouch" ) { moment = PicassoFxWhen.OnUncrouch; function = _onUncrouch; }
			else if ( word == "sprint" ) { moment = PicassoFxWhen.OnSprint; function = _onSprint; }
			else if ( word == "stopsprint" ) function = _onStopSprint;
			else if ( word == "startmoving" ) { moment = PicassoFxWhen.OnStartMoving; function = _onStartMoving; }
			else if ( word == "stopmoving" ) { moment = PicassoFxWhen.OnStopMoving; function = _onStopMoving; }
			else if ( word == "land" ) moment = PicassoFxWhen.OnLand;
			if ( moment >= 0 ) e.Happened( moment );
			if ( !scripts || used >= budget ) continue;
			if ( word == "land" )
			{
				if ( _onLand < 0 ) continue;
				body.Locate( PicassoFxJoints.Ground );
				if ( _landObject )
				{
					_land.Force = FiredFallSpeed;
					_land.Place = body.At;
					_land.InWater = e.InWater;
					_land.Surface = "";
					_machine.ArgumentObject( 0, _land );
				}
				else _machine.ArgumentNumber( 0, FiredFallSpeed );
				used += Run( _onLand, 1, budget - used );
				continue;
			}
			used += Run( function, 0, budget - used );
		}
		_fired.Clear();
		return used;
	}

	// The events since last frame: the body's (jumps, landing, moving, crouching, running, steps, impacts, weapons, idle), then the player's
	int Events( PicassoFxActor actor, PicassoFxBody body, Vector3 ground, int budget )
	{
		var e = Effect;
		var used = 0;
		if ( _wasGrounded && !e.Grounded && e.Velocity.z > JumpSpeed )
		{
			e.Happened( PicassoFxWhen.OnJump );
			used += Run( _onJump, 0, budget - used );
		}
		if ( !_wasGrounded && e.Grounded )
		{
			e.Happened( PicassoFxWhen.OnLand );
			if ( _onLand >= 0 )
			{
				if ( _landObject )
				{
					_land.Force = MathF.Min( _lastFall, PicassoFxCaps.MostLandSpeed );
					_land.Place = ground;
					_land.InWater = e.InWater;
					_land.Surface = e.InWater ? "water" : SurfaceUnder( actor, ground );
					_machine.ArgumentObject( 0, _land );
				}
				else _machine.ArgumentNumber( 0, MathF.Min( _lastFall, PicassoFxCaps.MostLandSpeed ) );
				used += Run( _onLand, 1, budget - used );
			}
		}

		if ( e.Moving != _wasMoving )
		{
			e.Happened( e.Moving ? PicassoFxWhen.OnStartMoving : PicassoFxWhen.OnStopMoving );
			used += Run( e.Moving ? _onStartMoving : _onStopMoving, 0, budget - used );
		}
		if ( e.Crouching != _wasCrouching )
		{
			e.Happened( e.Crouching ? PicassoFxWhen.OnCrouch : PicassoFxWhen.OnUncrouch );
			used += Run( e.Crouching ? _onCrouch : _onUncrouch, 0, budget - used );
		}
		if ( e.Sprinting != _wasSprinting )
		{
			if ( e.Sprinting ) e.Happened( PicassoFxWhen.OnSprint );
			used += Run( e.Sprinting ? _onSprint : _onStopSprint, 0, budget - used );
		}

		// Each foot that stepped this frame (Feet found them)
		if ( (e.Feet & PicassoFxWhen.LeftFoot) != 0 ) used += Footstep( actor, body, PicassoFxJoints.LeftFoot, budget - used );
		if ( (e.Feet & PicassoFxWhen.RightFoot) != 0 ) used += Footstep( actor, body, PicassoFxJoints.RightFoot, budget - used );

		var lost = _lastSpeed - e.Speed;
		if ( lost >= ImpactSpeed )
		{
			e.Happened( PicassoFxWhen.OnImpact );
			if ( _onImpact >= 0 )
			{
				_machine.ArgumentNumber( 0, MathF.Min( lost, PicassoFxCaps.MostLandSpeed ) );
				used += Run( _onImpact, 1, budget - used );
			}
		}

		// A weapon taken out (or another) and put away, from the name held
		var weapon = e.Weapon.Name ?? "";
		if ( weapon != _lastWeapon )
		{
			if ( weapon == "" )
			{
				e.Happened( PicassoFxWhen.OnHolster );
				used += Run( _onHolster, 0, budget - used );
			}
			else
			{
				e.Happened( PicassoFxWhen.OnEquip );
				if ( _onEquip >= 0 )
				{
					_machine.ArgumentText( 0, weapon );
					used += Run( _onEquip, 1, budget - used );
				}
			}
		}

		// Idle after IdleSeconds still; awake again on the first move
		var idle = e.IdleTime >= IdleSeconds;
		if ( idle != _wasIdle )
		{
			_wasIdle = idle;
			if ( idle && _onIdle >= 0 )
			{
				_machine.ArgumentNumber( 0, e.IdleTime );
				used += Run( _onIdle, 1, budget - used );
			}
			else if ( !idle ) used += Run( _onWake, 0, budget - used );
		}

		// The shared beat, and the emote the wearer starts or ends
		var beat = _machine.Extras.Shows.Beat;
		if ( beat.Due( e.Clock ) && _onBeat >= 0 )
		{
			_machine.ArgumentNumber( 0, beat.Last );
			used += Run( _onBeat, 1, budget - used );
		}
		var emote = _machine.Extras.Wearer.Emote;
		if ( emote != _lastEmote )
		{
			_lastEmote = emote;
			if ( _onEmote >= 0 )
			{
				_machine.ArgumentText( 0, emote );
				used += Run( _onEmote, 1, budget - used );
			}
		}

		// What the wearer's effects signalled last frame (this one's own signals too), each once
		var reacts = _machine.Extras.Reacts;
		var signals = reacts.Signals;
		for ( int i = 0; i < signals.HeardCount && _onSignal >= 0 && used < budget; i++ )
		{
			reacts.HandlingDepth = signals.HeardDepth( i );
			_machine.ArgumentText( 0, signals.HeardName( i ) );
			used += Run( _onSignal, 1, budget - used );
		}
		reacts.HandlingDepth = -1;

		// Batch 6: the physgun's grab and drop, the toolgun's use
		if ( used < budget ) used += _extras.RigEvents( actor, budget - used );

		Remember( weapon );

		for ( int i = 0; i < actor.EventCount; i++ )
		{
			var happened = actor.Events[i];
			Mark( happened );
			if ( used < budget ) used += Deliver( happened, budget - used );
		}
		return used;
	}

	// A footstep to OnFootstep: the foot, the speed, the surface under it
	int Footstep( PicassoFxActor actor, PicassoFxBody body, int foot, int budget )
	{
		if ( _onFootstep < 0 ) return 0;
		if ( _stepObject )
		{
			var at = body.Place( foot );
			_step.Foot = foot;
			_step.Speed = Effect.Speed;
			_step.Place = at;
			_step.InWater = Effect.InWater;
			_step.Surface = Effect.InWater ? "water" : SurfaceUnder( actor, at );
			_machine.ArgumentObject( 0, _step );
		}
		else _machine.ArgumentNumber( 0, foot );
		return Run( _onFootstep, 1, budget );
	}

	// The surface word under a place (a step's foot, a landing): one short trace down, the wearer's own body left out.
	// The trace is built once a wearer (a builder read from Scene.Trace is copied onto the heap each time)
	SceneTrace _under;
	GameObject _underFor;

	string SurfaceUnder( PicassoFxActor actor, Vector3 at )
	{
		var player = actor.Controller;
		if ( !player.IsValid() || !_root.IsValid() ) return "";
		if ( _underFor != player.GameObject )
		{
			_underFor = player.GameObject;
			_under = _root.Scene.Trace.IgnoreGameObjectHierarchy( _underFor ).WithoutTags( "playercontroller" );
		}
		var trace = _under.Ray( at + Vector3.Up * 8f, at - Vector3.Up * SurfaceReach ).Run();
		if ( !trace.Hit || trace.Surface is null ) return "";
		return PicassoFxStep.SurfaceOf( trace.Surface.ResourceName );
	}

	// The moment a player's event is, for layers' When
	void Mark( PicassoFxEvent happened )
	{
		var e = Effect;
		switch ( happened.Kind )
		{
			case PicassoFxEvent.Death: e.Happened( PicassoFxWhen.OnDeath ); return;
			case PicassoFxEvent.Respawn: e.Happened( PicassoFxWhen.OnRespawn ); return;
			case PicassoFxEvent.Shoot:
				e.Happened( PicassoFxWhen.OnShoot );
				e.ShotFrom = happened.From;
				e.ShotTo = happened.To;
				e.HasShot = true;
				return;
			case PicassoFxEvent.Reload: e.Happened( PicassoFxWhen.OnReload ); return;
			case PicassoFxEvent.Hit: e.Happened( PicassoFxWhen.OnHit ); return;
			case PicassoFxEvent.Hurt: e.Happened( PicassoFxWhen.OnHurt ); return;
			case PicassoFxEvent.Kill: e.Happened( PicassoFxWhen.OnKill ); return;
			case PicassoFxEvent.Key: e.Happened( PicassoFxWhen.OnKey ); return;
		}
	}

	// One of the player's events to its function, with its arguments
	int Deliver( PicassoFxEvent happened, int budget )
	{
		var kind = happened.Kind;
		if ( kind <= 0 || kind >= PicassoFxEvent.Kinds ) return 0;
		var function = _onEvent[kind];
		var used = 0;
		// A key's press goes to OnKeyDown as well as OnKey
		if ( kind == PicassoFxEvent.Key && _onKeyDown >= 0 )
		{
			_machine.ArgumentText( 0, happened.Text );
			used += Run( _onKeyDown, 1, budget );
		}
		if ( function < 0 ) return used;

		switch ( kind )
		{
			case PicassoFxEvent.Shoot:
				_shot.Take( happened );
				_machine.ArgumentObject( 0, _shot );
				return used + Run( function, 1, budget - used );
			case PicassoFxEvent.WeaponChange:
			case PicassoFxEvent.Hit:
			case PicassoFxEvent.Key:
			case PicassoFxEvent.KeyUp:
			case PicassoFxEvent.Use:
			case PicassoFxEvent.Touch:
			case PicassoFxEvent.Shot:
				_machine.ArgumentText( 0, happened.Text );
				return used + Run( function, 1, budget - used );
			case PicassoFxEvent.Hurt:
				var damage = Math.Clamp( PicassoFxCaps.Clean( happened.Number ), 0f, PicassoFxCaps.MostDamage );
				if ( _hurtObject )
				{
					_hurt.Amount = damage;
					_hurt.Part = happened.Text;
					var way = happened.To - happened.From;
					_hurt.Direction = happened.From.LengthSquared > 0f && way.LengthSquared > 0.0001f && PicassoFxCaps.Finite( way ) ? way.Normal : Vector3.Zero;
					_machine.ArgumentObject( 0, _hurt );
					return used + Run( function, 1, budget - used );
				}
				_machine.ArgumentText( 0, happened.Text );
				_machine.ArgumentNumber( 1, damage );
				return used + Run( function, 2, budget - used );
		}

		return used + Run( function, 0, budget - used );
	}

	int Particles( PicassoFxLayer layer, int budget )
	{
		var used = 0;
		_particle.Layer = layer;
		for ( int i = 0; i < layer.Swarm.Count && used < budget; i++ )
		{
			_particle.Index = i;
			_machine.ArgumentObject( 0, _particle );
			used += Run( layer.ParticleFunction, 1, budget - used );
		}

		return used;
	}

	// The layer's sprites' moments this frame (dying, hitting, being made) to its OnDie / OnHit / OnSpawn
	int Moments( PicassoFxLayer layer, int budget )
	{
		var used = 0;
		var moments = layer.Swarm.Extras;
		for ( int m = 0; m < moments.MomentCount && used < budget; m++ )
		{
			var function = PicassoFxRunExtras.FunctionOf( layer, moments.MomentKind[m] );
			if ( function < 0 ) continue;
			_extras.Take( layer, m );
			_machine.ArgumentObject( 0, _extras.Spark );
			used += Run( function, 1, budget - used );
		}

		_extras.Done();
		return used;
	}

	int Run( int function, int count, int budget )
	{
		if ( function < 0 || budget <= 0 ) return 0;
		_extras.Seed( function );
		if ( !_machine.Call( function, count, budget ) ) SetError( _machine.Fault, _machine.FaultLine );
		return _machine.Used;
	}

	// Lights riding a layer's sprites: each takes one of the player's lights (and, for another player, everyone's)
	int TakeLights( int wanted, PicassoFxAllowance allowance )
	{
		var given = 0;
		for ( int i = 0; i < wanted; i++ )
		{
			if ( !allowance.TakeLayer( PicassoFxLayer.KindLight ) ) break;
			if ( Caps is not null && !Caps.TakeLayer( PicassoFxLayer.KindLight ) ) break;
			given++;
		}
		return given;
	}

	// The frame a layer's facing puts it in: x right, y up, out forward (see PicassoFxSwarm)
	static Rotation Facing( int facing, Rotation body, Vector3 place, CameraComponent camera )
	{
		switch ( facing )
		{
			case PicassoFxLibrary.FacingBack: return body * Rotation.FromYaw( 180f );
			case PicassoFxLibrary.FacingLeft: return body * Rotation.FromYaw( 90f );
			case PicassoFxLibrary.FacingRight: return body * Rotation.FromYaw( -90f );
			// Lying flat: out points down, so y runs forward and x stays right
			case PicassoFxLibrary.FacingFlat: return body * Rotation.FromPitch( 90f );
			// Out straight up (or down), y still forward
			case PicassoFxLibrary.FacingUp: return body * Rotation.FromPitch( -90f );
			case PicassoFxLibrary.FacingDown: return body * Rotation.FromPitch( 90f );
			case PicassoFxLibrary.FacingCamera:
				if ( !camera.IsValid() ) return body;
				var away = place - camera.WorldPosition;
				return away.LengthSquared > 0.01f ? Rotation.LookAt( away.Normal, Vector3.Up ) : body;
		}

		return body;
	}

	// Takes a sprite layer's simulation from its player's allowance and (another player's) everyone's: its kept sprites, or
	// all it could have out
	bool Simulate( PicassoFxLayer layer, PicassoFxAllowance allowance )
	{
		var count = layer.Keep > 0 ? layer.Keep : PicassoFxSwarm.Most;
		return allowance.TakeSimulated( count ) && (Caps is null || Caps.TakeSimulated( count ));
	}

	void SetError( string why, int line )
	{
		if ( Error is not null ) return;
		Error = why;
		ErrorLine = line;
	}

	/// <summary>Removes its objects, and gives the wearer's face and body back.</summary>
	public void Stop()
	{
		_face.Restore();
		_extras?.Stop();
		_overlay.Remove();
		if ( _actor is not null )
		{
			if ( _actor.FaceOwner == this ) _actor.FaceOwner = null;
			if ( _actor.OverlayOwner == this ) _actor.OverlayOwner = null;
		}
		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_objects.Clear();
	}

	/// <summary>Puts <paramref name="tag"/> on its objects (they pass it to everything under them): a still camera that draws only its tag sees it.</summary>
	public void Tag( string tag )
	{
		if ( _root.IsValid() && !string.IsNullOrEmpty( tag ) ) _root.Tags.Add( tag );
	}

	/// <summary>Shows or hides its objects (another player's effect beyond sight is hidden, not ticked).</summary>
	public void Show( bool shown )
	{
		if ( _root.IsValid() && _root.Enabled != shown ) _root.Enabled = shown;
		if ( !shown ) _overlay.Hide();
	}
}
