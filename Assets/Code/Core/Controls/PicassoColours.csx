/// <summary>
/// Colour text both ways, and the colours the picker offers: the palette (the logo's and a studio set) and your
/// recent picks, kept in <c>picasso/colours.json</c> (FileSystem.Data).
/// Colours travel between controls as "#RRGGBB" text: script delegates can't carry an engine <c>Color</c>.
/// </summary>
public static class PicassoColours
{
	const string RecentFile = "picasso/colours.json";
	const int MostRecent = 8;

	/// <summary>Reads "#rgb", "#rrggbb", "#rrggbbaa", "rgb( … )" or a colour name; null when it isn't one.</summary>
	public static Color? Parse( string text )
	{
		if ( text is null ) return null;
		var trimmed = text.Trim();
		if ( trimmed == "" ) return null;

		// A bare hex number is a colour too
		if ( trimmed[0] != '#' && (trimmed.Length == 3 || trimmed.Length == 6) && IsHex( trimmed ) ) trimmed = "#" + trimmed;
		try
		{
			return Color.Parse( trimmed );
		}
		catch ( System.Exception )
		{
			return null;
		}
	}

	static bool IsHex( string text )
	{
		foreach ( var c in text )
		{
			var digit = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
			if ( !digit ) return false;
		}
		return true;
	}

	/// <summary>"#RRGGBB".</summary>
	public static string Hex( Color colour )
	{
		return "#" + Byte( colour.r ) + Byte( colour.g ) + Byte( colour.b );
	}

	static string Byte( float channel ) => ((int)MathF.Round( channel.Clamp( 0f, 1f ) * 255f )).ToString( "X2" );

	/// <summary>The palette: the logo's colours first, then a studio set from black to white.</summary>
	public static List<string> Palette()
	{
		return new List<string>
		{
			"#FAB103", "#E11103", "#295FC4", "#F8EBD4", "#EEDAB6", "#0A0706",
			"#FFFFFF", "#C9C9C9", "#7A7A7A", "#2B2B2B", "#5EC962", "#21918C",
			"#7FA6EE", "#8E44AD", "#FF7AB6", "#FF8A1F", "#8B5A2B", "#D4B48C"
		};
	}

	/// <summary>Your last picks, newest first.</summary>
	public static List<string> Recent()
	{
		try
		{
			if ( !FileSystem.Data.FileExists( RecentFile ) ) return new List<string>();
			var list = Json.Deserialize<List<string>>( FileSystem.Data.ReadAllText( RecentFile ) );
			return list ?? new List<string>();
		}
		catch ( System.Exception )
		{
			return new List<string>();
		}
	}

	/// <summary>Puts a pick at the front of the recent colours.</summary>
	public static void Remember( string hex )
	{
		if ( Parse( hex ) is null ) return;
		var list = Recent();
		var upper = hex.ToUpperInvariant();
		list.Remove( upper );
		list.Insert( 0, upper );
		while ( list.Count > MostRecent ) list.RemoveAt( list.Count - 1 );
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( RecentFile, Json.Serialize( list ) );
	}
}
