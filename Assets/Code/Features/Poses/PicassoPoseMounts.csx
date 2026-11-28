/// <summary>
/// Which mounted games a pose needs that this machine has: a game counts as mounted here when the Sandbox game's mount
/// listing has the pose's model or one of its props from it. Names through the same listing ("Half-Life 2").
/// </summary>
public static class PicassoPoseMounts
{
	/// <summary>The games <paramref name="pose"/> needs that aren't mounted here.</summary>
	public static List<string> Missing( PicassoPoseFile pose )
	{
		var missing = new List<string>();
		foreach ( var mount in pose.Mounts )
			if ( !Has( pose, mount ) ) missing.Add( mount );
		return missing;
	}

	/// <summary>Whether a model of <paramref name="mount"/> that <paramref name="pose"/> uses is available here.</summary>
	static bool Has( PicassoPoseFile pose, string mount )
	{
		if ( PicassoPoseLimits.MountOfPath( pose.Model ) == mount && Listed( pose.Model ) ) return true;
		foreach ( var prop in pose.Props )
			if ( prop.Mount == mount && Listed( prop.Model ) ) return true;
		return false;
	}

	/// <summary>Whether this mount:// model path is from a game mounted here.</summary>
	public static bool Listed( string path ) => PicassoPoseLimits.IsModelPath( path ) && MountedPrefabs.IsListed( path );

	/// <summary>
	/// Whether game <paramref name="ident"/> is mounted here: the game knows its title and it isn't among the
	/// installed-but-not-mounted games the Sandbox game lists.
	/// </summary>
	public static bool IsMounted( string ident )
	{
		if ( !PicassoPoseLimits.IsIdent( ident ) ) return false;
		var mounted = !string.IsNullOrEmpty( MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" ) );
		if ( mounted )
			foreach ( var tag in new string[] { "npc", "weapon", "item" } )
				foreach ( var info in MountedPrefabs.Unmounted( tag ) )
				{
					var found = Json.Deserialize<PicassoModelsMountInfo>( Json.Serialize( info ) );
					if ( found is not null && found.Ident == ident ) mounted = false;
				}
		return mounted;
	}

	/// <summary>A game's name ("Half-Life 2"), the ident itself when unknown.</summary>
	public static string Title( string ident )
	{
		if ( !PicassoPoseLimits.IsIdent( ident ) ) return "";
		var title = MountedPrefabs.GameTitle( "mount://" + ident + "/models/x.vmdl" );
		return string.IsNullOrEmpty( title ) ? ident : title;
	}

	/// <summary>"You need these games mounted to use this pose: Half-Life 2, Counter-Strike: Source."</summary>
	public static string Needs( List<string> missing )
	{
		var names = new List<string>();
		foreach ( var mount in missing ) names.Add( Title( mount ) );
		return (missing.Count == 1 ? "You need this game mounted to use this pose: " : "You need these games mounted to use this pose: ") + string.Join( ", ", names ) + ".";
	}
}
