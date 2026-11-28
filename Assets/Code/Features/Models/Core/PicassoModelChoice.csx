/// <summary>
/// A player model as the selector names it: where it comes from (<see cref="Source"/>: the default citizen, an
/// sbox.game workshop package, a mounted game's model, or a model path the game already has) and what identifies it
/// there. It is what the Body section carries to other players, so <see cref="Valid"/> is strict: package idents and
/// paths only (no URLs, no "..", no backslashes), capped lengths. Engine-free.
/// </summary>
public sealed class PicassoModelChoice
{
	public const string Default = "default";
	public const string Workshop = "workshop";
	public const string Mount = "mount";
	public const string Local = "model";

	/// <summary>The longest ident ("org.package") and path taken.</summary>
	public const int MostIdent = 64;
	public const int MostPath = 200;
	public const int MostTitle = 64;

	/// <summary><see cref="Default"/>, <see cref="Workshop"/>, <see cref="Mount"/> or <see cref="Local"/>.</summary>
	public string Source { get; set; } = Default;

	/// <summary>The workshop package ("org.name"); "" otherwise.</summary>
	public string Ident { get; set; } = "";

	/// <summary>The model's path: the package's primary model, "mount://game/…vmdl", or a game path; "" for the default.</summary>
	public string Model { get; set; } = "";

	/// <summary>What its armature makes it (<see cref="PicassoModelKind"/> by name), for the receiver's fallback and badges.</summary>
	public string Kind { get; set; } = "";

	/// <summary>Its name as shown (at most <see cref="MostTitle"/> characters).</summary>
	public string Title { get; set; } = "";

	/// <summary>The default citizen.</summary>
	public static PicassoModelChoice Original()
	{
		var choice = new PicassoModelChoice();
		choice.Source = Default;
		return choice;
	}

	/// <summary>A workshop package's model.</summary>
	public static PicassoModelChoice FromWorkshop( string ident, string model, string kind, string title )
	{
		var choice = new PicassoModelChoice();
		choice.Source = Workshop;
		choice.Ident = (ident ?? "").Trim().ToLowerInvariant();
		choice.Model = model ?? "";
		choice.Kind = kind ?? "";
		choice.Title = Clip( title );
		return choice;
	}

	/// <summary>A mounted game's model ("mount://game/…vmdl").</summary>
	public static PicassoModelChoice FromMount( string path, string kind, string title )
	{
		var choice = new PicassoModelChoice();
		choice.Source = Mount;
		choice.Model = path ?? "";
		choice.Kind = kind ?? "";
		choice.Title = Clip( title );
		return choice;
	}

	/// <summary>A model the game already has, by path (another selector's pick, a stock model).</summary>
	public static PicassoModelChoice FromModel( string path, string kind, string title )
	{
		var choice = new PicassoModelChoice();
		choice.Source = Local;
		choice.Model = path ?? "";
		choice.Kind = kind ?? "";
		choice.Title = Clip( title );
		return choice;
	}

	/// <summary>Whether it is the default citizen.</summary>
	public bool IsOriginal => Source == Default;

	/// <summary>A key naming the model whatever its source ("workshop:org.name", "mount://…", the path), for recents, favourites and caches.</summary>
	public string Key => Source == Workshop ? "workshop:" + Ident : Source == Default ? "default" : PicassoCharacterBinding.Key( Model );

	/// <summary>Whether <paramref name="other"/> names the same model.</summary>
	public bool Same( PicassoModelChoice other ) => other is not null && Key == other.Key;

	/// <summary>The mounted game a <see cref="Mount"/> path is from ("hl2"); "" for any other.</summary>
	public static string GameOf( string path )
	{
		var p = path ?? "";
		if ( !p.StartsWith( "mount://" ) ) return "";
		var end = p.IndexOf( '/', 8 );
		return end > 8 ? p.Substring( 8, end - 8 ) : "";
	}

	/// <summary>
	/// Whether <paramref name="choice"/> may be taken from another player: a known source; a package ident
	/// "org.name" of [a-z0-9_-]; a mount path "mount://game/…vmdl"; a game path "folders/name.vmdl"; nothing else
	/// (no "..", backslashes, other schemes, spaces at the ends, control characters), within the caps.
	/// </summary>
	public static bool Valid( PicassoModelChoice choice )
	{
		if ( choice is null ) return false;
		var source = choice.Source ?? "";
		var ident = choice.Ident ?? "";
		var model = choice.Model ?? "";
		if ( (choice.Kind ?? "").Length > 16 || (choice.Title ?? "").Length > MostTitle || !Printable( choice.Title ?? "" ) ) return false;
		if ( choice.Kind != "" && !KindKnown( choice.Kind ) ) return false;

		if ( source == Default ) return ident == "" && model == "";
		if ( source == Workshop ) return IsPackageIdent( ident ) && (model == "" || IsGamePath( model ));
		if ( source == Mount ) return ident == "" && IsMountPath( model );
		if ( source == Local ) return ident == "" && IsGamePath( model );
		return false;
	}

	/// <summary>"org.name": two parts of a-z, 0-9, _ and -, at most <see cref="MostIdent"/> long.</summary>
	public static bool IsPackageIdent( string ident )
	{
		var text = ident ?? "";
		if ( text.Length < 3 || text.Length > MostIdent ) return false;
		var dot = text.IndexOf( '.' );
		if ( dot <= 0 || dot == text.Length - 1 || text.IndexOf( '.', dot + 1 ) >= 0 ) return false;
		foreach ( var c in text )
			if ( c != '.' && !Word( c ) ) return false;
		return true;
	}

	/// <summary>"mount://game/folders/name.vmdl": a mount ident of a-z, 0-9, _ and -, then a game path.</summary>
	public static bool IsMountPath( string path )
	{
		var text = path ?? "";
		if ( !text.StartsWith( "mount://" ) || text.Length > MostPath ) return false;
		var game = GameOf( text );
		if ( game == "" || game.Length > 32 ) return false;
		foreach ( var c in game )
			if ( !Word( c ) ) return false;
		return IsGamePath( text.Substring( 8 + game.Length + 1 ) );
	}

	/// <summary>"folders/name.vmdl": a relative path of a-z, 0-9, _ - . and /, ending in .vmdl, no ".." and no empty folders.</summary>
	public static bool IsGamePath( string path )
	{
		var text = path ?? "";
		if ( text.Length < 6 || text.Length > MostPath || !text.ToLowerInvariant().EndsWith( ".vmdl" ) ) return false;
		if ( text.StartsWith( "/" ) || text.Contains( ".." ) || text.Contains( "//" ) ) return false;
		foreach ( var c in text )
		{
			var lower = char.ToLowerInvariant( c );
			if ( lower != '/' && lower != '.' && lower != ' ' && !Word( lower ) ) return false;
		}
		return text.Trim() == text;
	}

	static bool Word( char c ) => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';

	static bool Printable( string text )
	{
		foreach ( var c in text )
			if ( c < ' ' ) return false;
		return true;
	}

	static bool KindKnown( string kind ) => kind == "Human" || kind == "Animal" || kind == "Bird" || kind == "NotBody";

	static string Clip( string title )
	{
		var text = (title ?? "").Trim();
		var clean = "";
		foreach ( var c in text )
			if ( c >= ' ' ) clean += c;
		return clean.Length > MostTitle ? clean.Substring( 0, MostTitle ) : clean;
	}
}
