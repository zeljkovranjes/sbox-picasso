/// <summary>
/// What the code editor offers at a place in a script, engine-free: completions for the word being typed (after
/// <c>Math.</c> the namespace's names, after another dot every member, else the script's own names in scope, keywords,
/// the library's names, inputs and events), the reference entry of the word at a place (hover help, F1), and the call
/// the caret is in with which argument (signature help).
/// </summary>
public sealed class PicassoFxCompleter
{
	public const int MostShown = 60;

	PicassoFxLibrary _library;
	PicassoFxDocs _docs;

	/// <summary>Where the word the last <see cref="At"/> completes starts (the list closes once the caret leaves that word; <see cref="Accept"/> reads the word afresh).</summary>
	public int WordStart { get; private set; }

	/// <summary>The argument the caret is in, from 0, as of the last <see cref="CallAt"/>.</summary>
	public int Argument { get; private set; }

	public PicassoFxCompleter( PicassoFxLibrary library, PicassoFxDocs docs )
	{
		_library = library;
		_docs = docs;
	}

	/// <summary>
	/// The completions for the word ending at <paramref name="caret"/>; none for an empty word unless
	/// <paramref name="asked"/> (Ctrl+Space), or when the word is all there is to offer.
	/// </summary>
	public List<PicassoFxCompletion> At( string source, int caret, PicassoFxOutline outline, bool asked )
	{
		var found = new List<PicassoFxCompletion>();
		source = source ?? "";
		caret = Math.Clamp( caret, 0, source.Length );
		var quote = QuoteBefore( source, caret );
		if ( quote >= 0 )
		{
			// Inside a text: the values its call's argument or its member takes, if they are known
			WordStart = quote + 1;
			var set = SetAt( source, quote );
			if ( set is null ) return found;
			var typed = source.Substring( quote + 1, caret - quote - 1 );
			var values = _docs.Values.Values( set );
			for ( int i = 0; i < values.Count; i++ )
			{
				if ( !Matches( values[i], typed ) || values[i] == typed ) continue;
				var item = new PicassoFxCompletion();
				item.Label = values[i];
				item.Insert = values[i];
				item.Detail = "\"" + values[i] + "\"";
				item.Summary = _docs.Values.DocOf( set, i );
				item.Kind = PicassoFxDoc.KindConstant;
				found.Add( item );
			}
			Sort( found, typed );
			while ( found.Count > MostShown ) found.RemoveAt( found.Count - 1 );
			return found;
		}

		WordStart = PicassoFxCodeText.WordStart( source, caret );
		var prefix = source.Substring( WordStart, caret - WordStart );
		if ( prefix.Length > 0 && prefix[0] >= '0' && prefix[0] <= '9' ) return found;

		var afterDot = WordStart > 0 && source[WordStart - 1] == '.';
		if ( afterDot )
		{
			var ownerStart = PicassoFxCodeText.WordStart( source, WordStart - 1 );
			var owner = source.Substring( ownerStart, WordStart - 1 - ownerStart );
			var entries = _library.Namespaces.Contains( owner ) ? _docs.In( owner ) : _docs.Members();
			foreach ( var entry in entries ) Offer( found, entry.Name, entry, prefix );
		}
		else
		{
			if ( prefix.Length == 0 && !asked ) return found;
			foreach ( var i in outline.SeenFrom( caret ) )
			{
				var own = new PicassoFxCompletion();
				own.Label = outline.Names[i];
				own.Insert = outline.Names[i];
				own.Detail = outline.Details[i];
				own.Summary = outline.Describe( i );
				own.Kind = -1;
				if ( Matches( own.Label, prefix ) && own.Label != prefix ) found.Add( own );
			}

			foreach ( var entry in _docs.Entries )
			{
				if ( entry.Kind == PicassoFxDoc.KindGuide || entry.Key.StartsWith( "." ) || entry.Key.IndexOf( '.' ) > 0 ) continue;
				// The operators' and comments' pages aren't words to type
				if ( entry.Kind == PicassoFxDoc.KindKeyword && !PicassoFxCompiler.IsKeyword( entry.Key ) ) continue;
				if ( entry.Key.Length == 0 || !PicassoFxCodeText.IsWordCharacter( entry.Key[0] ) ) continue;
				Offer( found, entry.Key, entry, prefix );
			}
		}

		Sort( found, prefix );
		if ( !asked && found.Count == 1 && found[0].Insert == prefix ) found.Clear();
		while ( found.Count > MostShown ) found.RemoveAt( found.Count - 1 );
		return found;
	}

