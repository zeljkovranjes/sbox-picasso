/// <summary>Turns a model's own names into words a player reads.</summary>
public static class PicassoLabel
{
	/// <summary>
	/// "head_01" -> "Head 1", "skin_dark" -> "Skin dark", "browInnerUp" -> "Brow inner up". Leading zeros of a number
	/// are dropped.
	/// </summary>
	public static string Words( string name )
	{
		var words = "";
		var startOfNumber = true;
		for ( int i = 0; i < name.Length; i++ )
		{
			var c = name[i];
			if ( c == '_' || c == ' ' )
			{
				if ( words.Length > 0 && !words.EndsWith( " " ) ) words += " ";
				startOfNumber = true;
				continue;
			}

			if ( char.IsDigit( c ) )
			{
				// "01" reads as "1", but "10" and a lone "0" stay
				var last = i == name.Length - 1 || !char.IsDigit( name[i + 1] );
				if ( startOfNumber && c == '0' && !last ) continue;
				startOfNumber = false;
				if ( i > 0 && char.IsLetter( name[i - 1] ) ) words += " ";
				words += c;
				continue;
			}

			startOfNumber = true;
			if ( i > 0 && char.IsUpper( c ) && char.IsLower( name[i - 1] ) ) words += " ";
			words += words.Length == 0 ? char.ToUpper( c ) : char.ToLower( c );
		}
		return words;
	}

	/// <summary>
	/// <see cref="Words"/> without the words of <paramref name="drop"/> (any case, singular or plural): a choice named
	/// for its own group reads short beside the group's name ("male_head_01" in "Head" -> "Male 1", "female_skin_light"
	/// under "skin" -> "Female light"). Nothing left reads as <see cref="Words"/> would.
	/// </summary>
	public static string WordsWithout( string name, string drop )
	{
		var full = Words( name ?? "" );
		var dropped = Words( drop ?? "" ).ToLowerInvariant().Split( ' ' );
		var kept = "";
		foreach ( var word in full.Split( ' ' ) )
		{
			var lower = word.ToLowerInvariant();
			var gone = false;
			foreach ( var d in dropped )
				if ( d != "" && (lower == d || lower == d + "s" || lower + "s" == d) ) gone = true;
			if ( gone || word == "" ) continue;
			kept += kept.Length == 0 ? char.ToUpper( word[0] ) + word.Substring( 1 ) : " " + word;
		}
		return kept == "" ? full : kept;
	}
}
