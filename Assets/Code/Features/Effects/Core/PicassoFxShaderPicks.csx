/// <summary>
/// The Effects page's shader picker, read from and written into a script (the code is the truth, so a picked shader
/// saves, travels and publishes with the effect, and old effects without one are Default). <see cref="Read"/> finds the
/// sprite and trail layers made at the script's top (<c>var sparks = Sprite();</c>) and the shader each is given by one
/// plain top-level line (<c>sparks.Shader = Shader.Sparks;</c> or a name in quotes). <see cref="Write"/> puts that line
/// under the layer's declaration, rewrites it, or takes it out for Default. Engine-free.
/// </summary>
public sealed class PicassoFxShaderPicks
{
	/// <summary>Every sprite and trail layer declared at the top of <paramref name="source"/>, in order, with its shader.</summary>
	public static List<PicassoFxShaderPick> Read( string source )
	{
		var picks = new List<PicassoFxShaderPick>();
		var t = Tokens( source );
		var depth = 0;
		for ( int i = 0; i < t.Count; i++ )
		{
			var k = t[i];
			if ( k.Kind == PicassoFxToken.Symbol )
			{
				if ( k.Value == "{" ) depth++;
				else if ( k.Value == "}" ) depth = Math.Max( 0, depth - 1 );
				continue;
			}

			if ( depth == 0 && Declares( t, i ) && Find( picks, k.Value ) is null ) picks.Add( new PicassoFxShaderPick { Layer = k.Value, Kind = t[i + 2].Value } );
		}

		var seen = new List<string>();
		depth = 0;
		for ( int i = 0; i < t.Count; i++ )
		{
			var k = t[i];
			if ( k.Kind == PicassoFxToken.Symbol )
			{
				if ( k.Value == "{" ) depth++;
				else if ( k.Value == "}" ) depth = Math.Max( 0, depth - 1 );
				continue;
			}

			if ( !Assigns( t, i ) ) continue;
			var pick = Find( picks, k.Value );
			if ( pick is null ) continue;
			if ( seen.Contains( pick.Layer ) || depth > 0 ) pick.SetInCode = true;
			seen.Add( pick.Layer );
			var value = ValueOf( t, i + 4 );
			if ( value < 0 )
			{
				pick.SetInCode = true;
				pick.Shader = PicassoFxShaders.Default;
			}
			else pick.Shader = value;
		}

		return picks;
	}

	/// <summary>
	/// <paramref name="source"/> with layer <paramref name="layer"/> given <paramref name="shader"/>: its plain line
	/// rewritten, put under its declaration, or taken out for Default. Unchanged when the layer isn't declared at the
	/// top or its shader is set in the code some other way (<see cref="PicassoFxShaderPick.SetInCode"/>).
	/// </summary>
	public static string Write( string source, string layer, int shader )
	{
		source = source ?? "";
		var pick = Find( Read( source ), layer );
		if ( pick is null || pick.SetInCode ) return source;

		var t = Tokens( source );
		var line = $"{layer}.Shader = Shader.{PicassoFxShaders.Name( shader )};";
		var depth = 0;
		var declarationEnd = -1;
		for ( int i = 0; i < t.Count; i++ )
		{
			var k = t[i];
			if ( k.Kind == PicassoFxToken.Symbol )
			{
				if ( k.Value == "{" ) depth++;
				else if ( k.Value == "}" ) depth = Math.Max( 0, depth - 1 );
				continue;
			}

			if ( depth > 0 || k.Value != layer ) continue;
			if ( declarationEnd < 0 && Declares( t, i ) && i + 5 < t.Count && t[i + 5].Is( ";" ) ) declarationEnd = t[i + 5].Offset + 1;
			if ( !Assigns( t, i ) ) continue;

			// The plain line there: rewrite it, or take it out (with its line when it stands alone)
			var end = StatementEnd( t, i + 4 );
			if ( end < 0 ) return source;
			var from = k.Offset;
			var to = t[end].Offset + 1;
			if ( shader != PicassoFxShaders.Default ) return source.Substring( 0, from ) + line + source.Substring( to );
			var lineStart = source.LastIndexOf( '\n', Math.Max( from - 1, 0 ) ) + 1;
			if ( from == 0 ) lineStart = 0;
			var lineEnd = source.IndexOf( '\n', to );
			var before = source.Substring( lineStart, from - lineStart );
			var after = lineEnd < 0 ? source.Substring( to ) : source.Substring( to, lineEnd - to );
			if ( before.Trim() == "" && after.Trim() == "" )
			{
				from = lineStart;
				to = lineEnd < 0 ? source.Length : lineEnd + 1;
				if ( lineEnd < 0 && from > 0 ) from--;
			}
			return source.Substring( 0, from ) + source.Substring( to );
		}

		if ( shader == PicassoFxShaders.Default || declarationEnd < 0 ) return source;
		var start = source.LastIndexOf( '\n', Math.Max( declarationEnd - 1, 0 ) ) + 1;
		var indent = "";
		while ( start + indent.Length < source.Length && (source[start + indent.Length] == '\t' || source[start + indent.Length] == ' ') ) indent += source[start + indent.Length];
		return source.Substring( 0, declarationEnd ) + "\n" + indent + line + source.Substring( declarationEnd );
	}