	/// <summary>
	/// What accepting <paramref name="item"/> does to <paramref name="source"/> as it is now, the caret at
	/// <paramref name="caret"/>: the whole word round the caret is replaced, letters typed since the list was made
	/// included (a key can come in ahead of the editor seeing the letter before it); an event at the start of a line
	/// comes as the whole function (its body <paramref name="indentUnit"/> in), a function with its brackets.
	/// </summary>
	public PicassoFxCompletionEdit Accept( string source, int caret, PicassoFxCompletion item, string indentUnit )
	{
		source = source ?? "";
		caret = Math.Clamp( caret, 0, source.Length );
		var edit = new PicassoFxCompletionEdit();
		var quote = QuoteBefore( source, caret );
		if ( quote >= 0 )
		{
			// A text's value: everything between the quotes is replaced, and the caret goes past the closing one
			var close = caret;
			while ( close < source.Length && source[close] != '"' && source[close] != '\n' ) close++;
			edit.Start = quote + 1;
			edit.End = close;
			edit.Text = item.Insert;
			edit.Caret = quote + 1 + item.Insert.Length + (close < source.Length && source[close] == '"' ? 1 : 0);
			return edit;
		}

		var start = PicassoFxCodeText.WordStart( source, caret );
		var end = PicassoFxCodeText.WordEnd( source, caret );
		edit.Start = start;
		edit.End = end;
		var lineStart = PicassoFxCodeText.LineStart( source, start );
		var atLineStart = source.Substring( lineStart, start - lineStart ).Trim().Length == 0;
		var entry = item.Key == "" ? null : _docs.Find( item.Key );

		if ( entry is not null && entry.Kind == PicassoFxDoc.KindEvent && atLineStart )
		{
			var indent = PicassoFxCodeText.Indentation( source, start );
			var header = entry.Signature.Substring( 0, entry.Signature.Length - 4 );
			edit.Text = header + "\n" + indent + "{\n" + indent + indentUnit + "\n" + indent + "}";
			edit.Caret = start + header.Length + 1 + indent.Length + 2 + indent.Length + indentUnit.Length;
			return edit;
		}

		// A function comes with its brackets, the caret between them (or after, when it takes nothing)
		var calls = entry is not null && (entry.Kind == PicassoFxDoc.KindFunction || entry.Kind == PicassoFxDoc.KindMethod) && entry.Signature.IndexOf( '(' ) >= 0;
		var already = end < source.Length && source[end] == '(';
		if ( calls && !already )
		{
			var none = entry.Signature.IndexOf( "()" ) >= 0;
			edit.Text = item.Insert + (none ? "()" : "(  )");
			edit.Caret = start + item.Insert.Length + 2;
			return edit;
		}

		edit.Text = item.Insert;
		edit.Caret = start + item.Insert.Length;
		return edit;
	}

	/// <summary>Where the text the caret is in starts (its opening quote), or -1 outside a text (a line's quotes counted, escapes skipped).</summary>
	public static int QuoteBefore( string source, int caret )
	{
		var open = -1;
		var lineStart = PicassoFxCodeText.LineStart( source, caret );
		for ( int i = lineStart; i < caret && i < source.Length; i++ )
		{
			var c = source[i];
			if ( open < 0 && c == '/' && i + 1 < caret && source[i + 1] == '/' ) return -1;
			if ( c == '\\' && open >= 0 )
			{
				i++;
				continue;
			}
			if ( c == '"' ) open = open < 0 ? i : -1;
		}
		return open;
	}

	/// <summary>The value set the text opening at <paramref name="quote"/> takes: its call's argument's (<c>Decal( "</c>), or its member's (<c>x.Model = "</c>, <c>x.Surface == "</c>); null when unknown.</summary>
	public string SetAt( string source, int quote )
	{
		var i = quote - 1;
		while ( i >= 0 && source[i] == ' ' ) i--;
		if ( i < 0 ) return null;
		if ( source[i] == '(' || source[i] == ',' )
		{
			var call = CallAt( source, quote );
			return call is null ? null : _docs.Values.SetFor( call.Key, Argument );
		}
		if ( source[i] != '=' ) return null;
		i--;
		if ( i >= 0 && (source[i] == '=' || source[i] == '!') ) i--;
		while ( i >= 0 && source[i] == ' ' ) i--;
		if ( i < 0 || !PicassoFxCodeText.IsWordCharacter( source[i] ) ) return null;
		var key = KeyAt( source, i );
		return key == "" ? null : _docs.Values.SetFor( key.StartsWith( "." ) || key.IndexOf( '.' ) < 0 ? key : key.Substring( key.LastIndexOf( '.' ) ), -1 );
	}

	void Offer( List<PicassoFxCompletion> found, string label, PicassoFxDoc entry, string prefix )
	{
		if ( !Matches( label, prefix ) ) return;
		var item = new PicassoFxCompletion();
		item.Label = label;
		item.Insert = label;
		item.Detail = entry.Signature;
		item.Summary = entry.Summary;
		item.Kind = entry.Kind;
		item.Key = entry.Key;
		found.Add( item );
	}

