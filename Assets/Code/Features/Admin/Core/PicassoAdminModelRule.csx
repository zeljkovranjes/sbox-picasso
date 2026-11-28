/// <summary>
/// One player-model rule the host sets: a whole mounted game, one model by path, one sbox.game package, a workshop
/// organisation or a workshop tag (<see cref="Kind"/>), turned off on the server (a ban) or listed as allowed (when
/// the server only allows listed models). Keys are strict (see <see cref="Valid"/>): lower case, no URLs, no "..".
/// Engine-free.
/// </summary>
public sealed class PicassoAdminModelRule
{
	public const string Game = "game";
	public const string Model = "model";
	public const string Workshop = "workshop";
	public const string Org = "org";
	public const string Tag = "tag";

	/// <summary>The longest key (a model path) and reason taken.</summary>
	public const int MostKey = 200;
	public const int MostReason = 120;
	public const int MostTitle = 64;

	/// <summary><see cref="Game"/>, <see cref="Model"/>, <see cref="Workshop"/>, <see cref="Org"/> or <see cref="Tag"/>.</summary>
	public string Kind { get; set; } = "";

	/// <summary>Which: a mount ident ("hl2"), a model path ("mount://hl2/models/alyx.mdl.vmdl" or "models/x.vmdl"), a package ident ("org.name"), an organisation ("org") or a tag.</summary>
	public string Key { get; set; } = "";

	/// <summary>Its name as listed ("Half-Life 2", the model's or package's title); the key when there is none.</summary>
	public string Title { get; set; } = "";

	/// <summary>Why, in the host's words ("" for none): shown to the players it turns away.</summary>
	public string Reason { get; set; } = "";

	/// <summary>When it was set, in UTC ticks.</summary>
	public long Since { get; set; }

	/// <summary>The kinds in the order the admin page offers them.</summary>
	public static List<string> Kinds() => new List<string> { Game, Model, Workshop, Org, Tag };

	/// <summary>The kind's name on the admin page.</summary>
	public static string KindTitle( string kind )
	{
		switch ( kind )
		{
			case "game": return "Game";
			case "model": return "Model";
			case "workshop": return "sbox.game";
			case "org": return "Organisation";
			case "tag": return "Tag";
		}
		return "Model";
	}

	/// <summary>What the key looks like, as a hint under the field.</summary>
	public static string KeyHint( string kind )
	{
		switch ( kind )
		{
			case "game": return "A mounted game's ident, e.g. hl2";
			case "model": return "A model path, e.g. mount://hl2/models/alyx.mdl.vmdl";
			case "workshop": return "A package ident, e.g. facepunch.boxer";
			case "org": return "An organisation's ident, e.g. facepunch";
			case "tag": return "A workshop tag, e.g. anime";
		}
		return "";
	}

	/// <summary>The name to list it by: its title, else its key.</summary>
	public string Name => (Title ?? "") != "" ? Title : Key ?? "";

	/// <summary>
	/// <paramref name="key"/> as the rules keep it for <paramref name="kind"/>: trimmed and lower case; "" when it
	/// isn't a valid key of that kind.
	/// </summary>
	public static string Normal( string kind, string key )
	{
		var text = (key ?? "").Trim().ToLowerInvariant();
		return Valid( kind, text ) ? text : "";
	}

	/// <summary>
	/// Whether <paramref name="key"/> is a valid key of <paramref name="kind"/>: a word (a-z, 0-9, _ and -, at most
	/// 32) for a game, an organisation or a tag; "org.name" for a package; a mount path ("mount://game/…vmdl") or a
	/// game path ("folders/name.vmdl") for a model. No URLs, schemes other than mount://, "..", backslashes or spaces.
	/// </summary>
	public static bool Valid( string kind, string key )
	{
		var text = key ?? "";
		if ( text == "" || text.Length > MostKey ) return false;
		switch ( kind )
		{
			case "game": return IsWord( text );
			case "org": return IsWord( text );
			case "tag": return IsWord( text );
			case "workshop": return IsPackage( text );
			case "model": return IsModelPath( text );
		}
		return false;
	}

	/// <summary>A word: 1 to 32 of a-z, 0-9, _ and -.</summary>
	public static bool IsWord( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 32 ) return false;
		foreach ( var c in text )
			if ( !WordChar( c ) ) return false;
		return true;
	}

	/// <summary>"org.name": two words joined by one dot, at most 64 long.</summary>
	public static bool IsPackage( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length < 3 || text.Length > 64 ) return false;
		var dot = text.IndexOf( '.' );
		if ( dot <= 0 || dot == text.Length - 1 || text.IndexOf( '.', dot + 1 ) >= 0 ) return false;
		return IsWord( text.Substring( 0, dot ) ) && IsWord( text.Substring( dot + 1 ) );
	}

	/// <summary>"mount://game/folders/name.vmdl" or "folders/name.vmdl": lower case path characters only, ending in .vmdl.</summary>
	public static bool IsModelPath( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostKey ) return false;
		var path = text;
		if ( path.StartsWith( "mount://" ) )
		{
			var game = GameOf( path );
			if ( !IsWord( game ) ) return false;
			path = path.Substring( 8 + game.Length + 1 );
		}
		if ( path.Length < 6 || !path.EndsWith( ".vmdl" ) || path.StartsWith( "/" ) || path.Contains( ".." ) || path.Contains( "//" ) || path.Contains( "://" ) ) return false;
		foreach ( var c in path )
			if ( c != '/' && c != '.' && !WordChar( c ) ) return false;
		return true;
	}

	/// <summary>The mounted game a mount path is from ("hl2"); "" for any other path.</summary>
	public static string GameOf( string path )
	{
		var p = path ?? "";
		if ( !p.StartsWith( "mount://" ) ) return "";
		var end = p.IndexOf( '/', 8 );
		return end > 8 ? p.Substring( 8, end - 8 ) : "";
	}

	/// <summary>The organisation of a package ident ("facepunch.boxer" → "facepunch"); "" for none.</summary>
	public static string OrgOf( string ident )
	{
		var text = ident ?? "";
		var dot = text.IndexOf( '.' );
		return dot > 0 ? text.Substring( 0, dot ) : "";
	}

	/// <summary>Printable text (no control characters), trimmed and cut to <paramref name="most"/>.</summary>
	public static string Clean( string text, int most )
	{
		var clean = "";
		foreach ( var c in (text ?? "").Trim() )
			if ( c >= ' ' ) clean += c;
		return clean.Length > most ? clean.Substring( 0, most ) : clean;
	}

	static bool WordChar( char c ) => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
}