	static List<PicassoFxToken> Tokens( string source )
	{
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( source ?? "" );
		return lexer.Tokens;
	}

	static PicassoFxShaderPick Find( List<PicassoFxShaderPick> picks, string layer )
	{
		foreach ( var pick in picks ) if ( pick.Layer == layer ) return pick;
		return null;
	}

	// var name = Sprite(); (or a typed declaration, Layer name = Trail();)
	static bool Declares( List<PicassoFxToken> t, int i )
	{
		if ( i < 1 || i + 4 >= t.Count || t[i].Kind != PicassoFxToken.Name ) return false;
		if ( !t[i - 1].Is( "var" ) && !t[i - 1].Is( "Layer" ) ) return false;
		return t[i + 1].Is( "=" ) && (t[i + 2].Is( "Sprite" ) || t[i + 2].Is( "Trail" )) && t[i + 3].Is( "(" ) && t[i + 4].Is( ")" );
	}

	// name.Shader = ...
	static bool Assigns( List<PicassoFxToken> t, int i )
	{
		if ( i + 4 >= t.Count || t[i].Kind != PicassoFxToken.Name ) return false;
		if ( i > 0 && t[i - 1].Is( "." ) ) return false;
		return t[i + 1].Is( "." ) && t[i + 2].Is( "Shader" ) && t[i + 3].Is( "=" );
	}

	// The shader a plain value names (Shader.X; or "name";), -1 for anything else
	static int ValueOf( List<PicassoFxToken> t, int at )
	{
		if ( at + 3 < t.Count && t[at].Is( "Shader" ) && t[at + 1].Is( "." ) && t[at + 2].Kind == PicassoFxToken.Name && t[at + 3].Is( ";" ) )
		{
			for ( int id = 0; id < PicassoFxShaders.Count; id++ )
			{
				if ( PicassoFxShaders.Name( id ) == t[at + 2].Value ) return id;
			}
			return -1;
		}

		if ( at + 1 < t.Count && t[at].Kind == PicassoFxToken.Text && t[at + 1].Is( ";" ) )
		{
			var id = PicassoFxShaders.Find( t[at].Value );
			return id < 0 ? PicassoFxShaders.Default : id;
		}

		return -1;
	}

	// The ";" ending a plain value at at, or -1
	static int StatementEnd( List<PicassoFxToken> t, int at )
	{
		if ( at + 3 < t.Count && t[at].Is( "Shader" ) && t[at + 3].Is( ";" ) ) return at + 3;
		if ( at + 1 < t.Count && t[at].Kind == PicassoFxToken.Text && t[at + 1].Is( ";" ) ) return at + 1;
		return -1;
	}
}
