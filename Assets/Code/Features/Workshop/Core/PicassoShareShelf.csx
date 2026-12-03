/// <summary>
/// Your own Workshop lists, the Steam Workshop's "Favorites" and "Subscribed items": shares you marked as favourites
/// and shares you used (Wear, Use, Keep a copy), each by id, newest first, at most <see cref="Most"/> each (the oldest
/// go). Kept as text (<see cref="Write"/>, <see cref="Read"/>): a line per id, "F " for a favourite, "U " for a used
/// one. Engine-free.
/// </summary>
public sealed class PicassoShareShelf
{
	/// <summary>The most ids each list keeps.</summary>
	public const int Most = 200;
	const int MostId = 64;

	/// <summary>Your favourites, newest first.</summary>
	public List<string> Favourites { get; private set; } = new List<string>();

	/// <summary>What you used, most recently used first.</summary>
	public List<string> Used { get; private set; } = new List<string>();

	/// <summary>Whether share <paramref name="id"/> is a favourite.</summary>
	public bool IsFavourite( string id ) => Favourites.Contains( id );

	/// <summary>Marks or unmarks share <paramref name="id"/> as a favourite; true when it is one now.</summary>
	public bool ToggleFavourite( string id )
	{
		if ( Favourites.Remove( id ) ) return false;
		Put( Favourites, id );
		return true;
	}

	/// <summary>Notes that you used share <paramref name="id"/> now (it moves to the front).</summary>
	public void NoteUsed( string id ) => Put( Used, id );

	/// <summary>Takes share <paramref name="id"/> off both lists (it left the workshop, or you cleared it).</summary>
	public void Forget( string id )
	{
		Favourites.Remove( id );
		Used.Remove( id );
	}

	/// <summary>Both lists as text, to keep.</summary>
	public string Write()
	{
		var text = new System.Text.StringBuilder();
		foreach ( var id in Favourites ) text.Append( "F " ).Append( id ).Append( '\n' );
		foreach ( var id in Used ) text.Append( "U " ).Append( id ).Append( '\n' );
		return text.ToString();
	}

	/// <summary>Takes both lists from <paramref name="text"/> (as <see cref="Write"/> made it); lines that don't read are skipped.</summary>
	public void Read( string text )
	{
		Favourites.Clear();
		Used.Clear();
		if ( string.IsNullOrEmpty( text ) ) return;
		foreach ( var raw in text.Split( '\n' ) )
		{
			var line = raw.Trim();
			if ( line.Length < 3 || line[1] != ' ' ) continue;
			var id = line.Substring( 2 ).Trim();
			if ( !IsId( id ) ) continue;
			var list = line[0] == 'F' ? Favourites : line[0] == 'U' ? Used : null;
			if ( list is null || list.Contains( id ) || list.Count >= Most ) continue;
			list.Add( id );
		}
	}

	// A share id: letters, digits and dashes, at most MostId characters
	static bool IsId( string id )
	{
		if ( id.Length == 0 || id.Length > MostId ) return false;
		foreach ( var c in id )
			if ( !char.IsLetterOrDigit( c ) && c != '-' ) return false;
		return true;
	}

	static void Put( List<string> list, string id )
	{
		if ( string.IsNullOrEmpty( id ) || !IsId( id ) ) return;
		list.Remove( id );
		list.Insert( 0, id );
		if ( list.Count > Most ) list.RemoveAt( list.Count - 1 );
	}
}
