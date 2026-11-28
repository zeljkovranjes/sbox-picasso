/// <summary>
/// Every character the host set (<see cref="PicassoAdminForce"/>): one per player, and at most one for everyone.
/// A player's own outranks the one for everyone. Lives only while the host hosts (never saved) and is synced to
/// everyone as one small JSON string. Engine-free.
/// </summary>
public sealed class PicassoAdminForces
{
	public const int Most = 64;

	public List<PicassoAdminForce> Players { get; set; } = new List<PicassoAdminForce>();

	/// <summary>The force on the player with Steam id <paramref name="player"/>: their own, else the one for everyone, else null.</summary>
	public PicassoAdminForce For( string player )
	{
		PicassoAdminForce everyone = null;
		foreach ( var force in Players )
		{
			if ( force.Everyone ) everyone = force;
			else if ( force.Player == (player ?? "") ) return force;
		}
		return everyone;
	}

	/// <summary>The force set on exactly <paramref name="player"/> ("" for the one for everyone), or null.</summary>
	public PicassoAdminForce Exactly( string player )
	{
		foreach ( var force in Players )
			if ( force.Player == (player ?? "") ) return force;
		return null;
	}

	/// <summary>Sets <paramref name="force"/> (replacing an earlier one on the same player); false when invalid, empty or full.</summary>
	public bool Set( PicassoAdminForce force )
	{
		if ( force is null || !force.ModelValid() || !force.Any ) return false;
		Remove( force.Player );
		if ( Players.Count >= Most ) return false;
		Clean( force );
		Players.Add( force );
		return true;
	}

	/// <summary>Takes the force off <paramref name="player"/> ("" for the one for everyone); false when there was none.</summary>
	public bool Remove( string player )
	{
		var removed = false;
		for ( int i = Players.Count - 1; i >= 0; i-- )
		{
			if ( Players[i].Player != (player ?? "") ) continue;
			Players.RemoveAt( i );
			removed = true;
		}
		return removed;
	}

	/// <summary>
	/// Drops the forces of players whose connection is gone (<paramref name="connected"/>: the connection ids here);
	/// how many went. The one for everyone stays.
	/// </summary>
	public int Leave( List<string> connected )
	{
		var gone = 0;
		for ( int i = Players.Count - 1; i >= 0; i-- )
		{
			var force = Players[i];
			if ( force.Everyone || connected.Contains( force.Connection ?? "" ) ) continue;
			Players.RemoveAt( i );
			gone++;
		}
		return gone;
	}

	/// <summary>Keeps forces read from the network within bounds: anyone can send anything.</summary>
	public void Tidy()
	{
		if ( Players is null ) Players = new List<PicassoAdminForce>();
		for ( int i = Players.Count - 1; i >= 0; i-- )
		{
			var force = Players[i];
			if ( force is null || i >= Most )
			{
				Players.RemoveAt( i );
				continue;
			}
			if ( !force.ModelValid() ) force.ClearModel();
			Clean( force );
			if ( !force.Any ) Players.RemoveAt( i );
		}
	}

	static void Clean( PicassoAdminForce force )
	{
		force.Player = PicassoAdminModelRule.Clean( force.Player, 32 );
		force.Connection = PicassoAdminModelRule.Clean( force.Connection, 64 );
		force.Name = PicassoAdminModelRule.Clean( force.Name, PicassoServerRules.MostName );
		force.By = PicassoAdminModelRule.Clean( force.By, PicassoServerRules.MostName );
		force.Reason = PicassoAdminModelRule.Clean( force.Reason, PicassoAdminModelRule.MostReason );
		force.ModelTitle = PicassoAdminModelRule.Clean( force.ModelTitle, PicassoAdminModelRule.MostTitle );
		force.ModelIdent = (force.ModelIdent ?? "").ToLowerInvariant();
		if ( force.ModelPath is null ) force.ModelPath = "";
		if ( force.ModelKind is null ) force.ModelKind = "";
		if ( force.ModelSource is null ) force.ModelSource = "";
	}
}
