/// <summary>
/// The workshop's search language: free words and filters <c>key:value</c> (a value with spaces in quotes, or with
/// underscores), all of them to match. Keys: <c>author kind character weapon cosmetic effect part finish code votes
/// within</c> (also <c>char</c>/<c>model</c>, <c>item</c>, <c>published</c>). Special values: <c>character:this</c>,
/// <c>weapon:held</c>, <c>cosmetic:worn</c>, <c>code:yes|no</c>, <c>votes:N</c>, <c>within:day|week|month|all</c>,
/// <c>kind:style</c> for outfits. Reads a search into tokens and a <see cref="PicassoShareQuery"/>, takes a token
/// back out, and suggests completions for the token being typed. Engine-free.
/// </summary>
public sealed class PicassoShareSearch
{
	const int MostSuggestions = 8;

	string[] _keys = new string[] { "author", "kind", "character", "weapon", "cosmetic", "effect", "part", "finish", "code", "votes", "within" };

	/// <summary>The keys a search knows.</summary>
	public string[] Keys => _keys;

	/// <summary>The pieces of <paramref name="text"/>, in order.</summary>
	public List<PicassoShareToken> Tokens( string text )
	{
		var tokens = new List<PicassoShareToken>();
		var at = 0;
		var length = (text ?? "").Length;
		while ( at < length )
		{
			if ( text[at] == ' ' )
			{
				at++;
				continue;
			}

			var start = at;
			var quoted = false;
			while ( at < length && (quoted || text[at] != ' ') )
			{
				if ( text[at] == '"' ) quoted = !quoted;
				at++;
			}
			tokens.Add( Read( text.Substring( start, at - start ), start ) );
		}
		return tokens;
	}

	PicassoShareToken Read( string piece, int start )
	{
		var token = new PicassoShareToken();
		token.Start = start;
		token.Length = piece.Length;
		token.Value = piece.Replace( "\"", "" );

		var colon = piece.IndexOf( ':' );
		if ( colon <= 0 ) return token;
		var key = KeyOf( piece.Substring( 0, colon ) );
		if ( key == "" ) return token;

		token.Key = key;
		token.Value = piece.Substring( colon + 1 ).Replace( "\"", "" );
		return token;
	}

	/// <summary>The key <paramref name="name"/> stands for (aliases included), lower case; "" for none.</summary>
	public string KeyOf( string name )
	{
		var key = name.ToLowerInvariant();
		if ( key == "char" || key == "model" ) return "character";
		if ( key == "item" ) return "cosmetic";
		if ( key == "published" ) return "within";
		foreach ( var known in _keys )
			if ( known == key ) return key;
		return "";
	}

	/// <summary>Fills <paramref name="query"/>'s search filters from <paramref name="tokens"/> (a later filter of a key wins).</summary>
	public void Fill( List<PicassoShareToken> tokens, PicassoShareQuery query )
	{
		foreach ( var token in tokens )
		{
			var key = token.Key;
			var value = token.Value;
			if ( value == "" ) continue;
			if ( key == "" ) query.Words.Add( value );
			else if ( key == "author" ) query.AuthorName = value;
			else if ( key == "kind" ) query.KindFilter = KindOf( value );
			else if ( key == "character" ) query.Character = value;
			else if ( key == "weapon" ) query.Weapon = value;
			else if ( key == "cosmetic" ) query.Cosmetic = value;
			else if ( key == "effect" ) query.Effect = value;
			else if ( key == "part" ) query.Part = value.ToLowerInvariant();
			else if ( key == "finish" ) query.Finish = value;
			else if ( key == "within" ) query.Within = value.ToLowerInvariant();
			else if ( key == "code" )
			{
				var yes = value.ToLowerInvariant() != "no";
				query.HasCode = yes;
				query.NoCode = !yes;
			}
			else if ( key == "votes" )
			{
				query.HasMinVotes = true;
				query.MinVotes = Number( value );
			}
		}
	}

