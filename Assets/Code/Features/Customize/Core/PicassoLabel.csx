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
}
