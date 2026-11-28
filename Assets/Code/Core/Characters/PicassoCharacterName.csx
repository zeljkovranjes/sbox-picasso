/// <summary>
/// A player model's name as people read it, from its path: the file's name without folder or extension, words
/// split at underscores and dashes, the first capitalised ("models/citizen_human/citizen_human_male.vmdl" →
/// "Citizen human male"). Engine-free.
/// </summary>
public sealed class PicassoCharacterName
{
	/// <summary>The readable name of <paramref name="model"/>; "another character" when it has none.</summary>
	public static string Of( string model )
	{
		var path = (model ?? "").Trim().Replace( '\\', '/' );
		var slash = path.LastIndexOf( '/' );
		var file = slash >= 0 ? path.Substring( slash + 1 ) : path;
		var dot = file.IndexOf( '.' );
		if ( dot >= 0 ) file = file.Substring( 0, dot );

		var words = "";
		var space = false;
		foreach ( var c in file )
		{
			if ( c == '_' || c == '-' || c == ' ' )
			{
				space = words != "";
				continue;
			}
			if ( space ) words += " ";
			space = false;
			words += c;
		}
		if ( words == "" ) return "another character";
		return char.ToUpperInvariant( words[0] ) + words.Substring( 1 );
	}
}
