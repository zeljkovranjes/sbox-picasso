/// <summary>
/// One effect running on a character (yours or another player's): its script's machine, the effect it built, and an object per layer under
/// one local root. Each frame it reads the body and its player (<see cref="PicassoFxActor"/>) for the script's inputs
/// and events, runs the events and <c>OnUpdate</c>, moves the sprites and runs their particle function, all within one
/// instruction budget, then places its layers (held to the player's effects budget) and its tracers. A script that
/// faults keeps what it last set; <see cref="Error"/> says what went wrong and where.
/// </summary>
public sealed class PicassoEffectRun
{
	/// <summary>How many instructions building an effect may take (the script's top, once).</summary>
	public const int BuildBudget = 30000;

	// Moving: faster than this along the ground (inches a second)
	const float MovingSpeed = 10f;
	// Jumping: leaving the ground at least this fast upwards
	const float JumpSpeed = 50f;
	// The event kinds there are (see PicassoFxEvent), for the table of their functions
	const int EventKinds = 10;

	PicassoFxMachine _machine;
	PicassoFxShapeGeometry _geometry = new PicassoFxShapeGeometry();
	PicassoFxParticle _particle = new PicassoFxParticle();
	PicassoFxShot _shot = new PicassoFxShot();
	GameObject _root;
	List<PicassoFxLayerObject> _objects = new List<PicassoFxLayerObject>();
	PicassoFxTracerDrawer _tracers;

	int _onUpdate;
	int _onJump;
	int _onLand;
	int _onStartMoving;
	int _onStopMoving;
	int _onCrouch;
	int _onUncrouch;
	int _onSprint;
	int _onStopSprint;
	// By PicassoFxEvent kind: the function each runs, -1 for none
	int[] _onEvent = new int[EventKinds];

	bool _wasGrounded = true;
	bool _wasMoving;
	bool _wasCrouching;
	bool _wasSprinting;
	float _lastFall;
	float _startedAt;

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

	/// <summary>What went wrong (compiling, building or running), with its line; null when nothing has.</summary>
	public string Error { get; private set; }
	public int ErrorLine { get; private set; }

	/// <summary>What the script printed.</summary>
	public List<string> Printed => _machine is null ? new List<string>() : _machine.Printed;

	public PicassoEffectRun( string id, string source, PicassoFxProgram program )
	{
		Id = id;
		Source = source;
		Program = program;
		for ( int i = 0; i < EventKinds; i++ ) _onEvent[i] = -1;
		if ( !program.IsGood ) SetError( program.Errors[0].Message, program.Errors[0].Line );
	}

	/// <summary>Runs the script's top and makes the layers' objects in <paramref name="scene"/>. False when it can't run.</summary>
	public bool Build( PicassoFxLibrary library, Scene scene )
	{
		IsBuilt = true;
		if ( !Program.IsGood ) return false;

		_machine = new PicassoFxMachine( library, Program, Effect );
		if ( !_machine.Build( BuildBudget ) )
		{
			SetError( _machine.Fault, _machine.FaultLine );
			return false;
		}

		_onUpdate = _machine.FunctionOf( "OnUpdate" );
		_onJump = _machine.FunctionOf( "OnJump" );
		_onLand = _machine.FunctionOf( "OnLand" );
		_onStartMoving = _machine.FunctionOf( "OnStartMoving" );
		_onStopMoving = _machine.FunctionOf( "OnStopMoving" );
		_onCrouch = _machine.FunctionOf( "OnCrouch" );
		_onUncrouch = _machine.FunctionOf( "OnUncrouch" );
		_onSprint = _machine.FunctionOf( "OnSprint" );
		_onStopSprint = _machine.FunctionOf( "OnStopSprint" );
		for ( int kind = 1; kind < EventKinds; kind++ ) _onEvent[kind] = _machine.FunctionOf( PicassoFxEvent.FunctionOf( kind ) );
		_startedAt = Time.Now;

		_root = scene.CreateObject( true );
		_root.Name = "Picasso effect: " + (Effect.Name == "" ? Id : Effect.Name);
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = _root.Flags | GameObjectFlags.NotSaved;
		foreach ( var layer in Effect.Layers ) _objects.Add( new PicassoFxLayerObject( _root, layer ) );
		_tracers = new PicassoFxTracerDrawer( _root );
		return true;
	}

	/// <summary>Whether the script has a function for events of <paramref name="kind"/> (see <see cref="PicassoFxEvent"/>), once built.</summary>
	public bool Listens( int kind ) => kind > 0 && kind < EventKinds && _onEvent[kind] >= 0 && ScriptsRun;

	/// <summary>How many objects it shows on (its root and one per layer), for checks.</summary>
	public int ObjectCount => _root.IsValid() ? 1 + _objects.Count : 0;

