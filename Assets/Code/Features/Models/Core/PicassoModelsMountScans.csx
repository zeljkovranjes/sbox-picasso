/// <summary>
/// Every mounted game's scan kept on this machine (picasso/models-mounts.json): one <see cref="PicassoModelsMountScan"/>
/// per game, at most <see cref="MostGames"/>, each with at most <see cref="MostPaths"/> bodies and rejected paths. A scan
/// made under other rules (<see cref="RulesVersion"/>) or for another model count is started again. Engine-free.
/// </summary>
public sealed class PicassoModelsMountScans
{
	public const int MostGames = 64;
	public const int MostPaths = 8000;
	/// <summary>
	/// Bumped whenever what a scan keeps changes (1: the armature scan, 2026-11-28; 2: paths owned by an earlier game
	/// left out, and the classifier's torsos, crawlers and craft, 2026-11-28; 3: meshes that don't hold their skeleton,
	/// 2026-11-28).
	/// </summary>
	public const int RulesVersion = 3;

	public List<PicassoModelsMountScan> Games { get; set; } = new List<PicassoModelsMountScan>();

	/// <summary>Drops malformed entries and keeps the caps.</summary>
	public void Tidy()
	{
		if ( Games is null ) Games = new List<PicassoModelsMountScan>();
		for ( int i = Games.Count - 1; i >= 0; i-- )
		{
			var game = Games[i];
			if ( game is null || (game.Game ?? "") == "" || game.Bodies is null || game.Rejected is null ) Games.RemoveAt( i );
		}
		while ( Games.Count > MostGames ) Games.RemoveAt( 0 );
		foreach ( var game in Games )
		{
			while ( game.Bodies.Count > MostPaths ) game.Bodies.RemoveAt( game.Bodies.Count - 1 );
			while ( game.Rejected.Count > MostPaths ) game.Rejected.RemoveAt( game.Rejected.Count - 1 );
		}
	}

	/// <summary>The scan kept for <paramref name="game"/>, or null.</summary>
	public PicassoModelsMountScan Find( string game )
	{
		foreach ( var kept in Games )
			if ( kept.Game == game ) return kept;
		return null;
	}

	/// <summary>
	/// The scan for <paramref name="game"/> with <paramref name="signature"/> models whose owners (the games before it)
	/// have <paramref name="owners"/>: the kept one when it was made for those counts under these rules, else a new one
	/// (replacing the old).
	/// </summary>
	public PicassoModelsMountScan For( string game, int signature, int owners )
	{
		var kept = Find( game );
		if ( kept is null )
		{
			kept = new PicassoModelsMountScan();
			kept.Game = game ?? "";
			Games.Add( kept );
			while ( Games.Count > MostGames ) Games.RemoveAt( 0 );
		}
		if ( kept.Signature != signature || kept.Owners != owners || kept.Rules != RulesVersion ) kept.Restart( signature, owners, RulesVersion );
		return kept;
	}

	/// <summary>How many bodies the kept scan of <paramref name="game"/> found (0: none kept).</summary>
	public int BodiesOf( string game )
	{
		var kept = Find( game );
		return kept is null || kept.Rules != RulesVersion ? 0 : kept.Bodies.Count;
	}
}