	static bool Matches( string label, string prefix ) => prefix.Length == 0 || label.ToLowerInvariant().IndexOf( prefix.ToLowerInvariant() ) >= 0;

	// Those starting with the word first, then those containing it; each alphabetical (an insertion sort: short lists)
	static void Sort( List<PicassoFxCompletion> found, string prefix )
	{
		var lower = prefix.ToLowerInvariant();
		for ( int i = 1; i < found.Count; i++ )
		{
			var item = found[i];
			var j = i - 1;
			while ( j >= 0 && Before( item, found[j], lower ) )
			{
				found[j + 1] = found[j];
				j--;
			}

			found[j + 1] = item;
		}
	}

	static bool Before( PicassoFxCompletion a, PicassoFxCompletion b, string lower )
	{
		var aStarts = a.Label.ToLowerInvariant().StartsWith( lower );
		var bStarts = b.Label.ToLowerInvariant().StartsWith( lower );
		if ( aStarts != bStarts ) return aStarts;
		return string.CompareOrdinal( a.Label.ToLowerInvariant(), b.Label.ToLowerInvariant() ) < 0;
	}

	/// <summary>The reference entry for the word at <paramref name="at"/> (<c>Math.Sin</c>, <c>.Size</c>, <c>t</c>, <c>if</c>), or null.</summary>
	public PicassoFxDoc DocAt( string source, int at )
	{
		var key = KeyAt( source, at );
		return key == "" ? null : _docs.Find( key );
	}

	/// <summary>The reference key of the word at <paramref name="at"/>: <c>Math.Sin</c>, <c>.Size</c> after another dot, else the word; "" for none.</summary>
	public string KeyAt( string source, int at )
	{
		source = source ?? "";
		if ( at < 0 || at > source.Length ) return "";
		var start = PicassoFxCodeText.WordStart( source, at );
		var end = PicassoFxCodeText.WordEnd( source, at );
		if ( end <= start )
		{
			// The operators and => have entries of their own
			if ( at + 1 < source.Length && source[at] == '=' && source[at + 1] == '>' ) return "=>";
			if ( at > 0 && at < source.Length && source[at - 1] == '=' && source[at] == '>' ) return "=>";
			return "";
		}

		var word = source.Substring( start, end - start );
		if ( start > 0 && source[start - 1] == '.' )
		{
			var ownerStart = PicassoFxCodeText.WordStart( source, start - 1 );
			var owner = source.Substring( ownerStart, start - 1 - ownerStart );
			if ( _library.Namespaces.Contains( owner ) ) return owner + "." + word;
			return "." + word;
		}

		return word;
	}

	/// <summary>
	/// The reference entry of the library call the caret is inside (<c>Math.Clamp( x, |</c>), with <see cref="Argument"/>
	/// the argument it is in; null outside one.
	/// </summary>
	public PicassoFxDoc CallAt( string source, int caret )
	{
		source = source ?? "";
		var depth = 0;
		var commas = 0;
		var lineStart = PicassoFxCodeText.LineStart( source, caret );
		for ( int i = Math.Min( caret, source.Length ) - 1; i >= lineStart; i-- )
		{
			var c = source[i];
			if ( c == ')' || c == ']' ) depth++;
			else if ( c == '[' ) depth--;
			else if ( c == ',' && depth == 0 ) commas++;
			else if ( c == '(' )
			{
				if ( depth > 0 )
				{
					depth--;
					continue;
				}

				var end = i;
				while ( end > 0 && source[end - 1] == ' ' ) end--;
				if ( end == 0 || !PicassoFxCodeText.IsWordCharacter( source[end - 1] ) ) return null;
				Argument = commas;
				var entry = DocAt( source, end - 1 );
				// A method of an input (Weapon.Part, Effect.Blend) has its own entry under its owner's name
				if ( entry is null || entry.Signature.IndexOf( '(' ) < 0 ) entry = OwnedAt( source, end - 1 );
				return entry is not null && entry.Signature.IndexOf( '(' ) >= 0 ? entry : null;
			}
		}

		return null;
	}

	// The entry "Owner.word" for the word at at that follows "Owner.", or null
	PicassoFxDoc OwnedAt( string source, int at )
	{
		var start = PicassoFxCodeText.WordStart( source, at );
		if ( start < 2 || source[start - 1] != '.' ) return null;
		var ownerStart = PicassoFxCodeText.WordStart( source, start - 1 );
		var owner = source.Substring( ownerStart, start - 1 - ownerStart );
		var end = PicassoFxCodeText.WordEnd( source, at );
		return owner == "" ? null : _docs.Find( owner + "." + source.Substring( start, end - start ) );
	}
}
