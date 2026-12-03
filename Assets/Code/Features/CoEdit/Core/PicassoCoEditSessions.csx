/// <summary>Every co-edit session on the server (the host keeps them; one synced text, a line each). Engine-free.</summary>
public sealed class PicassoCoEditSessions
{
	public List<PicassoCoEditSession> All { get; set; } = new List<PicassoCoEditSession>();

	/// <summary>The session <paramref name="owner"/> runs, or null.</summary>
	public PicassoCoEditSession Of( string owner )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Owner == owner ) return All[i];
		return null;
	}

	/// <summary>The session <paramref name="steam"/> is a guest in, or null.</summary>
	public PicassoCoEditSession GuestIn( string steam )
	{
		for ( int i = 0; i < All.Count; i++ )
			if ( All[i].Guests.Contains( steam ) ) return All[i];
		return null;
	}

	/// <summary>Takes a player out everywhere (they left): their own session ends, they leave others'.</summary>
	public bool RemovePlayer( string steam )
	{
		var changed = false;
		for ( int i = All.Count - 1; i >= 0; i-- )
		{
			var s = All[i];
			if ( s.Owner == steam )
			{
				All.RemoveAt( i );
				changed = true;
				continue;
			}
			if ( s.IsMember( steam ) || s.Invited.Contains( steam ) )
			{
				s.Remove( steam );
				changed = true;
			}
		}
		return changed;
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

	public static PicassoCoEditSessions Read( string text )
	{
		var sessions = new PicassoCoEditSessions();
		if ( string.IsNullOrEmpty( text ) ) return sessions;
		var lines = text.Split( '\n' );
		for ( int i = 0; i < lines.Length && sessions.All.Count < PicassoCoEditRules.MostSessions; i++ )
		{
			var s = PicassoCoEditSession.Read( lines[i] );
			if ( s is not null && sessions.Of( s.Owner ) is null ) sessions.All.Add( s );
		}
		return sessions;
	}
}
