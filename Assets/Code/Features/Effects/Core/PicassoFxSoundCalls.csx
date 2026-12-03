/// <summary>
/// Sound in the effects language, for <see cref="PicassoFxExtras"/>: <c>Sound.Play( name[, volume[, pitch]] )</c> (a
/// bundled sound, <see cref="PicassoFxSounds"/>), <c>Sound.Tone( hz, seconds[, volume] )</c>,
/// <c>Sound.Noise( seconds[, volume] )</c> and <c>Sound.Sweep( fromHz, toHz, seconds[, volume] )</c> (made,
/// <see cref="PicassoFxSynth"/>), and every layer's <c>Sound</c> (a bundled sound played when the layer starts showing:
/// at its moment for a layer with an event When, else each time it comes on, <see cref="LayerStarts"/>). What is asked
/// waits in <see cref="Pending"/> (at most <see cref="MostPending"/> a frame) for the run to play through the listener's
/// limits (<see cref="PicassoFxSoundGate"/>) and drop. Engine-free.
/// </summary>
public sealed class PicassoFxSoundCalls
{
	public const int MostPending = 4;

	// Library functions and the layer field (PicassoFxExtraNames' ranges)
	public const int PlayFunction = 185;
	public const int ToneFunction = 186;
	public const int NoiseFunction = 187;
	public const int SweepFunction = 188;
	public const int SoundField = 290;

	PicassoFxMachine _m;
	PicassoFxExtras _extras;
	List<PicassoFxSoundCall> _calls = new List<PicassoFxSoundCall>();

