/// <summary>
/// Every scene in the world now (the host keeps them; one synced text, a line each): find one, the ones a player owns
/// or may edit. Engine-free.
/// </summary>
public sealed class PicassoSceneShares
{
	public const int MostScenes = 64;

	public List<PicassoSceneShare> All { get; set; } = new List<PicassoSceneShare>();

	public PicassoSceneShare Find( string id )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Id == id ) return All[i];
		return null;
	}

	/// <summary>The scenes Steam id <paramref name="steam"/> may edit, theirs first.</summary>
	public List<PicassoSceneShare> EditableBy( string steam, bool isHost )
	{
		var list = new List<PicassoSceneShare>();
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Owner == steam ) list.Add( All[i] );
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Owner != steam && All[i].MayEdit( steam, isHost ) ) list.Add( All[i] );
		return list;
	}

	public List<PicassoSceneShare> OwnedBy( string steam )
	{
		var list = new List<PicassoSceneShare>();
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Owner == steam ) list.Add( All[i] );
		return list;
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

	/// <summary>The scenes in <paramref name="text"/> (<see cref="Write"/>'s), bad lines and repeated ids left out.</summary>
	public static PicassoSceneShares Read( string text )
	{
		var shares = new PicassoSceneShares();
		if ( string.IsNullOrEmpty( text ) ) return shares;
		var lines = text.Split( '\n' );
		for ( int i = 0; i < lines.Length && shares.All.Count < MostScenes; i++ )
		{
			var share = PicassoSceneShare.Read( lines[i] );
			if ( share is not null && shares.Find( share.Id ) is null ) shares.All.Add( share );
		}
		return shares;
	}
}
