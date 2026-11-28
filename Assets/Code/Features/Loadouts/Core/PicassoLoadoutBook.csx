/// <summary>
/// Your loadouts in their order, engine-free: names made clean and unique, the cap, adding, deleting (with what Undo
/// needs), moving, and rebuilding the list from the files found on disk (Steam Cloud may have brought some from another
/// PC): the index's order first, unlisted files after it (oldest first), and two loadouts with the same name keep it
/// only for the newest; the others become "Name (copy)".
/// </summary>
public sealed class PicassoLoadoutBook
{
	/// <summary>How many loadouts you can keep.</summary>
	public const int MostLoadouts = 50;

	/// <summary>The most characters one loadout file may have (Steam Cloud has quotas): about 128 KB.</summary>
	public const int MostCharacters = 131072;

	/// <summary>The longest name.</summary>
	public const int MostNameLength = 32;

	/// <summary>The loadouts, in the order shown.</summary>
	public List<PicassoLoadout> Loadouts { get; set; } = new List<PicassoLoadout>();

	public int Count => Loadouts.Count;

	public bool IsFull => Loadouts.Count >= MostLoadouts;

	/// <summary>Loadout <paramref name="id"/>'s place, -1 when there is none.</summary>
	public int IndexOf( string id )
	{
		for ( int i = 0; i < Loadouts.Count; i++ )
			if ( Loadouts[i].Id == id ) return i;
		return -1;
	}

	/// <summary>Loadout <paramref name="id"/>, null when there is none.</summary>
	public PicassoLoadout Find( string id )
	{
		var index = IndexOf( id );
		return index >= 0 ? Loadouts[index] : null;
	}

	/// <summary>The ids in order (for the index file).</summary>
	public List<string> Order()
	{
		var order = new List<string>();
		foreach ( var loadout in Loadouts ) order.Add( loadout.Id );
		return order;
	}

	/// <summary>A name to keep: no control characters, single spaces, at most <see cref="MostNameLength"/>; "" becomes "Loadout".</summary>
	public static string CleanName( string name )
	{
		var text = "";
		var space = false;
		foreach ( var c in (name ?? "").Trim() )
		{
			if ( char.IsControl( c ) ) continue;
			if ( char.IsWhiteSpace( c ) )
			{
				space = true;
				continue;
			}
			if ( space && text != "" ) text += " ";
			space = false;
			text += c;
		}
		if ( text.Length > MostNameLength ) text = text.Substring( 0, MostNameLength ).TrimEnd();
		return text == "" ? "Loadout" : text;
	}

	/// <summary>
	/// <paramref name="name"/> cleaned, and unique among the loadouts other than <paramref name="exceptId"/> (any case):
	/// "Name (copy)", then "Name (copy 2)" …
	/// </summary>
	public string UniqueName( string name, string exceptId )
	{
		var clean = CleanName( name );
		if ( !Taken( clean, exceptId ) ) return clean;
		for ( int n = 1; n < 1000; n++ )
		{
			var suffix = n == 1 ? " (copy)" : $" (copy {n})";
			var stem = clean;
			if ( stem.Length + suffix.Length > MostNameLength ) stem = stem.Substring( 0, Math.Max( 1, MostNameLength - suffix.Length ) ).TrimEnd();
			var candidate = stem + suffix;
			if ( !Taken( candidate, exceptId ) ) return candidate;
		}
		return clean;
	}

	bool Taken( string name, string exceptId )
	{
		var lower = name.ToLowerInvariant();
		foreach ( var loadout in Loadouts )
			if ( loadout.Id != exceptId && (loadout.Name ?? "").ToLowerInvariant() == lower ) return true;
		return false;
	}

	/// <summary>A name for a new loadout: "Loadout 1", "Loadout 2" … (the first free).</summary>
	public string NextName()
	{
		for ( int n = 1; n < 1000; n++ )
		{
			var name = $"Loadout {n}";
			if ( !Taken( name, "" ) ) return name;
		}
		return "Loadout";
	}

	/// <summary>Adds <paramref name="loadout"/> at <paramref name="index"/> (clamped; -1 for the end), its name made unique; false when full or its id is taken.</summary>
	public bool Insert( int index, PicassoLoadout loadout )
	{
		if ( loadout is null || IsFull || (loadout.Id ?? "") == "" || IndexOf( loadout.Id ) >= 0 ) return false;
		loadout.Name = UniqueName( loadout.Name, loadout.Id );
		if ( index < 0 || index > Loadouts.Count ) index = Loadouts.Count;
		Loadouts.Insert( index, loadout );
		return true;
	}