	/// <summary>The kind <paramref name="value"/> names ("style" and "outfit" are outfits); a kind nothing has when unknown.</summary>
	public string KindOf( string value )
	{
		var kind = value.ToLowerInvariant().Replace( ' ', '-' ).Replace( '_', '-' );
		if ( kind == "style" || kind == "styles" || kind == "outfits" ) return PicassoShareRules.OutfitKind;
		if ( kind == "weapon-skin" || kind == "skins" ) return PicassoShareRules.SkinKind;
		if ( kind == "effects" ) return PicassoShareRules.EffectKind;
		if ( kind == "finishes" ) return PicassoShareRules.FinishKind;
		if ( kind == "stickers" ) return PicassoShareRules.StickerKind;
		if ( kind == "animations" ) return PicassoShareRules.AnimationKind;
		if ( kind == "eye" ) return PicassoShareRules.EyesKind;
		return kind;
	}

	// The whole number <paramref name="text"/> starts with (a minus sign allowed); 0 for none
	static int Number( string text )
	{
		var number = 0;
		var negative = text.StartsWith( "-" );
		for ( int i = negative ? 1 : 0; i < text.Length && i < 9; i++ )
		{
			var c = text[i];
			if ( c < '0' || c > '9' ) break;
			number = number * 10 + (c - '0');
		}
		return negative ? -number : number;
	}

	/// <summary><paramref name="text"/> without <paramref name="token"/> (one of its <see cref="Tokens"/>).</summary>
	public string Without( string text, PicassoShareToken token )
	{
		var end = Math.Min( text.Length, token.Start + token.Length );
		var before = text.Substring( 0, token.Start ).TrimEnd();
		var after = text.Substring( end ).TrimStart();
		return before == "" ? after : after == "" ? before : before + " " + after;
	}

	/// <summary>Where the token being typed starts: after the last space outside quotes.</summary>
	public int TypingStart( string text )
	{
		var start = 0;
		var quoted = false;
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( text[i] == '"' ) quoted = !quoted;
			if ( text[i] == ' ' && !quoted ) start = i + 1;
		}
		return start;
	}

	/// <summary>
	/// Suggestions for the token being typed at the end of <paramref name="text"/>, into <paramref name="into"/> (cleared
	/// first, at most 8): keys first ("auth" → <c>author:</c>), then values from <paramref name="words"/> (after
	/// <c>key:</c> that key's, else any key's).
	/// </summary>
	public void Suggest( string text, PicassoShareVocabulary words, List<PicassoShareSuggestion> into )
	{
		into.Clear();
		text = text ?? "";
		var typing = text.Substring( TypingStart( text ) );
		if ( typing == "" ) return;

		var colon = typing.IndexOf( ':' );
		if ( colon > 0 )
		{
			var key = KeyOf( typing.Substring( 0, colon ) );
			if ( key != "" ) SuggestValues( key, typing.Substring( colon + 1 ).Replace( "\"", "" ), words, into );
			return;
		}

		foreach ( var key in _keys )
		{
			if ( into.Count >= MostSuggestions ) return;
			if ( !key.StartsWith( typing, System.StringComparison.OrdinalIgnoreCase ) ) continue;
			into.Add( Suggestion( key + ":", 0, typing.Length, key + ":" ) );
		}
		foreach ( var key in _keys ) SuggestValues( key, typing, words, into );
	}

	void SuggestValues( string key, string typed, PicassoShareVocabulary words, List<PicassoShareSuggestion> into )
	{
		foreach ( var value in words.ValuesOf( key ) )
		{
			if ( into.Count >= MostSuggestions ) return;
			var at = typed == "" ? 0 : value.IndexOf( typed, System.StringComparison.OrdinalIgnoreCase );
			if ( at < 0 ) continue;
			var label = key + ":" + value;
			into.Add( Suggestion( label, key.Length + 1 + at, typed.Length, key + ":" + Quoted( value ) + " " ) );
		}
	}

	static PicassoShareSuggestion Suggestion( string label, int matchStart, int matchLength, string completion )
	{
		var suggestion = new PicassoShareSuggestion();
		suggestion.Label = label;
		suggestion.MatchStart = matchStart;
		suggestion.MatchLength = matchLength;
		suggestion.Completion = completion;
		return suggestion;
	}

	static string Quoted( string value ) => value.IndexOf( ' ' ) >= 0 ? "\"" + value + "\"" : value;

	/// <summary><paramref name="text"/> with the token being typed replaced by <paramref name="suggestion"/>'s completion.</summary>
	public string Complete( string text, PicassoShareSuggestion suggestion )
	{
		text = text ?? "";
		return text.Substring( 0, TypingStart( text ) ) + suggestion.Completion;
	}
}
