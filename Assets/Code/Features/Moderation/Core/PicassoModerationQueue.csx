/// <summary>
/// The moderation queue the window walks with J/K: the entries (most urgent first while waiting, as the server sends
/// them when denied) and the one picked, kept near its place when an entry leaves (approved, denied). Engine-free.
/// </summary>
public sealed class PicassoModerationQueue
{
	public List<PicassoModerationEntry> Entries { get; private set; } = new List<PicassoModerationEntry>();

	/// <summary>The picked entry's index, -1 when the queue is empty.</summary>
	public int Picked { get; private set; } = -1;

	public PicassoModerationEntry Current => Picked >= 0 && Picked < Entries.Count ? Entries[Picked] : null;

	/// <summary>A page of entries arrived: sorted most urgent first when <paramref name="bySeverity"/>, the first picked.</summary>
	public void Fill( List<PicassoModerationEntry> entries, bool bySeverity )
	{
		Entries = bySeverity ? PicassoModerationWords.BySeverity( entries ) : new List<PicassoModerationEntry>( entries ?? new List<PicassoModerationEntry>() );
		Picked = Entries.Count > 0 ? 0 : -1;
	}

	/// <summary>Moves the pick by <paramref name="step"/> (J +1, K -1), held to the queue; false when it didn't move.</summary>
	public bool Move( int step )
	{
		if ( Entries.Count == 0 ) return false;
		var to = Math.Clamp( Picked + step, 0, Entries.Count - 1 );
		if ( to == Picked ) return false;
		Picked = to;
		return true;
	}

	public void Pick( int index )
	{
		if ( index >= 0 && index < Entries.Count ) Picked = index;
	}

	/// <summary>Takes the entry with this target id out; the pick stays at its place (the next entry), or the last.</summary>
	public void Remove( string targetId )
	{
		for ( int i = 0; i < Entries.Count; i++ )
		{
			if ( Entries[i].TargetId != targetId ) continue;
			Entries.RemoveAt( i );
			if ( Entries.Count == 0 ) Picked = -1;
			else if ( Picked >= Entries.Count ) Picked = Entries.Count - 1;
			else if ( i < Picked ) Picked--;
			return;
		}
	}
}
