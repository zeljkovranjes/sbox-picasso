/// <summary>
/// Readable names for an item's parts: from its meshes' and materials' names ("m4a1_carryhandle_lod0" on w_m4a1 →
/// "Carryhandle"), or, for an item made of one piece, from where a part sits on it ("Front", "Back top", "Grip").
/// </summary>
public sealed class PicassoItemPartNames
{
	/// <summary>The name of the item's largest piece.</summary>
	public const string Body = "Body";

	/// <summary>
	/// A mesh's or material's <paramref name="name"/>, without the words it shares with the model's file name
	/// (<paramref name="modelFile"/>), level-of-detail and side marks; "" when nothing is left.
	/// </summary>
	public string FromAsset( string name, string modelFile )
	{
		var own = Words( modelFile );
		var kept = new List<string>();
		foreach ( var word in Words( name ) )
		{
			if ( own.Contains( word ) || word.Length == 1 || word == "unnamed" || word == "mat" || word == "material" ) continue;
			if ( word.StartsWith( "lod" ) && IsNumber( word.Substring( 3 ) ) ) continue;
			if ( IsNumber( word ) && kept.Count == 0 ) continue;
			kept.Add( word );
		}
		if ( kept.Count == 0 ) return "";

		var joined = string.Join( " ", kept );
		return char.ToUpperInvariant( joined[0] ) + joined.Substring( 1 );
	}

	/// <summary>
	/// A name for a part from where its middle sits in the item's bounds, each 0 to 1: <paramref name="along"/> back to
	/// front, <paramref name="up"/> bottom to top.
	/// </summary>
	public string ByPlace( float along, float up )
	{
		var length = along > 0.66f ? "Front" : along < 0.33f ? "Back" : "";
		var height = up > 0.7f ? "top" : up < 0.3f ? "under" : "";
		if ( height == "under" && along < 0.66f ) return "Grip";
		if ( length == "" ) return height == "" ? "Core" : char.ToUpperInvariant( height[0] ) + height.Substring( 1 );
		return height == "" ? length : length + " " + height;
	}

	/// <summary><paramref name="name"/>, numbered ("Front 2") when <paramref name="taken"/> has it already.</summary>
	public string Unique( string name, List<string> taken )
	{
		if ( !taken.Contains( name ) ) return name;
		var n = 2;
		while ( taken.Contains( name + " " + n ) ) n++;
		return name + " " + n;
	}

	// Lower-case words of a path or name: split at separators, the folder and extension dropped
	static List<string> Words( string text )
	{
		var words = new List<string>();
		var t = (text ?? "").ToLowerInvariant();
		var slash = t.LastIndexOf( '/' );
		if ( slash >= 0 ) t = t.Substring( slash + 1 );
		var dot = t.LastIndexOf( '.' );
		if ( dot > 0 ) t = t.Substring( 0, dot );

		var word = "";
		for ( int i = 0; i < t.Length; i++ )
		{
			var c = t[i];
			if ( char.IsLetterOrDigit( c ) )
			{
				word += c;
				continue;
			}
			if ( word != "" ) words.Add( word );
			word = "";
		}
		if ( word != "" ) words.Add( word );
		return words;
	}

	static bool IsNumber( string text )
	{
		if ( text == "" ) return false;
		for ( int i = 0; i < text.Length; i++ )
			if ( !char.IsDigit( text[i] ) ) return false;
		return true;
	}
}
