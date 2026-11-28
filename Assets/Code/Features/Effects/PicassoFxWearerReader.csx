/// <summary>
/// Fills a script's <c>Player</c> (<see cref="PicassoFxWearer"/>) each frame from what this machine already has of the
/// wearer: their controller (speed, ground, crouch, eye angles), the actor's health and running, and their
/// <see cref="Voice"/> component's loudness (0 when this machine doesn't hear them: no voice component, switched off or
/// turned down; Picasso's server rules have no voice mute to read). Remote players read their proxies; nothing is sent for it.
/// </summary>
public sealed class PicassoFxWearerReader
{
	// Voice amplitude is small; this makes ordinary speech read about halfway
	const float VoiceGain = 4f;

	Voice _voice;
	PlayerController _voiceOf;

	/// <summary>Reads <paramref name="actor"/> into <paramref name="w"/>.</summary>
	public void Read( PicassoFxWearer w, PicassoFxActor actor, PicassoFxEffect effect )
	{
		w.IsLocal = actor.IsLocal;
		w.Health = actor.Health;
		w.Sprinting = actor.Sprinting;
		w.InWater = effect.InWater;
		w.IdleTime = effect.IdleTime;
		w.WaterDepth = effect.WaterDepth;
		var player = actor.Controller;
		if ( !player.IsValid() )
		{
			w.Speed = 0f;
			w.Velocity = Vector3.Zero;
			w.Voice = 0f;
			return;
		}

		var velocity = player.Velocity;
		w.Velocity = velocity;
		w.Speed = velocity.Length;
		w.OnGround = player.IsOnGround;
		w.Crouching = player.IsDucking;
		w.LookDirection = player.EyeAngles.Forward;
		if ( _voiceOf != player )
		{
			_voiceOf = player;
			_voice = player.GameObject.Components.Get<Voice>( FindMode.EverythingInSelfAndDescendants );
		}
		// Silent unless this machine hears them: a voice component there, switched on and not turned down
		w.Voice = _voice.IsValid() && _voice.Active && _voice.Volume > 0f ? Math.Clamp( _voice.Amplitude * VoiceGain, 0f, 1f ) : 0f;
	}
}
