/// <summary>
/// Which game owns a mounted model. A game's mount lists the base content it ships with as its own. Measured
/// 2026-11-28 (the engine's mounts, models without dev-only ones): HL2 has 3274; CS:S 3549, 2163 of them HL2's (its
/// rebels, zombies, props); Garry's Mod 6257, 3101 of them HL2's and 1386 CS:S's (its player models and hostages). A
/// path belongs to the first game in <see cref="Before"/> that has it: HL2's base content to HL2, CS:S's player models
/// that Garry's Mod ships too to CS:S, and only the rest to the game itself.
/// Paths are compared without their <c>mount://&lt;ident&gt;/</c> and in lower case. Engine-free.
/// </summary>
public sealed class PicassoModelsMountOwners
{
	/// <summary>
	/// The games whose files <paramref name="ident"/>'s mount may list as its own, oldest owner first ("css": hl2;
	/// "gmod": hl2, css). Empty for a game that carries nobody else's files.
	/// </summary>
	public static string[] Before( string ident )
	{
		switch ( ident ?? "" )
		{
			// Source 1: HL2 is every Source game's base; Garry's Mod also ships CS:S's player models and hostages
			case "css":
			case "hl2ep1":
			case "hl2ep2":
			case "episodic":
			case "lostcoast":
			case "hl2mp":
			case "portal":
				return new string[] { "hl2" };
			case "gmod":
				return new string[] { "hl2", "css" };
			// GoldSrc: the mods run on Half-Life's valve/ folder
			case "opfor":
			case "bshift":
			case "cstrike":
			case "czero":
			case "ricochet":
			case "tfc":
			case "dmc":
			case "dod":
				return new string[] { "hl1" };
		}
		return new string[0];
	}

	/// <summary>A model's path inside its game, lower case ("mount://css/Models/X.mdl.vmdl" → "models/x.mdl.vmdl").</summary>
	public static string Inside( string path )
	{
		var p = (path ?? "").Replace( '\\', '/' );
		if ( p.StartsWith( "mount://" ) )
		{
			var slash = p.IndexOf( '/', 8 );
			p = slash >= 0 ? p.Substring( slash + 1 ) : "";
		}
		return p.TrimStart( '/' ).ToLowerInvariant();
	}

	/// <summary>The mount ident of a path ("mount://css/models/x.mdl.vmdl" → "css"; "" when it isn't a mount path).</summary>
	public static string GameOf( string path )
	{
		var p = path ?? "";
		if ( !p.StartsWith( "mount://" ) ) return "";
		var slash = p.IndexOf( '/', 8 );
		return slash > 8 ? p.Substring( 8, slash - 8 ) : p.Substring( 8 );
	}

	/// <summary>
	/// Words for a game whose every model belongs to the games before it: its own files aren't on this machine, only the
	/// base its mount found (<paramref name="owners"/>: their titles).
	/// </summary>
	public static string OnlyOwners( string title, List<string> owners )
	{
		var names = "";
		for ( int i = 0; owners is not null && i < owners.Count; i++ )
			names += (i == 0 ? "" : i == owners.Count - 1 ? " and " : ", ") + owners[i];
		if ( names == "" ) names = "another game";
		return "Only " + names + " models are here: " + (title ?? "this game") + "'s own files weren't found";
	}
}
