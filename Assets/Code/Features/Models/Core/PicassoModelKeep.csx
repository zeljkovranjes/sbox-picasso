/// <summary>
/// Which loaded models the selector keeps ready, by key: every model in use (worn by a player here, yours, shown
/// turning in the Models window: the system names them between <see cref="BeginUse"/> and <see cref="Trim"/>) plus
/// the <see cref="Recent"/> you used or the window read last, so switching back is instant. Another player's model
/// is kept only while it is in use: once they leave or change it, it goes. Engine-free bookkeeping; the system drops
/// its references to what <see cref="Trim"/> lets go, so the engine can unload them.
/// </summary>
public sealed class PicassoModelKeep
{
	/// <summary>How many models not in use stay ready (yours and the window's, most recent first).</summary>
	public const int Recent = 4;

	// Kept keys, least recent first; those that may stay as recent once out of use; those in use now
	List<string> _order = new List<string>();
	HashSet<string> _yours = new HashSet<string>();
	HashSet<string> _inUse = new HashSet<string>();
	// What the last Trim let go (reused)
	List<string> _dropped = new List<string>();

	/// <summary>How many are kept.</summary>
	public int Count => _order.Count;

	/// <summary>Whether <paramref name="key"/> is kept.</summary>
	public bool Has( string key ) => _order.Contains( key ?? "" );

	/// <summary>
	/// Keeps <paramref name="key"/> as the most recent. <paramref name="yours"/>: you or the window asked for it, so it
	/// may stay as one of the <see cref="Recent"/> once out of use (never taken back by another player's ask).
	/// </summary>
	public void Keep( string key, bool yours )
	{
		var k = key ?? "";
		if ( k == "" ) return;
		_order.Remove( k );
		_order.Add( k );
		if ( yours ) _yours.Add( k );
	}

	/// <summary>Starts naming the models in use now (the last naming is forgotten).</summary>
	public void BeginUse()
	{
		_inUse.Clear();
	}

	/// <summary>Names <paramref name="key"/> as in use until the next <see cref="BeginUse"/>.</summary>
	public void Use( string key )
	{
		var k = key ?? "";
		if ( k != "" ) _inUse.Add( k );
	}

	/// <summary>
	/// Lets go of every kept model not in use, past the <see cref="Recent"/> most recent of yours; another player's
	/// goes as soon as it is out of use. Returns the keys let go (a list reused by the next call).
	/// </summary>
	public List<string> Trim()
	{
		_dropped.Clear();
		var recent = 0;
		for ( int i = _order.Count - 1; i >= 0; i-- )
		{
			var key = _order[i];
			if ( _inUse.Contains( key ) ) continue;
			if ( _yours.Contains( key ) && recent < Recent )
			{
				recent++;
				continue;
			}
			_dropped.Add( key );
			_order.RemoveAt( i );
			_yours.Remove( key );
		}
		return _dropped;
	}
}
