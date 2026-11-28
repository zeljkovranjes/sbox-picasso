/// <summary>
/// Whether something made for one player model (a character's look, body paint, an outfit's look and paint, a
/// workshop outfit) belongs on the model worn now. Model paths are compared as keys: any case, either slash, no
/// leading slash, the compiled "_c" suffix dropped. Something made for no model ("") belongs on any. Engine-free.
/// </summary>
public sealed class PicassoCharacterBinding
{
	/// <summary>The words shown where a character-bound thing can't be worn on this model.</summary>
	public static string Refusal( string madeFor ) => "Made for " + PicassoCharacterName.Of( madeFor ) + ": switch to it to wear this";

	/// <summary><paramref name="model"/> as a key: lower case, forward slashes, no leading slash, no "_c" suffix.</summary>
	public static string Key( string model )
	{
		var key = (model ?? "").Trim().Replace( '\\', '/' ).ToLowerInvariant();
		while ( key.StartsWith( "/" ) ) key = key.Substring( 1 );
		if ( key.EndsWith( ".vmdl_c" ) ) key = key.Substring( 0, key.Length - 2 );
		return key;
	}

	/// <summary>Whether <paramref name="a"/> and <paramref name="b"/> are the same model.</summary>
	public static bool Same( string a, string b ) => Key( a ) == Key( b );

	/// <summary>Whether something made for <paramref name="madeFor"/> ("" for any) belongs on <paramref name="current"/>.</summary>
	public static bool Fits( string madeFor, string current ) => Key( madeFor ) == "" || Same( madeFor, current );

	/// <summary>"" when it fits, else <see cref="Refusal"/>.</summary>
	public static string Why( string madeFor, string current ) => Fits( madeFor, current ) ? "" : Refusal( madeFor );
}
