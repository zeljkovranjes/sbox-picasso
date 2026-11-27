/// <summary>The admin log: what the host did on their server, newest first, at most <see cref="Most"/> kept.</summary>
public sealed class PicassoAdminLog
{
	public const int Most = 1000;

	public List<PicassoAdminLogEntry> Entries { get; set; } = new List<PicassoAdminLogEntry>();

	/// <summary>Adds an entry at the top; the oldest go past <see cref="Most"/>.</summary>
	public void Add( long ticks, string action, string target, string detail )
	{
		var entry = new PicassoAdminLogEntry();
		entry.Ticks = ticks;
		entry.Action = action ?? "";
		entry.Target = target ?? "";
		entry.Detail = detail ?? "";
		Entries.Insert( 0, entry );
		while ( Entries.Count > Most ) Entries.RemoveAt( Entries.Count - 1 );
	}

	/// <summary>The entries whose action, target or detail holds <paramref name="search"/> (all for "").</summary>
	public List<PicassoAdminLogEntry> Matching( string search )
	{
		var found = new List<PicassoAdminLogEntry>();
		foreach ( var entry in Entries )
		{
			if ( entry is null ) continue;
			if ( search == "" || Has( entry.Action, search ) || Has( entry.Target, search ) || Has( entry.Detail, search ) ) found.Add( entry );
		}
		return found;
	}

	static bool Has( string text, string search ) => (text ?? "").IndexOf( search, System.StringComparison.OrdinalIgnoreCase ) >= 0;
}
