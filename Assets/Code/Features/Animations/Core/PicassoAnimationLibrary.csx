/// <summary>
/// Your saved animations (<c>picasso/animations/library.json</c>), newest first, at most
/// <see cref="PicassoAnimationLimits.MostSaved"/>. Engine-free.
/// </summary>
public sealed class PicassoAnimationLibrary
{
	public List<PicassoAnimationEntry> Entries { get; set; } = new List<PicassoAnimationEntry>();

	/// <summary>The entry <paramref name="id"/>, or null.</summary>
	public PicassoAnimationEntry Find( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		for ( int i = 0; i < Entries.Count; i++ )
			if ( Entries[i].Id == id ) return Entries[i];
		return null;
	}

	public int IndexOf( string id )
	{
		for ( int i = 0; i < Entries.Count; i++ )
			if ( Entries[i].Id == id ) return i;
		return -1;
	}

	/// <summary>
	/// Keeps <paramref name="code"/>: in place of entry <paramref name="id"/> when there is one, else as a new entry
	/// first (made at <paramref name="now"/> with id <paramref name="newId"/>). Returns "" or why it can't (mistakes in
	/// the code, or a full library); the kept entry is then <see cref="Last"/>.
	/// </summary>
	public string Keep( string id, string code, string model, string newId, long now ) => KeepRead( id, code, PicassoAnimationCode.Read( code ), model, newId, now );

	/// <summary>As <see cref="Keep"/>, with <paramref name="code"/> already read as <paramref name="clip"/> (reading long code twice in one frame costs too much).</summary>
	public string KeepRead( string id, string code, PicassoAnimationClip clip, string model, string newId, long now )
	{
		if ( clip is null || !clip.IsGood ) return clip is null ? "There's nothing to keep" : PicassoAnimationCode.Why( clip );
		var entry = Find( id );
		if ( entry is null )
		{
			var full = PicassoAnimationLimits.SavedRefusal( Entries.Count );
			if ( full != "" ) return full;
			entry = new PicassoAnimationEntry();
			entry.Id = newId;
			entry.Created = now;
			entry.Model = model ?? "";
			Entries.Insert( 0, entry );
		}
		entry.Code = code;
		entry.Describe( clip );
		Last = entry;
		return "";
	}

	/// <summary>The entry the last <see cref="Keep"/> kept.</summary>
	public PicassoAnimationEntry Last { get; private set; }

	/// <summary>Takes entry <paramref name="id"/> out; false when there is none.</summary>
	public bool Remove( string id )
	{
		var at = IndexOf( id );
		if ( at < 0 ) return false;
		Entries.RemoveAt( at );
		return true;
	}

	/// <summary>Drops what doesn't belong after reading from disk: entries without an id or with code over the cap, and any past the most kept.</summary>
	public void Tidy()
	{
		if ( Entries is null ) Entries = new List<PicassoAnimationEntry>();
		for ( int i = Entries.Count - 1; i >= 0; i-- )
		{
			var entry = Entries[i];
			if ( entry is null || string.IsNullOrEmpty( entry.Id ) || entry.Code is null || entry.Code.Length > PicassoAnimationLimits.MostCode ) Entries.RemoveAt( i );
		}
		while ( Entries.Count > PicassoAnimationLimits.MostSaved ) Entries.RemoveAt( Entries.Count - 1 );
	}
}
