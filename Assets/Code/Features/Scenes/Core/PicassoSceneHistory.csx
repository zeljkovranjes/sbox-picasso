/// <summary>
/// The host's history of changes to the world's scenes, newest last, at most <see cref="MostChanges"/> (the oldest go
/// first), each texts-capped so a long session can't fill memory: a change whose before or after is over
/// <see cref="MostText"/> keeps its words but can't be put back. Engine-free.
/// </summary>
public sealed class PicassoSceneHistory
{
	public const int MostChanges = 400;
	public const int MostText = 24000;

	public List<PicassoSceneChange> All { get; set; } = new List<PicassoSceneChange>();
	int _next = 1;

	/// <summary>Goes up with every change kept or put back.</summary>
	public int Version { get; private set; }

	public PicassoSceneChange Add( PicassoSceneChange change )
	{
		change.Id = _next++;
		if ( (change.Before ?? "").Length > MostText || (change.After ?? "").Length > MostText )
		{
			// Too large to keep: its words stay, it can't be put back
			change.Before = "";
			change.After = "";
			change.Op = "note";
		}
		All.Add( change );
		while ( All.Count > MostChanges ) All.RemoveAt( 0 );
		Version++;
		return change;
	}

	public PicassoSceneChange Find( int id )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Id == id ) return All[i];
		return null;
	}

	/// <summary>Whether <paramref name="change"/> can be put back (not already, and its texts were kept).</summary>
	public static bool CanRevert( PicassoSceneChange change )
	{
		if ( change is null || change.Reverted ) return false;
		if ( change.Op == "note" ) return false;
		if ( change.Op == "spawn" || change.Op == "text" ) return true;
		return change.Before != "";
	}

	/// <summary>The changes of Steam id <paramref name="who"/> not put back yet, newest first (how "put back all" walks them).</summary>
	public List<PicassoSceneChange> ByPlayer( string who )
	{
		var list = new List<PicassoSceneChange>();
		for ( int i = All.Count - 1; i >= 0; i-- )
			if ( All[i].Who == who && !All[i].Reverted ) list.Add( All[i] );
		return list;
	}

	public void MarkReverted( PicassoSceneChange change )
	{
		change.Reverted = true;
		Version++;
	}
}
