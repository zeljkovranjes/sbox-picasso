/// <summary>
/// Whether a card's picture drew: a card whose item's model can't be drawn (it doesn't load, or draws nothing) shows a
/// tile with the item's initials and its part's badge instead. The verdict is kept on the item; the initials are made
/// here. Engine-free.
/// </summary>
public sealed class PicassoCosmeticPicture
{
	/// <summary>Not drawn yet (its still may be on its way).</summary>
	public const int Unknown = 0;
	/// <summary>A real picture.</summary>
	public const int Drawn = 1;
	/// <summary>No picture can be made: show the initials tile.</summary>
	public const int Failed = 2;

	/// <summary>Up to two capitals from the title's first words ("Bandana Mask" → "BM", "Beanie" → "B"); "?" for none.</summary>
	public string Initials( string title )
	{
		var initials = "";
		var words = (title ?? "").Split( ' ' );
		foreach ( var word in words )
		{
			if ( initials.Length == 2 ) break;
			if ( word.Length > 0 && char.IsLetterOrDigit( word[0] ) ) initials += char.ToUpperInvariant( word[0] );
		}
		return initials == "" ? "?" : initials;
	}
}
