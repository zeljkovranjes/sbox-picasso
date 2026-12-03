/// <summary>
/// Model paths saved by an earlier version, brought to today's: the one resolver every list that keeps model paths
/// goes through (your recents, favourites and worn model, a loadout's model, the server's model rules). A mounted
/// Source game's model was "mount://hl2/models/x.vmdl" and is "mount://hl2/models/x.mdl.vmdl" now; the games' scans
/// on this machine (<see cref="PicassoModelsMountScans"/>) say which extension each game's models have and which of
/// them exist. Engine-free.
/// </summary>
public static class PicassoModelPaths
{
	const string Plain = ".vmdl";
	const string SourceModel = ".mdl.vmdl";

	/// <summary>
	/// Today's path of <paramref name="path"/>: the path itself when it isn't a mount path or can't be told (its game
	/// never scanned here, or scanned with this path); the same folder and name with its game's extension when its game's
	/// models have another (Source games: ".mdl.vmdl"), whether or not an unfinished scan has reached it yet; "" when
	/// it is in the old form and its game's finished scan has neither (the model is gone).
	/// </summary>
	public static string Current( string path, PicassoModelsMountScans scans )
	{
		var p = path ?? "";
		var game = PicassoModelChoice.GameOf( p );
		if ( game == "" || scans is null ) return p;
		var scan = scans.Find( game );
		if ( scan is null || Knows( scan, p ) ) return p;
		var lower = p.ToLowerInvariant();
		if ( !lower.EndsWith( Plain ) || lower.EndsWith( SourceModel ) || !SourceGame( scan ) ) return p;
		var today = p.Substring( 0, p.Length - Plain.Length ) + SourceModel;
		if ( Knows( scan, today ) || !scan.Complete ) return today;
		return "";
	}

	// Whether the scan read the path (a body or not)
	static bool Knows( PicassoModelsMountScan scan, string path )
	{
		foreach ( var body in scan.Bodies )
			if ( string.Equals( PicassoModelsMountScan.PathOf( body ), path, System.StringComparison.OrdinalIgnoreCase ) ) return true;
		foreach ( var rejected in scan.Rejected )
			if ( string.Equals( rejected, path, System.StringComparison.OrdinalIgnoreCase ) ) return true;
		return false;
	}

	// Whether the game's models are Source models (their paths end in ".mdl.vmdl"), going by the first one read
	static bool SourceGame( PicassoModelsMountScan scan )
	{
		var first = scan.Bodies.Count > 0 ? PicassoModelsMountScan.PathOf( scan.Bodies[0] ) : scan.Rejected.Count > 0 ? scan.Rejected[0] : "";
		return first.ToLowerInvariant().EndsWith( SourceModel );
	}
}