	public PicassoFxSoundCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_extras = extras;
		for ( int i = 0; i < MostPending; i++ ) _calls.Add( new PicassoFxSoundCall() );
	}

	/// <summary>How many sounds wait to be played.</summary>
	public int Pending { get; private set; }

	/// <summary>How many were asked for past <see cref="MostPending"/> since the last <see cref="Clear"/> (not played).</summary>
	public int Dropped { get; private set; }

	public PicassoFxSoundCall PendingAt( int i ) => _calls[i];

	/// <summary>Played (or not): the next frame's start empty.</summary>
	public void Clear()
	{
		Pending = 0;
		Dropped = 0;
	}

	public static void Add( PicassoFxLibrary library )
	{
		library.Function( "Sound.Play", PlayFunction, 1, 3 );
		library.Function( "Sound.Tone", ToneFunction, 2, 3 );
		library.Function( "Sound.Noise", NoiseFunction, 1, 2 );
		library.Function( "Sound.Sweep", SweepFunction, 3, 4 );
		library.Namespaces.Add( "Sound" );
		library.Property( "Sound", SoundField );
	}

	/// <summary>Runs library function <paramref name="id"/>: 1 done, 0 failed, -1 not one of these.</summary>
	public int Call( int id, int first, int count )
	{
		var m = _m;
		switch ( id )
		{
			case PlayFunction:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Sound.Play's sound" ) ) return 0;
				if ( count > 1 && !m.IsNumber( first + 1, "Sound.Play's volume" ) ) return 0;
				if ( count > 2 && !m.IsNumber( first + 2, "Sound.Play's pitch" ) ) return 0;
				var name = (string)m.O[first];
				var sound = PicassoFxSounds.Find( name );
				var volume = count > 1 ? (float)m.X[first + 1] : 1f;
				var pitch = count > 2 ? (float)m.X[first + 2] : 1f;
				m.SetNil( first );
				if ( sound < 0 )
				{
					_extras.Say( Unknown( name ) );
					return 1;
				}
				var call = Next();
				if ( call is not null ) call.Bundled( sound, PicassoFxSoundGate.CleanVolume( volume ), PicassoFxSoundGate.CleanPitch( pitch ), -1 );
				return 1;
			}
			case ToneFunction:
			case NoiseFunction:
			case SweepFunction:
			{
				var what = id == ToneFunction ? "Sound.Tone's" : id == NoiseFunction ? "Sound.Noise's" : "Sound.Sweep's";
				for ( int i = 0; i < count; i++ )
				{
					if ( !m.IsNumber( first + i, what + " values" ) ) return 0;
				}
				var hz = 440f;
				var toHz = 440f;
				var seconds = 0.2f;
				var volume = 1f;
				if ( id == ToneFunction )
				{
					hz = (float)m.X[first];
					toHz = hz;
					seconds = (float)m.X[first + 1];
					if ( count > 2 ) volume = (float)m.X[first + 2];
				}
				else if ( id == NoiseFunction )
				{
					seconds = (float)m.X[first];
					if ( count > 1 ) volume = (float)m.X[first + 1];
				}
				else
				{
					hz = (float)m.X[first];
					toHz = (float)m.X[first + 1];
					seconds = (float)m.X[first + 2];
					if ( count > 3 ) volume = (float)m.X[first + 3];
				}
				m.SetNil( first );
				var kind = id == ToneFunction ? PicassoFxSoundCall.KindTone : id == NoiseFunction ? PicassoFxSoundCall.KindNoise : PicassoFxSoundCall.KindSweep;
				var call = Next();
				if ( call is not null )
				{
					call.Made( kind, PicassoFxSynth.CleanHz( hz ), PicassoFxSynth.CleanHz( toHz ), PicassoFxSynth.CleanSeconds( seconds ), PicassoFxSoundGate.CleanVolume( volume ) );
				}
				return 1;
			}
		}
		return -1;
	}

	/// <summary>A layer's <c>Sound</c>: its name ("" for none). 1 done, -1 not this member.</summary>
	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		if ( member != SoundField ) return -1;
		_m.SetObject( at, PicassoFxOps.KindText, PicassoFxSounds.NameOf( l.Extras.SoundId ) );
		return 1;
	}

	/// <summary>Sets a layer's <c>Sound</c> (a name; "" for none; an unknown name plays nothing and says so). 1, 0 or -1.</summary>
	public int SetLayer( PicassoFxLayer l, int member, int v )
	{
		if ( member != SoundField ) return -1;
		var m = _m;
		if ( !m.IsKind( v, PicassoFxOps.KindText, "A layer's Sound" ) ) return 0;
		var name = (string)m.O[v];
		if ( name.Trim() == "" )
		{
			l.Extras.SoundId = -1;
			return 1;
		}
		var id = PicassoFxSounds.Find( name );
		if ( id < 0 ) _extras.Say( Unknown( name ) );
		l.Extras.SoundId = id;
		return 1;
	}

	/// <summary>Asks for layer <paramref name="index"/>'s own <c>Sound</c> (it started showing). False when there was no room.</summary>
	public bool QueueLayer( PicassoFxLayer layer, int index )
	{
		if ( layer.Extras.SoundId < 0 ) return false;
		var call = Next();
		if ( call is null ) return false;
		call.Bundled( layer.Extras.SoundId, 1f, 1f, index );
		return true;
	}

	/// <summary>
	/// Whether <paramref name="layer"/> starts showing this frame, for its <c>Sound</c>: a layer with an event When
	/// (OnShoot, OnJump, ...) at that event; any other each time it comes on (<paramref name="showing"/> now and not the
	/// frame before). Keeps what it saw for the next frame.
	/// </summary>
	public static bool LayerStarts( PicassoFxLayer layer, PicassoFxEffect e, int joint, bool showing )
	{
		var extras = layer.Extras;
		var was = extras.SoundShowing;
		extras.SoundShowing = showing;
		if ( extras.SoundId < 0 ) return false;
		if ( layer.WhenId >= PicassoFxWhen.FirstMoment ) return PicassoFxWhen.Happened( layer.WhenId, e, joint );
		return showing && !was;
	}

	PicassoFxSoundCall Next()
	{
		if ( Pending >= MostPending )
		{
			Dropped++;
			return null;
		}
		var call = _calls[Pending];
		Pending++;
		return call;
	}

	static string Unknown( string name )
	{
		var shown = name.Length > 40 ? name.Substring( 0, 40 ) : name;
		var near = PicassoFxValueSets.NearestOf( PicassoFxSounds.Names(), name );
		return $"No sound called \"{shown}\": " + string.Join( ", ", PicassoFxSounds.Names() ) + "." + (near is null ? "" : $" Did you mean {near}?");
	}
}
