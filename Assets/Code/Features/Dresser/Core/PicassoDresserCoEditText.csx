/// <summary>
/// The words Dresser edits travel in while players dress one character together (Features/CoEdit): a guest's edit is
/// "index\nitem\nbody" (the cosmetic's place in the owner's worn list, its clothing path, so the owner applies it only
/// to that same item, and the edit's own text), and each cosmetic's part (what a lock names, "army helmet") is its
/// title in plain words. The owner takes from a guest's cosmetic only its placement, colours and hidden parts, bounded
/// as its own.
/// Engine-free.
/// </summary>
public sealed class PicassoDresserCoEditText
{
	// CoEdit's longest part name, and the most of a few things a guest's cosmetic may carry
	const int MostPart = 48;
	const int MostItem = 260;
	const int MostParts = 32;
	const int MostName = 128;
	const float MostMove = 1000f;

	/// <summary>A cosmetic's part as locks name it: its title in lower-case letters, digits and single spaces, at most 48; "cosmetic" for none.</summary>
	public string Part( string title )
	{
		var text = "";
		var space = false;
		foreach ( var c in title ?? "" )
		{
			if ( c < 128 && char.IsLetterOrDigit( c ) )
			{
				if ( space && text.Length > 0 ) text += " ";
				space = false;
				text += char.ToLowerInvariant( c );
			}
			else space = true;
			if ( text.Length >= MostPart ) break;
		}
		if ( text.Length > MostPart ) text = text.Substring( 0, MostPart );
		text = text.Trim();
		return text == "" ? "cosmetic" : text;
	}

	/// <summary>An edit's text: the cosmetic's index, its clothing path and the edit's own text.</summary>
	public string Pack( int index, string item, string body ) => index + "\n" + (item ?? "").Replace( "\n", "" ) + "\n" + (body ?? "");

	/// <summary>The index an edit names, or -1 when it names none (or isn't a Dresser edit).</summary>
	public int Index( string payload )
	{
		var at = (payload ?? "").IndexOf( '\n' );
		if ( at <= 0 || at > 3 ) return -1;
		var index = 0;
		for ( int i = 0; i < at; i++ )
		{
			var c = payload[i];
			if ( c < '0' || c > '9' ) return -1;
			index = index * 10 + (c - '0');
		}
		return index;
	}

	/// <summary>The clothing path an edit names ("" when none, or not a clothing path).</summary>
	public string Item( string payload )
	{
		var text = payload ?? "";
		var first = text.IndexOf( '\n' );
		if ( first < 0 ) return "";
		var second = text.IndexOf( '\n', first + 1 );
		if ( second < 0 ) return "";
		var item = text.Substring( first + 1, second - first - 1 );
		return item.Length <= MostItem && item.EndsWith( ".clothing" ) ? item : "";
	}

	/// <summary>The edit's own text (after the index and the item).</summary>
	public string Body( string payload )
	{
		var text = payload ?? "";
		var first = text.IndexOf( '\n' );
		if ( first < 0 ) return "";
		var second = text.IndexOf( '\n', first + 1 );
		return second < 0 ? "" : text.Substring( second + 1 );
	}

	/// <summary>
	/// A copy of <paramref name="from"/> carrying only what a guest may change on it (placement, colours and hidden
	/// parts: no paint strokes, package, avatar or free flag), for sending.
	/// </summary>
	public PicassoCosmetic Placement( PicassoCosmetic from )
	{
		var c = new PicassoCosmetic();
		c.Item = from.Item ?? "";
		Copy( from, c );
		return c;
	}

	/// <summary>
	/// Copies a guest's placement, colours and hidden parts (<paramref name="from"/>) onto the owner's cosmetic
	/// <paramref name="to"/>: numbers that aren't finite or are absurd are refused whole (false, nothing changed), parts
	/// beyond 32 or with long names are dropped. The owner's rack then bounds the placement as it bounds the owner's own.
	/// </summary>
	public bool Copy( PicassoCosmetic from, PicassoCosmetic to )
	{
		if ( from is null || to is null ) return false;
		if ( !SaneNumber( from.Forward ) || !SaneNumber( from.Left ) || !SaneNumber( from.Up ) || !SaneNumber( from.Pitch ) || !SaneNumber( from.Yaw ) || !SaneNumber( from.Roll ) || !SaneNumber( from.Scale ) ) return false;
		to.Forward = from.Forward;
		to.Left = from.Left;
		to.Up = from.Up;
		to.Pitch = from.Pitch;
		to.Yaw = from.Yaw;
		to.Roll = from.Roll;
		to.Scale = from.Scale;
		if ( to.Paint is null ) to.Paint = new PicassoPaint();
		if ( from.Paint is not null && SanePaint( from.Paint ) ) Take( to.Paint, from.Paint );
		var parts = new List<PicassoPaint>();
		if ( from.Parts is not null )
		{
			foreach ( var part in from.Parts )
			{
				if ( part is null || string.IsNullOrEmpty( part.Part ) || part.Part.Length > MostName || !SanePaint( part ) ) continue;
				var copy = new PicassoPaint();
				Take( copy, part );
				copy.Part = part.Part;
				parts.Add( copy );
				if ( parts.Count >= MostParts ) break;
			}
		}
		to.Parts = parts;
		var hidden = new List<string>();
		if ( from.HiddenParts is not null )
		{
			foreach ( var name in from.HiddenParts )
			{
				if ( string.IsNullOrEmpty( name ) || name.Length > PicassoCosmetic.MostPartName || hidden.Contains( name ) ) continue;
				hidden.Add( name );
				if ( hidden.Count >= PicassoCosmetic.MostHidden ) break;
			}
		}
		to.HiddenParts = hidden;
		return true;
	}

	static bool SaneNumber( float value ) => float.IsFinite( value ) && value >= -MostMove && value <= MostMove;

	static bool SanePaint( PicassoPaint paint ) => float.IsFinite( paint.Hue ) && float.IsFinite( paint.Tint ) && float.IsFinite( paint.Speed ) && (paint.Finish ?? "").Length <= MostName && (paint.Motion ?? "").Length <= MostName && (paint.Palette ?? "").Length <= MostName;

	// Takes another paint's colour, its words never null (JSON may leave them so)
	static void Take( PicassoPaint to, PicassoPaint from )
	{
		to.CopyFrom( from );
		if ( to.Finish is null ) to.Finish = "";
		if ( to.Motion is null ) to.Motion = "";
		if ( to.Palette is null ) to.Palette = "";
	}
}
