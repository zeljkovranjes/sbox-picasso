/// <summary>
/// Plays the sounds effects ask for (<see cref="PicassoFxSoundCalls"/>) on this machine, through this listener's limits:
/// <see cref="PicassoFxSoundGate"/> (each owner's sounds a second, everyone's, the reach, the loudness cap on others'),
/// the listener's own volume and mute per player (<see cref="PicassoEffectsSoundVolumes"/>), and at most
/// <see cref="MostPlaying"/> at once. Only Picasso's bundled sound paths are ever played. Every machine runs every
/// player's effects, so every listener hears them where they are, under their own limits. Owned by
/// <see cref="PicassoEffectsSystem"/>; <see cref="Tick"/> slides sweeps and ends made sounds.
/// </summary>
public sealed class PicassoFxSoundPlayer
{
	public const int MostPlaying = 12;
	// Who was heard lately, for the in-world chip's hint
	const int MostHeard = 32;
	public const float HeardSeconds = 6f;

	PicassoFxSoundGate _gate = new PicassoFxSoundGate();
	List<PicassoFxSoundVoice> _voices = new List<PicassoFxSoundVoice>();
	List<PicassoFxSoundVoice> _spare = new List<PicassoFxSoundVoice>();
	// A connection's id to its Steam id ("" when it isn't a player: a scene object)
	Dictionary<string, string> _steamOf = new Dictionary<string, string>();
	float _steamsAt = -10f;
	List<string> _heard = new List<string>();
	List<float> _heardAt = new List<float>();

	/// <summary>Sounds played, held back by the limits, and silent (muted, turned down or out of reach) since the scene began.</summary>
	public int Played { get; private set; }
	public int Held { get; private set; }
	public int Silent { get; private set; }

	/// <summary>When another player's effect was last heard, real seconds.</summary>
	public float LastHeardAt { get; private set; } = -100f;

	/// <summary>How many play now.</summary>
	public int Playing => _voices.Count;

	/// <summary>
	/// Plays <paramref name="call"/> at <paramref name="at"/> for the run of <paramref name="owner"/> (an actor's id: a
	/// connection's id, an object's, "" for you), <paramref name="mine"/> when it is your own, heard from
	/// <paramref name="listener"/>.
	/// </summary>
	public void Play( string owner, bool mine, PicassoFxSoundCall call, Vector3 at, Vector3 listener )
	{
		var who = mine ? "" : WhoOf( owner );
		var heard = mine ? 1f : PicassoEffectsSoundVolumes.Heard( who );
		var volume = PicassoFxSoundGate.Volume( call.Volume, mine, heard, at.Distance( listener ) );
		if ( volume <= 0.001f )
		{
			Silent++;
			return;
		}
		Prune();
		if ( _voices.Count >= MostPlaying || !_gate.Take( mine ? "" : owner, RealTime.Now ) )
		{
			Held++;
			return;
		}

		var path = call.Kind == PicassoFxSoundCall.KindBundled ? PicassoFxSounds.PathOf( call.Sound ) : PicassoFxSynth.PathOf( call.Kind );
		if ( path == "" ) return;
		var handle = Sound.Play( path, at );
		if ( handle is null ) return;
		handle.Volume = volume;
		handle.Pitch = call.Kind == PicassoFxSoundCall.KindBundled ? PicassoFxSoundGate.CleanPitch( call.Pitch ) : PicassoFxSynth.PitchAt( call, 0f );
		handle.Distance = PicassoFxSoundGate.Reach;

		var voice = _spare.Count > 0 ? _spare[_spare.Count - 1] : new PicassoFxSoundVoice();
		if ( _spare.Count > 0 ) _spare.RemoveAt( _spare.Count - 1 );
		voice.Handle = handle;
		voice.Copy( call );
		voice.StartedAt = RealTime.Now;
		voice.Stopping = false;
		_voices.Add( voice );
		Played++;
		if ( !mine && who != "" ) Heard( who );
	}

	/// <summary>Each frame: slides sweeps, starts made sounds' fades at their end, lets finished ones go.</summary>
	public void Tick()
	{
		var now = RealTime.Now;
		for ( int i = _voices.Count - 1; i >= 0; i-- )
		{
			var voice = _voices[i];
			var handle = voice.Handle;
			if ( handle is null || handle.IsStopped )
			{
				Drop( i );
				continue;
			}
			var call = voice.Call;
			if ( call.Kind == PicassoFxSoundCall.KindBundled || voice.Stopping ) continue;
			var elapsed = now - voice.StartedAt;
			if ( call.Kind == PicassoFxSoundCall.KindSweep ) handle.Pitch = PicassoFxSynth.PitchAt( call, elapsed );
			if ( elapsed >= PicassoFxSynth.StopAt( call.Seconds ) )
			{
				handle.Stop( PicassoFxSynth.FadeOf( call.Seconds ) );
				voice.Stopping = true;
			}
		}
	}

	/// <summary>Stops every effect sound now (the scene closing, everything muted).</summary>
	public void StopAll()
	{
		for ( int i = _voices.Count - 1; i >= 0; i-- )
		{
			var handle = _voices[i].Handle;
			if ( handle is not null && !handle.IsStopped ) handle.Stop( 0.05f );
			Drop( i );
		}
	}

	/// <summary>When <paramref name="who"/> (a Steam id) was last heard, real seconds; -1 never (lately).</summary>
	public float HeardAt( string who )
	{
		var i = _heard.IndexOf( who ?? "" );
		return i < 0 ? -1f : _heardAt[i];
	}

	/// <summary>The Steam id of connection <paramref name="owner"/>, or <see cref="PicassoEffectsSoundVolumes.Objects"/> for a non-player.</summary>
	public string WhoOf( string owner )
	{
		owner = owner ?? "";
		if ( _steamOf.ContainsKey( owner ) )
		{
			var known = _steamOf[owner];
			return known == "" ? PicassoEffectsSoundVolumes.Objects : known;
		}
		// Looked up again at most once a second (a player who just joined)
		if ( RealTime.Now - _steamsAt > 1f )
		{
			_steamsAt = RealTime.Now;
			_steamOf.Clear();
			foreach ( var connection in Connection.All )
			{
				if ( connection is not null ) _steamOf[connection.Id.ToString()] = connection.SteamId.ToString();
			}
			if ( _steamOf.ContainsKey( owner ) ) return _steamOf[owner];
		}
		return PicassoEffectsSoundVolumes.Objects;
	}

	void Heard( string who )
	{
		LastHeardAt = RealTime.Now;
		var i = _heard.IndexOf( who );
		if ( i >= 0 )
		{
			_heardAt[i] = RealTime.Now;
			return;
		}
		if ( _heard.Count >= MostHeard )
		{
			_heard.RemoveAt( 0 );
			_heardAt.RemoveAt( 0 );
		}
		_heard.Add( who );
		_heardAt.Add( RealTime.Now );
	}

	// Finished sounds go before counting what plays
	void Prune()
	{
		for ( int i = _voices.Count - 1; i >= 0; i-- )
		{
			var handle = _voices[i].Handle;
			if ( handle is null || handle.IsStopped ) Drop( i );
		}
	}

	void Drop( int i )
	{
		var voice = _voices[i];
		voice.Handle = null;
		_voices.RemoveAt( i );
		_spare.Add( voice );
	}
}
