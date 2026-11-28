/// <summary>
/// Colours a script for the code editor: what each character of it is (a keyword, a number, a text, a comment, a
/// library or script function, a type, a variable, a member, a constant or choice, an input), from a tolerant read of
/// it, so half-typed code colours too. Classes are small ints the editor turns into colours.
/// </summary>
public sealed class PicassoFxHighlighter
{
	public const int Plain = 0;
	public const int Keyword = 1;
	public const int Control = 2;
	public const int Number = 3;
	public const int Text = 4;
	public const int Comment = 5;
	public const int Function = 6;
	public const int Type = 7;
	public const int Variable = 8;
	public const int Member = 9;
	public const int Constant = 10;
	public const int Input = 11;
	public const int Symbol = 12;
	public const int Classes = 13;

	PicassoFxLibrary _library;

	public PicassoFxHighlighter( PicassoFxLibrary library )
	{
		_library = library;
	}

	/// <summary>
	/// The same classes as runs (each token and comment once, in order; the rest plain): what the code editor uses, so
	/// colouring a long text costs a step a token, not a character.
	/// </summary>
	public PicassoCodeColourRuns Runs( string source, PicassoFxLexer lexer )
	{
		var runs = new PicassoCodeColourRuns();
		var length = (source ?? "").Length;
		var tokens = lexer.Tokens;
		var starts = lexer.CommentStarts;
		var lengths = lexer.CommentLengths;
		var c = 0;
		for ( int i = 0; i < tokens.Count; i++ )
		{
			var token = tokens[i];
			if ( token.Kind == PicassoFxToken.End ) break;
			while ( c < starts.Count && starts[c] < token.Offset )
			{
				runs.Add( starts[c], Math.Min( length, starts[c] + lengths[c] ), Comment );
				c++;
			}
			runs.Add( token.Offset, Math.Min( length, token.Offset + token.Length ), ClassOf( tokens, i ) );
		}

		for ( ; c < starts.Count; c++ ) runs.Add( starts[c], Math.Min( length, starts[c] + lengths[c] ), Comment );
		return runs;
	}

	/// <summary>The class of each character of <paramref name="source"/>, read by <paramref name="lexer"/> (tolerant, with its comments).</summary>
	public int[] Classify( string source, PicassoFxLexer lexer )
	{
		var length = (source ?? "").Length;
		var classes = new int[length];
		var tokens = lexer.Tokens;
		for ( int i = 0; i < tokens.Count; i++ )
		{
			var token = tokens[i];
			if ( token.Kind == PicassoFxToken.End ) break;
			Fill( classes, token.Offset, token.Length, ClassOf( tokens, i ) );
		}

		for ( int i = 0; i < lexer.CommentStarts.Count; i++ ) Fill( classes, lexer.CommentStarts[i], lexer.CommentLengths[i], Comment );
		return classes;
	}

	static void Fill( int[] classes, int start, int count, int value )
	{
		var end = Math.Min( classes.Length, start + count );
		for ( int i = Math.Max( 0, start ); i < end; i++ ) classes[i] = value;
	}

	int ClassOf( List<PicassoFxToken> tokens, int i )
	{
		// Typed: a switch needs a statically known value, and a list item's isn't
		PicassoFxToken token = tokens[i];
		int kind = token.Kind;
		switch ( kind )
		{
			case PicassoFxToken.Number: return Number;
			case PicassoFxToken.Text: return Text;
			case PicassoFxToken.Symbol: return Symbol;
		}

		string name = token.Value;
		switch ( name )
		{
			case "if": case "else": case "for": case "foreach": case "in": case "while": case "break": case "continue": case "return":
				return Control;
		}

		if ( PicassoFxCompiler.IsKeyword( name ) ) return Keyword;

		var next = i + 1 < tokens.Count ? tokens[i + 1] : null;
		var calls = next is not null && next.Kind == PicassoFxToken.Symbol && next.Value == "(";
		var afterDot = i > 0 && tokens[i - 1].Kind == PicassoFxToken.Symbol && tokens[i - 1].Value == ".";
		if ( afterDot )
		{
			var space = i > 1 && tokens[i - 2].Kind == PicassoFxToken.Name ? tokens[i - 2].Value : "";
			if ( _library.Namespaces.Contains( space ) )
			{
				var full = space + "." + name;
				// A stock shape (Shapes.Heart) reads as a constant unless called; every other library function as a function
				var id = _library.Functions.ContainsKey( full ) ? _library.Functions[full] : -1;
				var stock = id >= PicassoFxLibrary.StockShape && id < PicassoFxLibrary.StockShape + _library.StockNames.Count;
				if ( id >= 0 && (calls || !stock) ) return Function;
				return Constant;
			}

			return calls ? Function : Member;
		}

		var declares = next is not null && next.Kind == PicassoFxToken.Name && !PicassoFxCompiler.IsKeyword( next.Value );
		if ( declares && PicassoFxCompiler.IsTypeName( name ) ) return Type;
		if ( _library.Namespaces.Contains( name ) && next is not null && next.Is( "." ) ) return Type;
		if ( _library.Functions.ContainsKey( name ) ) return calls ? Function : Type;
		if ( _library.Inputs.ContainsKey( name ) ) return Input;
		if ( calls || _library.Events.ContainsKey( name ) ) return Function;
		return Variable;
	}
}
