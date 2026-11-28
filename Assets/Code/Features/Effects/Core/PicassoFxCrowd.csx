/// <summary>
/// <c>Players</c> as a script reads it: how many other players are near the wearer (<c>Players.Near( r )</c>), how far
/// the nearest is (<c>Players.Nearest</c>) and which way (<c>Players.NearestDirection</c>). Counts, distances and
/// directions only, never who: no name, id, object or place of another player reaches a script. The places come from
/// the scene's players about ten times a second (<see cref="PicassoFxCaps.NearSeconds"/>), at most
/// <see cref="PicassoFxCaps.NearMostRadius"/> away; the wearer is the one standing where they stand. Engine-free.
/// </summary>
public sealed class PicassoFxCrowd
{
	const int Most = PicassoFxCaps.NearMostPlayers;
	// Within this of the wearer's own place is the wearer
	const float Self = 8f;

	public float[] X { get; set; } = new float[Most];
	public float[] Y { get; set; } = new float[Most];
	public float[] Z { get; set; } = new float[Most];
	public int Count { get; private set; }

	/// <summary>Where the wearer stands now.</summary>
	public Vector3 Wearer { get; set; }

	/// <summary>Starts a new reading of the players' places.</summary>
	public void Clear() => Count = 0;

	/// <summary>Adds a player's place (not finite, or past the most: left out).</summary>
	public void Add( Vector3 at )
	{
		if ( Count >= Most || !PicassoFxCaps.Finite( at ) ) return;
		X[Count] = at.x;
		Y[Count] = at.y;
		Z[Count] = at.z;
		Count++;
	}

	/// <summary>Takes <paramref name="other"/>'s places (the scene's reading, shared by every run).</summary>
	public void Take( PicassoFxCrowd other )
	{
		Count = 0;
		for ( int i = 0; i < other.Count; i++ ) Add( new Vector3( other.X[i], other.Y[i], other.Z[i] ) );
	}

	/// <summary>How many other players are within <paramref name="radius"/> inches (held to 0..<see cref="PicassoFxCaps.NearMostRadius"/>).</summary>
	public int Near( float radius )
	{
		var r = float.IsFinite( radius ) ? Math.Clamp( radius, 0f, PicassoFxCaps.NearMostRadius ) : 0f;
		var n = 0;
		for ( int i = 0; i < Count; i++ )
		{
			var d = Distance( i );
			if ( d > Self && d <= r ) n++;
		}
		return n;
	}

	/// <summary>How far the nearest other player is (inches), or -1 when none is within <see cref="PicassoFxCaps.NearMostRadius"/>.</summary>
	public float Nearest => NearestIndex() < 0 ? -1f : Distance( NearestIndex() );

	/// <summary>Which way the nearest other player is (length 1), or zero when none is near.</summary>
	public Vector3 NearestDirection
	{
		get
		{
			var i = NearestIndex();
			if ( i < 0 ) return new Vector3( 0f, 0f, 0f );
			var d = Distance( i );
			return new Vector3( (X[i] - Wearer.x) / d, (Y[i] - Wearer.y) / d, (Z[i] - Wearer.z) / d );
		}
	}

	int NearestIndex()
	{
		var best = -1;
		var bestDistance = PicassoFxCaps.NearMostRadius;
		for ( int i = 0; i < Count; i++ )
		{
			var d = Distance( i );
			if ( d <= Self || d > bestDistance ) continue;
			best = i;
			bestDistance = d;
		}
		return best;
	}

	float Distance( int i )
	{
		var dx = X[i] - Wearer.x;
		var dy = Y[i] - Wearer.y;
		var dz = Z[i] - Wearer.z;
		return MathF.Sqrt( dx * dx + dy * dy + dz * dz );
	}
}
