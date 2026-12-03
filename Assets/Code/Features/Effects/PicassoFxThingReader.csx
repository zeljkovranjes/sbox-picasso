/// <summary>
/// Reads a thing for its scripts and rules (<see cref="PicassoFxThing"/>) and does its own actions, through the Sandbox
/// game's entity components where it has them: a <c>ThrusterEntity</c> (active while its flame shows; on/off thrust),
/// <c>BalloonEntity</c> (pops the game's way: its pop effect, its pop sound, gone), <c>WheelEntity</c> (active while
/// turning; brake), <c>HoverballEntity</c> (active while enabled; on/off/toggle), <c>PointLightEntity</c> and
/// <c>SpotLightEntity</c> (lamps: active while on; on/off/toggle), <c>ButtonEntity</c> (active while pressed) and
/// <c>EmitterEntity</c> (active while emitting). Anything else: a "prop" with a rigidbody, else of no kind; never
/// active, no actions. Speed is its rigidbody's; Ground is its height above what is under it, looked at four times a
/// second.
/// </summary>
public sealed class PicassoFxThingReader
{
	const float GroundSeconds = 0.25f;
	const float GroundReach = 20000f;
	// A wheel turning this fast (radians a second) counts as active
	const float TurningSpeed = 1f;
	const string PopSoundPath = "entities/balloon/sounds/balloon_pop.sound";

	/// <summary>Fills <paramref name="t"/> from <paramref name="thing"/> for this frame (<paramref name="on"/> keeps the ground look's timing).</summary>
	public static void Read( GameObject thing, PicassoFxObjectEffects on, PicassoFxThing t )
	{
		var now = Time.Now;
		if ( on.BornAt < 0f ) on.BornAt = now;
		t.Alive = now - on.BornAt;
		var body = thing.Components.Get<Rigidbody>();
		t.Speed = body is not null && body.IsValid() ? body.Velocity.Length : 0f;
		t.Height = thing.WorldPosition.z;
		if ( now - on.GroundAt >= GroundSeconds || now < on.GroundAt )
		{
			on.GroundAt = now;
			var from = thing.WorldPosition;
			var trace = thing.Scene.Trace.Ray( from, from + Vector3.Down * GroundReach ).IgnoreGameObjectHierarchy( thing ).WithoutTags( "trigger" ).Run();
			on.Ground = trace.Hit ? MathF.Max( 0f, from.z - trace.HitPosition.z ) : GroundReach;
		}
		t.Ground = on.Ground;

		var thruster = thing.Components.Get<ThrusterEntity>();
		if ( thruster is not null )
		{
			t.Kind = "thruster";
			t.Active = on.ThrustOn || (thruster.OnEffect is not null && thruster.OnEffect.IsValid() && thruster.OnEffect.Enabled);
			return;
		}
		if ( thing.Components.Get<BalloonEntity>() is not null )
		{
			t.Kind = "balloon";
			t.Active = false;
			return;
		}
		var wheel = thing.Components.Get<WheelEntity>();
		if ( wheel is not null )
		{
			t.Kind = "wheel";
			t.Active = body is not null && body.IsValid() && body.AngularVelocity.Length > TurningSpeed;
			return;
		}
		var hoverball = thing.Components.Get<HoverballEntity>();
		if ( hoverball is not null )
		{
			t.Kind = "hoverball";
			t.Active = hoverball.IsEnabled;
			return;
		}
		var point = thing.Components.Get<PointLightEntity>();
		if ( point is not null )
		{
			t.Kind = "lamp";
			t.Active = point.On;
			return;
		}
		var spot = thing.Components.Get<SpotLightEntity>();
		if ( spot is not null )
		{
			t.Kind = "lamp";
			t.Active = spot.On;
			return;
		}
		var button = thing.Components.Get<ButtonEntity>();
		if ( button is not null )
		{
			t.Kind = "button";
			t.Active = button.IsPressed;
			return;
		}
		var emitter = thing.Components.Get<EmitterEntity>();
		if ( emitter is not null )
		{
			t.Kind = "emitter";
			t.Active = emitter.IsEmitting;
			return;
		}
		t.Kind = body is not null ? "prop" : "";
		t.Active = false;
	}

