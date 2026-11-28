/// <summary>
/// Tells, from one look a frame at a body (or a first-person view), what happened to it (see
/// <see cref="PicassoCharacterChange"/>): another model, a new object with the same model (a respawn), no object, or
/// another system rewriting it. Rewrites are acted on (<see cref="PicassoCharacterChange.Redress"/>) at once the first
/// time, then at most once per gap that doubles while the other system keeps writing (up to <see cref="MostGap"/>), and
/// starts small again once it has been quiet for <see cref="QuietSeconds"/>: Picasso puts its changes back on top of
/// a selector that re-applies once, and doesn't fight one that writes every frame. Engine-free: the caller names
/// objects by numbers of its own.
/// </summary>
public sealed class PicassoCharacterSwitch
{
	/// <summary>The first wait between two re-applies, and the longest (seconds).</summary>
	public const float FirstGap = 0.25f;
	public const float MostGap = 8f;
	/// <summary>Seconds without a rewrite after which the next one is acted on at once.</summary>
	public const float QuietSeconds = 2f;

	int _object;
	string _character;
	float _gap = FirstGap;
	float _lastWrite = -1000f;
	float _lastReapply = -1000f;
	bool _waiting;

	/// <summary>The model seen last ("" before any).</summary>
	public string Character => _character ?? "";

	/// <summary>The object seen last (0 for none).</summary>
	public int Object => _object;

	/// <summary>Bumped by every change.</summary>
	public int Version { get; private set; }

	/// <summary>The last change.</summary>
	public PicassoCharacterChange Last { get; private set; } = PicassoCharacterChange.None;

	/// <summary>How many of each change there were (for checks).</summary>
	public int Switches { get; private set; }
	public int Respawns { get; private set; }
	public int Redresses { get; private set; }
	public int Rewrites { get; private set; }

	/// <summary>Whether a rewrite waits to be acted on.</summary>
	public bool Waiting => _waiting;

	/// <summary>The wait now between two re-applies (seconds).</summary>
	public float Gap => _gap;

	/// <summary>
	/// One look: <paramref name="obj"/> the object (0 for none), <paramref name="character"/> its model's path,
	/// <paramref name="rewritten"/> whether something else changed it since the last look, at <paramref name="now"/>
	/// (seconds). Returns what happened.
	/// </summary>
	public PicassoCharacterChange See( int obj, string character, bool rewritten, float now )
	{
		var change = PicassoCharacterChange.None;
		if ( obj == 0 )
		{
			if ( _object != 0 ) change = PicassoCharacterChange.Gone;
			_object = 0;
			_waiting = false;
			return Note( change );
		}

		character = character ?? "";
		if ( _character is null ) change = PicassoCharacterChange.First;
		else if ( !PicassoCharacterBinding.Same( character, _character ) ) change = PicassoCharacterChange.Switch;
		else if ( obj != _object ) change = PicassoCharacterChange.Respawn;
		_object = obj;
		_character = character;

		if ( change != PicassoCharacterChange.None )
		{
			// A new body or model is dressed from scratch: anything waiting is part of that
			_waiting = false;
			return Note( change );
		}

		if ( rewritten )
		{
			Rewrites++;
			if ( now - _lastWrite > QuietSeconds ) _gap = FirstGap;
			_lastWrite = now;
			_waiting = true;
		}
		if ( !_waiting || now - _lastReapply < _gap ) return Note( change );

		// Back to back with the last re-apply: the other system writes all the time, so wait longer next time
		if ( now - _lastReapply < _gap + QuietSeconds ) _gap = Math.Min( _gap * 2f, MostGap );
		_lastReapply = now;
		_waiting = false;
		return Note( PicassoCharacterChange.Redress );
	}

	PicassoCharacterChange Note( PicassoCharacterChange change )
	{
		if ( change == PicassoCharacterChange.None ) return change;
		Version++;
		Last = change;
		if ( change == PicassoCharacterChange.Switch ) Switches++;
		else if ( change == PicassoCharacterChange.Respawn ) Respawns++;
		else if ( change == PicassoCharacterChange.Redress ) Redresses++;
		return change;
	}
}
