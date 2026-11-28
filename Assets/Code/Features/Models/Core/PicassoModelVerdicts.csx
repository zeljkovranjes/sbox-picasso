/// <summary>
/// The selector's memory of models it has read (picasso/models-cache.json): one <see cref="PicassoModelVerdict"/> per
/// model, so a model's armature is read once, not every time a catalog shows it. At most <see cref="Most"/> are kept;
/// the least recently used goes first. <see cref="Version"/> names the rules: verdicts made under older rules are
/// dropped when loaded. Engine-free (the system saves and loads it as JSON).
/// </summary>
public sealed class PicassoModelVerdicts
{
	public const int Most = 4000;
	/// <summary>
	/// Bumped whenever what the classifier decides changes (2: the whole humanoid set, the 48-unit floor, 2026-11-28; 3: no
	/// hind legs inside "forearm", "hip" only as a word, skirts never legs, crafts without a head, 2026-11-28; 4: a mesh
	/// that doesn't hold its skeleton is not a body, 2026-11-28).
	/// </summary>
	public const int RulesVersion = 4;

	public int Version { get; set; } = RulesVersion;
	public long Clock { get; set; }
	public List<PicassoModelVerdict> Items { get; set; } = new List<PicassoModelVerdict>();

	// Key → index into Items, made on first use (not saved)
	Dictionary<string, int> _index;

	/// <summary>Drops verdicts from older rules and anything malformed; caps the list.</summary>
	public void Tidy()
	{
		if ( Items is null || Version != RulesVersion ) Items = new List<PicassoModelVerdict>();
		Version = RulesVersion;
		for ( int i = Items.Count - 1; i >= 0; i-- )
			if ( Items[i] is null || (Items[i].Key ?? "") == "" ) Items.RemoveAt( i );
		while ( Items.Count > Most ) DropOldest();
		_index = null;
	}

	/// <summary>How many are kept.</summary>
	public int Count => Items.Count;

	/// <summary>The verdict for <paramref name="key"/>, or null when it was never read.</summary>
	public PicassoModelVerdict Find( string key )
	{
		var at = IndexOf( key );
		if ( at < 0 ) return null;
		var verdict = Items[at];
		verdict.Used = ++Clock;
		return verdict;
	}

	/// <summary>Keeps <paramref name="verdict"/> (replacing an older one for its key), dropping the least recently used past <see cref="Most"/>.</summary>
	public void Remember( PicassoModelVerdict verdict )
	{
		if ( verdict is null || (verdict.Key ?? "") == "" ) return;
		verdict.Used = ++Clock;
		var at = IndexOf( verdict.Key );
		if ( at >= 0 )
		{
			Items[at] = verdict;
			return;
		}
		if ( Items.Count >= Most ) DropOldest();
		Items.Add( verdict );
		if ( _index is not null ) _index[verdict.Key] = Items.Count - 1;
	}

	int IndexOf( string key )
	{
		if ( _index is null )
		{
			_index = new Dictionary<string, int>();
			for ( int i = 0; i < Items.Count; i++ ) _index[Items[i].Key] = i;
		}
		var k = key ?? "";
		return _index.ContainsKey( k ) ? _index[k] : -1;
	}

	void DropOldest()
	{
		var oldest = 0;
		for ( int i = 1; i < Items.Count; i++ )
			if ( Items[i].Used < Items[oldest].Used ) oldest = i;
		Items.RemoveAt( oldest );
		_index = null;
	}
}
