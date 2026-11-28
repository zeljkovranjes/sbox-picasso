/// <summary>
/// How the names a script gives (<c>Weapon.Part( "Magazine" )</c>, <c>Wear.Anchor( "beanie" )</c>) find the wearer's
/// things: a weapon's part by its name on the Weapons page (case and spaces aside; "Gasblock" finds "Gasblock high"),
/// a worn cosmetic by its title, its file, a folder it sits in ("hat", "hair") or its Dresser shelf ("head").
/// </summary>
public static class PicassoFxGearMatch
{
	/// <summary><paramref name="name"/> as it is compared: lower case, trimmed, '_' and runs of spaces as one space.</summary>
	public static string Clean( string name )
	{
		var text = (name ?? "").Trim().ToLowerInvariant();
		var clean = "";
		var space = false;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '_' || c == ' ' || c == '\t' )
			{
				space = clean != "";
				continue;
			}
			if ( space ) clean += " ";
			space = false;
			clean += c;
		}
		return clean.Length > PicassoFxCaps.GearNameMostLength ? clean.Substring( 0, PicassoFxCaps.GearNameMostLength ) : clean;
	}

	/// <summary>The index in <paramref name="parts"/> of the part <paramref name="name"/> (cleaned) names: the same name, else the first that starts with it; -1 for none.</summary>
	public static int Part( string name, List<string> parts )
	{
		var wanted = Clean( name );
		if ( wanted == "" || parts is null ) return -1;
		for ( int i = 0; i < parts.Count; i++ )
			if ( Clean( parts[i] ) == wanted ) return i;
		for ( int i = 0; i < parts.Count; i++ )
			if ( Clean( parts[i] ).StartsWith( wanted ) ) return i;
		return -1;
	}

	/// <summary>
	/// How well <paramref name="name"/> (cleaned) names a worn item with clothing <paramref name="path"/>, title and
	/// shelf: 4 its title, 3 its file, 2 a folder it is in, 1 its shelf, 0 not at all.
	/// </summary>
	public static int Cosmetic( string name, string path, string title, string shelf )
	{
		var wanted = Clean( name );
		if ( wanted == "" ) return 0;
		if ( Clean( title ) == wanted ) return 4;
		var p = (path ?? "").ToLowerInvariant();
		var slash = p.LastIndexOf( '/' );
		var file = slash >= 0 ? p.Substring( slash + 1 ) : p;
		var dot = file.IndexOf( '.' );
		if ( dot > 0 ) file = file.Substring( 0, dot );
		if ( Clean( file ) == wanted ) return 3;
		var start = 0;
		while ( slash > 0 && start < slash )
		{
			var end = p.IndexOf( '/', start );
			if ( end < 0 || end > slash ) break;
			if ( Clean( p.Substring( start, end - start ) ) == wanted ) return 2;
			start = end + 1;
		}
		return Clean( shelf ) == wanted ? 1 : 0;
	}
}