	/// <summary>Takes loadout <paramref name="id"/> out and returns it (put back with <see cref="Insert"/> at its old place); null when there is none.</summary>
	public PicassoLoadout Remove( string id )
	{
		var index = IndexOf( id );
		if ( index < 0 ) return null;
		var gone = Loadouts[index];
		Loadouts.RemoveAt( index );
		return gone;
	}

	/// <summary>Moves loadout <paramref name="id"/> to <paramref name="index"/> (clamped); false when there is none.</summary>
	public bool Move( string id, int index )
	{
		var from = IndexOf( id );
		if ( from < 0 ) return false;
		var loadout = Loadouts[from];
		Loadouts.RemoveAt( from );
		index = Math.Clamp( index, 0, Loadouts.Count );
		Loadouts.Insert( index, loadout );
		return true;
	}

	/// <summary>
	/// Makes the list from the loadouts read from their files and the index's <paramref name="order"/>: listed ones in
	/// that order, the rest after them oldest first (by Created, then id), at most <see cref="MostLoadouts"/> (the
	/// newest kept when there are more). An id read twice keeps the newest. Same names (any case): the newest by
	/// Updated keeps the name, each other becomes "Name (copy)". Returns the ids whose name changed (their files
	/// need writing again).
	/// </summary>
	public List<string> Rebuild( List<PicassoLoadout> read, List<string> order )
	{
		var byId = new Dictionary<string, PicassoLoadout>();
		foreach ( var loadout in read )
		{
			if ( loadout is null || (loadout.Id ?? "") == "" ) continue;
			if ( loadout.Sections is null ) loadout.Sections = new Dictionary<string, string>();
			if ( byId.ContainsKey( loadout.Id ) && byId[loadout.Id].Updated >= loadout.Updated ) continue;
			byId[loadout.Id] = loadout;
		}

		var list = new List<PicassoLoadout>();
		if ( order is not null )
		{
			foreach ( var id in order )
			{
				if ( id is null || !byId.ContainsKey( id ) ) continue;
				list.Add( byId[id] );
				byId.Remove( id );
			}
		}

		// Unlisted (from another PC): oldest first, sorted by hand (script lists can't take a comparer)
		var rest = new List<PicassoLoadout>();
		foreach ( var id in byId.Keys ) rest.Add( byId[id] );
		while ( rest.Count > 0 )
		{
			var first = 0;
			for ( int i = 1; i < rest.Count; i++ )
				if ( Before( rest[i], rest[first] ) ) first = i;
			list.Add( rest[first] );
			rest.RemoveAt( first );
		}

		// Over the cap: the oldest by Updated go (their files stay on disk, untouched)
		while ( list.Count > MostLoadouts )
		{
			var oldest = 0;
			for ( int i = 1; i < list.Count; i++ )
				if ( list[i].Updated < list[oldest].Updated ) oldest = i;
			list.RemoveAt( oldest );
		}

		Loadouts = new List<PicassoLoadout>();
		var renamed = new List<string>();
		// Newest first decides who keeps a name
		var byAge = new List<PicassoLoadout>( list );
		var claimed = new List<string>();
		while ( byAge.Count > 0 )
		{
			var newest = 0;
			for ( int i = 1; i < byAge.Count; i++ )
				if ( byAge[i].Updated > byAge[newest].Updated ) newest = i;
			var loadout = byAge[newest];
			byAge.RemoveAt( newest );
			var clean = CleanName( loadout.Name );
			var name = clean;
			for ( int n = 1; claimed.Contains( name.ToLowerInvariant() ) && n < 1000; n++ )
			{
				var suffix = n == 1 ? " (copy)" : $" (copy {n})";
				var stem = clean.Length + suffix.Length > MostNameLength ? clean.Substring( 0, Math.Max( 1, MostNameLength - suffix.Length ) ).TrimEnd() : clean;
				name = stem + suffix;
			}
			claimed.Add( name.ToLowerInvariant() );
			if ( name != (loadout.Name ?? "") ) renamed.Add( loadout.Id );
			loadout.Name = name;
		}

		Loadouts = list;
		return renamed;
	}

	static bool Before( PicassoLoadout a, PicassoLoadout b )
	{
		if ( a.Created != b.Created ) return a.Created < b.Created;
		return string.CompareOrdinal( a.Id, b.Id ) < 0;
	}
}