	/// <summary>
	/// Moves it on one frame on <paramref name="body"/> for <paramref name="actor"/> (inputs and this frame's events);
	/// scripts get at most <paramref name="budget"/> instructions; its layers take from <paramref name="allowance"/>.
	/// Returns how many instructions they used.
	/// </summary>
	public int Tick( PicassoFxBody body, PicassoFxActor actor, CameraComponent camera, float dt, int budget, PicassoFxAllowance allowance )
	{
		if ( _machine is null || !_root.IsValid() ) return 0;

		var left = budget;
		Read( actor, dt );
		Effect.Step();
		if ( ScriptsRun )
		{
			left -= Events( actor, left );
			if ( _onUpdate >= 0 && left > 0 )
			{
				_machine.ArgumentNumber( 0, dt );
				left -= Run( _onUpdate, 1, left );
			}
		}

		var scale = body.Scale;
		var hidden = Effect.Hidden;
		var firstPerson = InFirstPerson( actor );
		for ( int i = 0; i < Effect.Layers.Count; i++ )
		{
			var layer = Effect.Layers[i];
			var place = body.Place( Effect.JointOf( layer ) ) + body.Facing * ((Effect.Offset + layer.Offset) * scale);
			var facing = Facing( layer.Facing, body.Facing, place, camera );
			var sprite = layer.Kind == PicassoFxLayer.KindSprite;
			if ( sprite )
			{
				layer.Swarm.Step( layer, dt, place, facing, scale, _geometry, !hidden );
				if ( ScriptsRun && layer.ParticleFunction >= 0 ) left -= Particles( layer, left );
			}

			// A hidden effect keeps showing the sprites already out (bursts), not its kept sprites or other layers
			var visible = sprite ? !(hidden && layer.Keep > 0) && layer.Swarm.Count > 0 : !hidden && !layer.Off;
			var allowed = visible && allowance.TakeLayer( layer.Kind );
			var sprites = allowed && sprite ? allowance.TakeSprites( layer.Swarm.Count ) : 0;
			var turn = facing * Rotation.From( layer.Turn.x, layer.Turn.y, layer.Turn.z ) * Rotation.FromRoll( Effect.T * layer.Spin );
			_objects[i].Show( layer, place, facing, turn, scale, allowed, sprites );
			// Sparks put at world places (where a shot hit) stay in view, as the hands' and the weapon's effects do
			_objects[i].HideFromViewer( firstPerson && !PicassoFxJoints.SeenInFirstPerson( Effect.JointOf( layer ) ) && !(sprite && layer.Swarm.EmitsAtPlaces) );
		}

		Effect.Tracers.Step( dt );
		_tracers.Draw( Effect.Tracers, scale );
		return budget - left;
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
		var player = actor.Controller;
		if ( !player.IsValid() ) return;

		var velocity = player.Velocity;
		e.Velocity = velocity;
		e.Speed = velocity.Length;
		e.Grounded = player.IsOnGround;
		e.Crouching = player.IsDucking;
		e.Moving = velocity.WithZ( 0f ).Length > MovingSpeed;
	}

	// The events since last frame: the body's (jumps, landing, moving, crouching, running), then the player's
	int Events( PicassoFxActor actor, int budget )
	{
		var e = Effect;
		var used = 0;
		if ( _wasGrounded && !e.Grounded && e.Velocity.z > JumpSpeed ) used += Run( _onJump, 0, budget - used );
		if ( !_wasGrounded && e.Grounded && _onLand >= 0 )
		{
			_machine.ArgumentNumber( 0, _lastFall );
			used += Run( _onLand, 1, budget - used );
		}

		if ( e.Moving != _wasMoving ) used += Run( e.Moving ? _onStartMoving : _onStopMoving, 0, budget - used );
		if ( e.Crouching != _wasCrouching ) used += Run( e.Crouching ? _onCrouch : _onUncrouch, 0, budget - used );
		if ( e.Sprinting != _wasSprinting ) used += Run( e.Sprinting ? _onSprint : _onStopSprint, 0, budget - used );

		_wasGrounded = e.Grounded;
		_wasMoving = e.Moving;
		_wasCrouching = e.Crouching;
		_wasSprinting = e.Sprinting;
		_lastFall = MathF.Max( 0f, -e.Velocity.z );

		for ( int i = 0; i < actor.EventCount && used < budget; i++ ) used += Deliver( actor.Events[i], budget - used );
		return used;
	}

	// One of the player's events to its function, with its arguments
	int Deliver( PicassoFxEvent happened, int budget )
	{
		var kind = happened.Kind;
		if ( kind <= 0 || kind >= EventKinds ) return 0;
		var function = _onEvent[kind];
		if ( function < 0 ) return 0;

		switch ( kind )
		{
			case PicassoFxEvent.Shoot:
				_shot.Take( happened );
				_machine.ArgumentObject( 0, _shot );
				return Run( function, 1, budget );
			case PicassoFxEvent.WeaponChange:
			case PicassoFxEvent.Hit:
			case PicassoFxEvent.Key:
				_machine.ArgumentText( 0, happened.Text );
				return Run( function, 1, budget );
			case PicassoFxEvent.Hurt:
				_machine.ArgumentText( 0, happened.Text );
				_machine.ArgumentNumber( 1, happened.Number );
				return Run( function, 2, budget );
		}

		return Run( function, 0, budget );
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

	int Run( int function, int count, int budget )
	{
		if ( function < 0 || budget <= 0 ) return 0;
		if ( !_machine.Call( function, count, budget ) ) SetError( _machine.Fault, _machine.FaultLine );
		return _machine.Used;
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
			case PicassoFxLibrary.FacingCamera:
				if ( !camera.IsValid() ) return body;
				var away = place - camera.WorldPosition;
				return away.LengthSquared > 0.01f ? Rotation.LookAt( away.Normal, Vector3.Up ) : body;
		}

		return body;
	}

	void SetError( string why, int line )
	{
		if ( Error is not null ) return;
		Error = why;
		ErrorLine = line;
	}

	/// <summary>Removes its objects.</summary>
	public void Stop()
	{
		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_objects.Clear();
	}

	/// <summary>Shows or hides its objects (another player's effect beyond sight is hidden, not ticked).</summary>
	public void Show( bool shown )
	{
		if ( _root.IsValid() && _root.Enabled != shown ) _root.Enabled = shown;
	}
}
