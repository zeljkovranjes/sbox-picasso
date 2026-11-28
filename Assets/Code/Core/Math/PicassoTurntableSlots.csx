/// <summary>
/// Which live previews may turn: at most <see cref="Cap"/> at once, the ones most recently shown or hovered (least
/// recently used out first); the rest hold a still picture. Engine-free and allocation-free once warm: turntables are
/// told apart by an int id from <see cref="NewId"/>; <see cref="Session"/> tells this set apart from the one before a
/// reload (ids from an older set are asked for again).
/// </summary>
public sealed class PicassoTurntableSlots
{
	List<int> _live = new List<int>();
	int _lastId;

	/// <summary>The most that turn at once.</summary>
	public int Cap { get; private set; }

	/// <summary>Which set of slots this is.</summary>
	public int Session { get; private set; }

	public PicassoTurntableSlots( int cap, int session )
	{
		Cap = cap;
		Session = session;
		_live.Capacity = cap + 1;
	}

	/// <summary>A new turntable's id.</summary>
	public int NewId()
	{
		_lastId++;
		return _lastId;
	}

	/// <summary>How many turn now.</summary>
	public int Count => _live.Count;

	public bool IsLive( int id ) => _live.Contains( id );

	/// <summary>A visible turntable asks to turn: yes when it already does or a slot is free.</summary>
	public bool Want( int id )
	{
		if ( _live.Contains( id ) ) return true;
		if ( _live.Count >= Cap ) return false;
		_live.Add( id );
		return true;
	}

	/// <summary>
	/// It was just shown or hovered: it turns, as the most recently used; the least recently used one stops when the
	/// slots are full. Returns the id that stopped, or -1.
	/// </summary>
	public int Touch( int id )
	{
		_live.Remove( id );
		_live.Add( id );
		if ( _live.Count <= Cap ) return -1;
		var oldest = _live[0];
		_live.RemoveAt( 0 );
		return oldest;
	}

	/// <summary>It went off screen or away: its slot is free.</summary>
	public void Leave( int id ) => _live.Remove( id );
}
