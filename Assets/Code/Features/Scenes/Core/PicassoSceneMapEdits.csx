/// <summary>
/// The World: every change to the map's own objects on this server (one World per server, the host's; see
/// <see cref="PicassoSceneMapEdit"/>), one synced text of a line each. Engine-free.
/// </summary>
public sealed class PicassoSceneMapEdits
{
	public const int MostEdits = 1000;

	public List<PicassoSceneMapEdit> All { get; set; } = new List<PicassoSceneMapEdit>();

	public PicassoSceneMapEdit Find( string key )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Key == key ) return All[i];
		return null;
	}

	/// <summary>Keeps <paramref name="edit"/> in place of the one with its key (an empty edit takes it out); false when full.</summary>
	public bool Set( PicassoSceneMapEdit edit )
	{
		for ( int i = 0; i < All.Count; i++ )
		{
			if ( All[i].Key != edit.Key ) continue;
			if ( edit.IsEmpty ) All.RemoveAt( i );
			else All[i] = edit;
			return true;
		}
		if ( edit.IsEmpty ) return true;
		if ( All.Count >= MostEdits ) return false;
		All.Add( edit );
		return true;
	}

	public string Write()
	{
		var b = new System.Text.StringBuilder();
		for ( int i = 0; i < All.Count; i++ )
		{
			if ( i > 0 ) b.Append( '\n' );
			b.Append( All[i].Write() );
		}
		return b.ToString();
	}

	public static PicassoSceneMapEdits Read( string text )
	{
		var edits = new PicassoSceneMapEdits();
		if ( string.IsNullOrEmpty( text ) ) return edits;
		var lines = text.Split( '\n' );
		for ( int i = 0; i < lines.Length && edits.All.Count < MostEdits; i++ )
		{
			var edit = PicassoSceneMapEdit.Read( lines[i] );
			if ( edit is not null && !edit.IsEmpty && edits.Find( edit.Key ) is null ) edits.All.Add( edit );
		}
		return edits;
	}
}
