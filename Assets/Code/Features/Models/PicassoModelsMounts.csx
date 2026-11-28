/// <summary>
/// What the selector knows about mounted games: the games the Sandbox game can mount (by ident, with their Steam
/// logos), which listed files are never read (a Source model's <c>.mdl.animated.vmdl</c> twin carries the same body),
/// and that twin (the one with its sequences). Where characters are kept is the engines' conventions'
/// (<see cref="PicassoModelsAssetConventions"/>).
/// </summary>
public sealed class PicassoModelsMounts
{
	/// <summary>The mount idents the Sandbox game knows (2026-11; others turn up from its unmounted list and other players).</summary>
	public static string[] Known() => new string[] {
		"hl2", "gmod", "css", "hl1", "opfor", "bshift", "cstrike", "czero", "ricochet", "tfc", "dmc", "dod", "svencoop",
		"cof", "quake3", "rtcw", "wolfet", "ns2", "quake", "ss_hd_tfe", "ss_hd_tse", "doom", "hl2ep1", "hl2ep2", "portal",
		"portal2", "tf2", "l4d", "l4d2", "csgo", "dods", "hl2mp", "episodic", "lostcoast" };

	/// <summary>Whether a listed model is worth reading at all: a model, and not a Source model's animation twin.</summary>
	public static bool MayBeBody( string path )
	{
		var p = (path ?? "").ToLowerInvariant();
		return p.EndsWith( ".vmdl" ) && !p.Contains( ".animated." );
	}

	/// <summary>A Source model's twin with its sequences ("x.mdl.vmdl" → "x.mdl.animated.vmdl"); "" for others.</summary>
	public static string AnimatedTwin( string path )
	{
		var p = path ?? "";
		return p.EndsWith( ".mdl.vmdl" ) ? p.Substring( 0, p.Length - 5 ) + ".animated.vmdl" : "";
	}

	/// <summary>The folder a model is in ("mount://hl2/models/humans/group01/x.mdl.vmdl" → "models/humans/group01").</summary>
	public static string FolderOf( string path )
	{
		var p = path ?? "";
		var start = p.StartsWith( "mount://" ) ? p.IndexOf( '/', 8 ) + 1 : 0;
		var end = p.LastIndexOf( '/' );
		return end > start ? p.Substring( start, end - start ) : "";
	}

	/// <summary>The Steam logo of a mounted game (its library logo by app id); "" when its app isn't known.</summary>
	public static string LogoOf( string ident )
	{
		var app = AppOf( ident );
		return app == 0 ? "" : "https://cdn.cloudflare.steamstatic.com/steam/apps/" + app + "/logo.png";
	}

	/// <summary>
	/// The Steam store header art of a mounted game (460×215, opaque, its logo on its own picture) for its card; "" when
	/// its app isn't known. The library logo is transparent and some are black (Half-Life 2's), unseen on a dark card.
	/// </summary>
	public static string HeaderOf( string ident )
	{
		var app = AppOf( ident );
		return app == 0 ? "" : "https://cdn.cloudflare.steamstatic.com/steam/apps/" + app + "/header.jpg";
	}

	/// <summary>The Steam app id of a mount ident (0: none known).</summary>
	public static int AppOf( string ident )
	{
		switch ( ident ?? "" )
		{
			case "hl2": return 220;
			case "gmod": return 4000;
			case "css": return 240;
			case "hl1": return 70;
			case "opfor": return 50;
			case "bshift": return 130;
			case "cstrike": return 10;
			case "czero": return 80;
			case "ricochet": return 60;
			case "tfc": return 20;
			case "dmc": return 40;
			case "dod": return 30;
			case "svencoop": return 225840;
			case "cof": return 223710;
			case "quake3": return 2200;
			case "rtcw": return 9010;
			case "ns2": return 4920;
			case "quake": return 2310;
			case "ss_hd_tfe": return 41000;
			case "ss_hd_tse": return 41010;
			case "doom": return 2280;
			case "hl2ep1": return 380;
			case "hl2ep2": return 420;
			case "portal": return 400;
			case "portal2": return 620;
			case "tf2": return 440;
			case "l4d": return 500;
			case "l4d2": return 550;
			case "csgo": return 730;
			case "dods": return 300;
		}
		return 0;
	}

	/// <summary>A package's title without "(Playermodel)", "[PM]" and the like; its ident's name when empty.</summary>
	public static string Tidy( string title, string ident )
	{
		var text = (title ?? "").Trim();
		foreach ( var tag in new string[] { "(playermodel)", "[playermodel]", "(player model)", "[player model]", "(pm)", "[pm]", "- pm" } )
		{
			var at = text.ToLowerInvariant().IndexOf( tag );
			if ( at >= 0 ) text = (text.Substring( 0, at ) + text.Substring( at + tag.Length )).Trim();
		}
		if ( text != "" ) return text;
		var id = ident ?? "";
		var dot = id.IndexOf( '.' );
		return dot >= 0 ? id.Substring( dot + 1 ) : id;
	}
}
