/// <summary>
/// What you picked in the model selector, kept on this machine (picasso/models.json): the model worn now
/// (<see cref="Current"/>, re-applied on every respawn and the next session), the ones worn lately
/// (<see cref="Recent"/>, newest first, at most <see cref="MostRecent"/>) and your favourites (at most
/// <see cref="MostFavourites"/>). Engine-free.
/// </summary>
public sealed class PicassoModelPicks
{
	public const int MostRecent = 48;
	public const int MostFavourites = 240;

	/// <summary>The model worn now (null: the original citizen).</summary>
	public PicassoModelEntry Current { get; set; }

	public List<PicassoModelEntry> Recent { get; set; } = new List<PicassoModelEntry>();
	public List<PicassoModelEntry> Favourites { get; set; } = new List<PicassoModelEntry>();

	/// <summary>Wears <paramref name="entry"/> (null: back to the original) and puts it first in the recent list.</summary>
	public void Use( PicassoModelEntry entry )
	{
		if ( entry is null || entry.Source == PicassoModelChoice.Default )
		{
			Current = null;
			return;
		}
		Current = entry.Copy();
		Remove( Recent, entry.Key );
		Recent.Insert( 0, entry.Copy() );
		while ( Recent.Count > MostRecent ) Recent.RemoveAt( Recent.Count - 1 );
	}

	/// <summary>Whether <paramref name="key"/> is a favourite.</summary>
	public bool IsFavourite( string key ) => IndexOf( Favourites, key ) >= 0;

	/// <summary>Makes <paramref name="entry"/> a favourite, or not; true when it is one now.</summary>
	public bool ToggleFavourite( PicassoModelEntry entry )
	{
		if ( entry is null ) return false;
		var key = entry.Key;
		if ( Remove( Favourites, key ) ) return false;
		if ( Favourites.Count >= MostFavourites ) Favourites.RemoveAt( Favourites.Count - 1 );
		Favourites.Insert( 0, entry.Copy() );
		return true;
	}

	/// <summary>Updates what the lists say about <paramref name="entry"/>'s model (its kind once read, its path once loaded).</summary>
	public void Learn( PicassoModelEntry entry )
	{
		if ( entry is null ) return;
		var key = entry.Key;
		Update( Recent, key, entry );
		Update( Favourites, key, entry );
		if ( Current is not null && Current.Key == key ) Copy( entry, Current );
	}

	/// <summary>
	/// Brings every model path to today's through <paramref name="current"/> (<see cref="PicassoModelPaths.Current"/>):
	/// a recent or favourite moved to its new path (a copy already there wins), or dropped when "" (the model is gone);
	/// the worn model moved, or back to the original when gone. True when anything changed.
	/// </summary>
	public bool Migrate( System.Func<string, string> current )
	{
		var changed = MigrateList( Recent, current );
		if ( MigrateList( Favourites, current ) ) changed = true;
		if ( Current is not null && Current.Source != PicassoModelChoice.Default && (Current.Model ?? "") != "" )
		{
			var now = current( Current.Model );
			if ( now == "" )
			{
				Current = null;
				changed = true;
			}
			else if ( now != Current.Model )
			{
				Move( Current, now );
				changed = true;
			}
		}
		return changed;
	}

	static bool MigrateList( List<PicassoModelEntry> list, System.Func<string, string> current )
	{
		var changed = false;
		for ( int i = 0; i < list.Count; i++ )
		{
			var entry = list[i];
			if ( entry is null || entry.Source == PicassoModelChoice.Workshop || (entry.Model ?? "") == "" ) continue;
			var now = current( entry.Model );
			if ( now == entry.Model ) continue;
			changed = true;
			if ( now != "" ) Move( entry, now );
			// Gone, or now the same model as one before it in the list: the earlier one stays
			if ( now == "" || IndexOf( list, entry.Key ) < i )
			{
				list.RemoveAt( i );
				i--;
			}
		}
		return changed;
	}

	// The entry names its model by its new path (its picture too, when it was the path's)
	static void Move( PicassoModelEntry entry, string path )
	{
		if ( (entry.Thumb ?? "") == "thumb:" + entry.Model ) entry.Thumb = "thumb:" + path;
		entry.Model = path;
	}

	/// <summary>Makes the lists sound after loading: nulls dropped, caps kept, a default entry never current.</summary>
	public void Tidy()
	{
		if ( Recent is null ) Recent = new List<PicassoModelEntry>();
		if ( Favourites is null ) Favourites = new List<PicassoModelEntry>();
		for ( int i = Recent.Count - 1; i >= 0; i-- )
			if ( Recent[i] is null || !PicassoModelChoice.Valid( Recent[i].Choice() ) ) Recent.RemoveAt( i );
		for ( int i = Favourites.Count - 1; i >= 0; i-- )
			if ( Favourites[i] is null || !PicassoModelChoice.Valid( Favourites[i].Choice() ) ) Favourites.RemoveAt( i );
		while ( Recent.Count > MostRecent ) Recent.RemoveAt( Recent.Count - 1 );
		while ( Favourites.Count > MostFavourites ) Favourites.RemoveAt( Favourites.Count - 1 );
		if ( Current is not null && (Current.Source == PicassoModelChoice.Default || !PicassoModelChoice.Valid( Current.Choice() )) ) Current = null;
	}

	static void Update( List<PicassoModelEntry> list, string key, PicassoModelEntry from )
	{
		var at = IndexOf( list, key );
		if ( at >= 0 ) Copy( from, list[at] );
	}

	static void Copy( PicassoModelEntry from, PicassoModelEntry to )
	{
		if ( from.Model != "" ) to.Model = from.Model;
		if ( from.Kind != "" ) to.Kind = from.Kind;
		if ( from.Thumb != "" ) to.Thumb = from.Thumb;
		if ( from.Title != "" ) to.Title = from.Title;
		if ( from.Author != "" ) to.Author = from.Author;
	}

	static int IndexOf( List<PicassoModelEntry> list, string key )
	{
		for ( int i = 0; i < list.Count; i++ )
			if ( list[i] is not null && list[i].Key == key ) return i;
		return -1;
	}

	static bool Remove( List<PicassoModelEntry> list, string key )
	{
		var at = IndexOf( list, key );
		if ( at < 0 ) return false;
		list.RemoveAt( at );
		return true;
	}
}
