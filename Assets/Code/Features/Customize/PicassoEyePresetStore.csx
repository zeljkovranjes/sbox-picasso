/// <summary>
/// Your own eye presets, kept in your local data (picasso/eye-presets.json), at most <see cref="Most"/>: added with an
/// unused name ("My eyes 3"), removed again with Undo. Each is <c>Look.Eye…</c> code, read through the appearance
/// reader like the built-in designs. One per <see cref="PicassoEyeDesignGrid"/>'s life; read once, written on change.
/// </summary>
public sealed class PicassoEyePresetStore
{
	public const int Most = 24;
	const string Path = "picasso/eye-presets.json";

	List<PicassoEyePresetEntry> _all;

	/// <summary>Bumped on every change (a grid rebuilds when it moves).</summary>
	public int Version { get; private set; }

	/// <summary>Your presets, oldest first.</summary>
	public List<PicassoEyePresetEntry> All()
	{
		if ( _all is null ) Load();
		return _all;
	}

	/// <summary>Keeps <paramref name="code"/> as a new preset under a free "My eyes N" name; null when full.</summary>
	public PicassoEyePresetEntry Add( string code )
	{
		var all = All();
		if ( all.Count >= Most ) return null;
		var number = 1;
		while ( Find( "My eyes " + number ) is not null ) number++;
		var entry = new PicassoEyePresetEntry();
		entry.Name = "My eyes " + number;
		entry.Code = code ?? "";
		all.Add( entry );
		Save();
		return entry;
	}

	/// <summary>Puts <paramref name="entry"/> back at <paramref name="index"/> (an undone removal).</summary>
	public void Insert( int index, PicassoEyePresetEntry entry )
	{
		var all = All();
		if ( entry is null || all.Count >= Most ) return;
		all.Insert( Math.Clamp( index, 0, all.Count ), entry );
		Save();
	}

	/// <summary>Removes the preset called <paramref name="name"/>; returns where it was (-1 when it wasn't).</summary>
	public int Remove( string name )
	{
		var all = All();
		for ( int i = 0; i < all.Count; i++ )
		{
			if ( all[i].Name != name ) continue;
			all.RemoveAt( i );
			Save();
			return i;
		}
		return -1;
	}

	public PicassoEyePresetEntry Find( string name )
	{
		foreach ( var entry in All() )
			if ( entry.Name == name ) return entry;
		return null;
	}

	void Load()
	{
		_all = new List<PicassoEyePresetEntry>();
		if ( !FileSystem.Data.FileExists( Path ) ) return;
		try
		{
			var read = Json.Deserialize<List<PicassoEyePresetEntry>>( FileSystem.Data.ReadAllText( Path ) );
			if ( read is null ) return;
			foreach ( var entry in read )
				if ( entry is not null && _all.Count < Most ) _all.Add( entry );
		}
		catch ( Exception e )
		{
			Log.Info( $"Picasso: your eye presets didn't read: {e.Message}" );
		}
	}

	void Save()
	{
		Version++;
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( Path, Json.Serialize( _all ) );
	}
}
