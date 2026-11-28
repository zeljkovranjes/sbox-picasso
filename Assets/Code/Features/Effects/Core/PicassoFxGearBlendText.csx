/// <summary>
/// How a blending effect (<c>Effect.Blend( "calm", "rage", amount )</c>) carries the two saved effects it blends to
/// other players: when your worn effects are shared, each that blends gets the two scripts written after its own as
/// comment lines under <see cref="Marker"/> (<see cref="Share"/>), so every machine blends the same two scripts and none
/// looks anything up. Only the first <c>Effect.Blend</c> written with two texts counts (<see cref="Names"/>), and the
/// whole text must fit <see cref="PicassoFxCompiler.MaxSourceLength"/>; past it nothing is carried and nothing blends.
/// </summary>
public static class PicassoFxGearBlendText
{
	/// <summary>The line the carried scripts start after.</summary>
	public const string Marker = "// Blended effects, carried for other players";
	const string Header = "//@blend ";
	const string Line = "//| ";

	/// <summary>The two names of the first <c>Effect.Blend( "a", "b", ... )</c> written with texts (not in a // comment); empty when there is none.</summary>
	public static List<string> Names( string source )
	{
		var names = new List<string>();
		var text = Strip( source );
		var from = 0;
		while ( true )
		{
			var at = text.IndexOf( "Effect.Blend", from, StringComparison.Ordinal );
			if ( at < 0 ) return names;
			from = at + 12;
			if ( InComment( text, at ) ) continue;
			var i = Skip( text, from );
			if ( i >= text.Length || text[i] != '(' ) continue;
			var start = Skip( text, i + 1 );
			var a = Literal( text, start );
			if ( a is null ) continue;
			i = Skip( text, start + a.Length + 2 );
			if ( i >= text.Length || text[i] != ',' ) continue;
			var b = Literal( text, Skip( text, i + 1 ) );
			if ( b is null ) continue;
			names.Add( a );
			names.Add( b );
			return names;
		}
	}

	// A text "..." starting at i (no escapes or new lines, at most a name's length), or null
	static string Literal( string text, int i )
	{
		if ( i >= text.Length || text[i] != '"' ) return null;
		var close = text.IndexOf( '"', i + 1 );
		if ( close < 0 || close - i - 1 > PicassoFxEffect.MaxNameLength ) return null;
		var value = text.Substring( i + 1, close - i - 1 );
		return value.IndexOf( '\\' ) >= 0 || value.IndexOf( '\n' ) >= 0 ? null : value;
	}

	static int Skip( string text, int i )
	{
		while ( i < text.Length && (text[i] == ' ' || text[i] == '\t') ) i++;
		return i;
	}

	// Whether a // comment starts before at on its line
	static bool InComment( string text, int at )
	{
		var start = text.LastIndexOf( '\n', Math.Max( 0, at - 1 ) ) + 1;
		var slash = text.IndexOf( "//", start, StringComparison.Ordinal );
		return slash >= 0 && slash < at;
	}

	/// <summary><paramref name="source"/> without any carried scripts.</summary>
	public static string Strip( string source )
	{
		var text = source ?? "";
		var at = text.IndexOf( "\n" + Marker, StringComparison.Ordinal );
		return at >= 0 ? text.Substring( 0, at ) : text;
	}

	/// <summary><paramref name="host"/> with the scripts of <paramref name="nameA"/> and <paramref name="nameB"/> written after it as comments.</summary>
	public static string Expand( string host, string nameA, string sourceA, string nameB, string sourceB )
	{
		var text = new System.Text.StringBuilder();
		text.Append( Strip( host ) );
		text.Append( '\n' ).Append( Marker ).Append( '\n' );
		Block( text, nameA, sourceA );
		Block( text, nameB, sourceB );
		return text.ToString();
	}

	static void Block( System.Text.StringBuilder text, string name, string source )
	{
		text.Append( Header ).Append( name ).Append( '\n' );
		var lines = Strip( source ).Replace( "\r", "" ).Split( '\n' );
		for ( int i = 0; i < lines.Length; i++ ) text.Append( Line ).Append( lines[i] ).Append( '\n' );
	}

	/// <summary>The scripts <paramref name="source"/> carries (another player's blending effect), by name.</summary>
	public static PicassoFxGearSources Embedded( string source )
	{
		var found = new PicassoFxGearSources();
		var text = (source ?? "").Replace( "\r", "" );
		found.Length = text.Length;
		var at = text.IndexOf( "\n" + Marker + "\n", StringComparison.Ordinal );
		if ( at < 0 ) return found;
		var lines = text.Substring( at + Marker.Length + 2 ).Split( '\n' );
		string name = null;
		var body = new System.Text.StringBuilder();
		for ( int i = 0; i < lines.Length; i++ )
		{
			var line = lines[i];
			if ( line.StartsWith( Header ) )
			{
				if ( name is not null ) found.Put( name, Body( body ) );
				name = line.Substring( Header.Length );
				body.Clear();
			}
			else if ( name is not null && line.StartsWith( "//|" ) ) body.Append( line.Length > 4 ? line.Substring( 4 ) : "" ).Append( '\n' );
		}
		if ( name is not null ) found.Put( name, Body( body ) );
		return found;
	}

	// A block's lines as written (the last line's own new line dropped)
	static string Body( System.Text.StringBuilder body )
	{
		var text = body.ToString();
		return text.EndsWith( "\n" ) ? text.Substring( 0, text.Length - 1 ) : text;
	}

	/// <summary>
	/// The saved effects your effect <paramref name="source"/> blends, from your <paramref name="library"/> by name
	/// (<see cref="Names"/>); <see cref="PicassoFxGearSources.TooLong"/> when the three together wouldn't fit.
	/// </summary>
	public static PicassoFxGearSources SourcesFor( string source, PicassoEffectLibrary library )
	{
		var found = new PicassoFxGearSources();
		var names = Names( source );
		if ( names.Count < 2 || library is null ) return found;
		var a = Find( library, names[0] );
		var b = Find( library, names[1] );
		if ( a is not null ) found.Put( names[0], Strip( a ) );
		if ( b is not null ) found.Put( names[1], Strip( b ) );
		if ( a is null || b is null ) return found;
		found.Length = Expand( source, names[0], a, names[1], b ).Length;
		found.TooLong = found.Length > PicassoFxCompiler.MaxSourceLength;
		return found;
	}

	/// <summary>
	/// <paramref name="source"/> as it is shared with other players: with the two scripts it blends from your
	/// <paramref name="library"/> written after it when both are there and it all fits, else as it is (without any
	/// scripts it carried before).
	/// </summary>
	public static string Share( string source, PicassoEffectLibrary library )
	{
		var names = Names( source );
		if ( names.Count < 2 || library is null ) return Strip( source );
		var a = Find( library, names[0] );
		var b = Find( library, names[1] );
		if ( a is null || b is null ) return Strip( source );
		var text = Expand( source, names[0], a, names[1], b );
		return text.Length <= PicassoFxCompiler.MaxSourceLength ? text : Strip( source );
	}

	// The script of your saved effect called name (case and spaces aside), null for none
	static string Find( PicassoEffectLibrary library, string name )
	{
		var wanted = PicassoFxGearMatch.Clean( name );
		foreach ( var effect in library.Effects )
			if ( effect is not null && PicassoFxGearMatch.Clean( PicassoEffectLibrary.CleanName( effect.Name ) ) == wanted ) return effect.Source ?? "";
		return null;
	}
}