	/// <summary>
	/// Does <paramref name="word"/> to <paramref name="thing"/> where it can. <paramref name="owner"/>: this machine
	/// owns the thing's network object (pops and thrust happen only there, so once for everyone); a lamp switches on
	/// every machine (each runs the same rules). Unknown things and words do nothing.
	/// </summary>
	public static void Do( GameObject thing, PicassoFxObjectEffects on, string word, bool owner )
	{
		var point = thing.Components.Get<PointLightEntity>();
		if ( point is not null )
		{
			point.On = word == "on" || (word == "toggle" && !point.On) || (word != "off" && word != "toggle" && point.On);
			return;
		}
		var spot = thing.Components.Get<SpotLightEntity>();
		if ( spot is not null )
		{
			spot.On = word == "on" || (word == "toggle" && !spot.On) || (word != "off" && word != "toggle" && spot.On);
			return;
		}
		if ( !owner ) return;

		var balloon = thing.Components.Get<BalloonEntity>();
		if ( balloon is not null )
		{
			if ( word == "pop" ) Pop( balloon );
			return;
		}
		var thruster = thing.Components.Get<ThrusterEntity>();
		if ( thruster is not null )
		{
			var was = on.ThrustOn;
			if ( word == "on" ) on.ThrustOn = true;
			else if ( word == "off" ) on.ThrustOn = false;
			else if ( word == "toggle" ) on.ThrustOn = !on.ThrustOn;
			// Stopping: no thrust, the flame and sound off the game's way
			if ( was && !on.ThrustOn ) thruster.ActivateSignal( 0f );
			return;
		}
		if ( thing.Components.Get<WheelEntity>() is not null )
		{
			if ( word == "brake" || word == "on" ) on.BrakeOn = true;
			else if ( word == "off" ) on.BrakeOn = false;
			else if ( word == "toggle" ) on.BrakeOn = !on.BrakeOn;
			return;
		}
		var hoverball = thing.Components.Get<HoverballEntity>();
		if ( hoverball is not null )
		{
			var wanted = word == "on" ? true : word == "off" ? false : word == "toggle" ? !hoverball.IsEnabled : hoverball.IsEnabled;
			if ( wanted != hoverball.IsEnabled ) hoverball.ToggleSignal();
		}
	}

	/// <summary>What a latched action keeps doing each frame on the owning machine: a thruster's thrust, a wheel's brake.</summary>
	public static void Hold( GameObject thing, PicassoFxObjectEffects on )
	{
		if ( on.ThrustOn )
		{
			var thruster = thing.Components.Get<ThrusterEntity>();
			if ( thruster is not null ) thruster.ActivateSignal( 1f );
		}
		if ( on.BrakeOn )
		{
			var wheel = thing.Components.Get<WheelEntity>();
			if ( wheel is not null ) wheel.BrakeSignal( true );
		}
	}

	// The balloon's own pop: its pop effect where it was (networked), its pop sound, and it is gone
	static void Pop( BalloonEntity balloon )
	{
		var go = balloon.GameObject;
		if ( balloon.PopEffect is not null && balloon.PopEffect.IsValid() )
		{
			var effect = GameObject.Clone( balloon.PopEffect, go.WorldTransform, null, true, null );
			if ( effect is not null && Networking.IsActive ) effect.NetworkSpawn( true, null );
		}
		var sound = balloon.PopSound;
		if ( sound is not null ) Sound.Play( sound, go.WorldPosition );
		else Sound.Play( PopSoundPath, go.WorldPosition );
		go.Destroy();
	}
}
