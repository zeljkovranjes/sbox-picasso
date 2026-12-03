/// <summary>
/// Co-editing's fixed rules, engine-free: the sections that can be shared, how large one edit may be, part names and
/// player names made safe, and how near an invited player must stand (they edit you in their own studio view).
/// </summary>
public static class PicassoCoEditRules
{
	public const int MostPayload = 64000;
	public const int MostKind = 24;
	public const int MostPart = 48;
	public const int MostLocks = 16;
	public const int MostSessions = 64;
	/// <summary>How near (inches) an invited player must be when invited and when they accept.</summary>
	public const float Reach = 1000f;

	public static bool IsFeature( string feature ) => feature == "paint" || feature == "dresser" || feature == "customize";

	/// <summary>The section's words in an invite ("paint", "dress", "customise").</summary>
	public static string Verb( string feature )
	{
		if ( feature == "paint" ) return "paint";
		if ( feature == "dresser" ) return "dress";
		return "customise";
	}

	public static string CleanName( string name ) => PicassoSceneRules.CleanName( name );

	/// <summary>A part's name: letters, digits, spaces, _ - . / and #, at most <see cref="MostPart"/>; "" for none or bad.</summary>
	public static string CleanPart( string part )
	{
		if ( string.IsNullOrEmpty( part ) || part.Length > MostPart ) return "";
		for ( int i = 0; i < part.Length; i++ )
		{
			var c = part[i];
			if ( !(char.IsLetterOrDigit( c ) && c < 128) && c != ' ' && c != '_' && c != '-' && c != '.' && c != '/' && c != '#' ) return "";
		}
		return part;
	}

	/// <summary>An edit's kind: lower-case letters and dots, at most <see cref="MostKind"/>.</summary>
	public static bool SafeKind( string kind )
	{
		if ( string.IsNullOrEmpty( kind ) || kind.Length > MostKind ) return false;
		for ( int i = 0; i < kind.Length; i++ )
		{
			var c = kind[i];
			if ( !(c >= 'a' && c <= 'z') && c != '.' ) return false;
		}
		return true;
	}
}
