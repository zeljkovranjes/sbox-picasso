/// <summary>
/// Whether a card's picture drew. Some stock items' thumbnails come out as the engine's error model (the word ERROR in
/// solid orange: the Bandana Mask on this install) though the item itself wears fine. Such a card shows a tile with the
/// item's initials and its part's badge instead. Engine-free: the page samples the thumbnail and asks here.
/// </summary>
public sealed class PicassoCosmeticPicture
{
	/// <summary>Not looked at yet (the thumbnail may still be drawing).</summary>
	public const int Unknown = 0;
	/// <summary>A real picture.</summary>
	public const int Drawn = 1;
	/// <summary>The engine's error model, or no picture at all: show the initials tile.</summary>
	public const int Failed = 2;

	// The error model's orange (lit and shaded): red well over green, next to no blue
	const float MostBlue = 0.06f;
	const float LeastRed = 0.25f;
	const float RedOverGreen = 1.3f;
	// The share of the drawn pixels that must be that orange to call it the error model
	const float ErrorShare = 0.6f;
	// Pixels at least this opaque count as drawn
	const float Opaque = 0.5f;

	/// <summary>
	/// What sampled pixels (0..1 channels, as many of each) say: <see cref="Failed"/> when most of the drawn ones are
	/// the error model's orange; <see cref="Unknown"/> when none are drawn (the thumbnail isn't ready yet);
	/// <see cref="Drawn"/> otherwise.
	/// </summary>
	public int Judge( List<float> red, List<float> green, List<float> blue, List<float> alpha )
	{
		var drawn = 0;
		var orange = 0;
		for ( int i = 0; i < alpha.Count; i++ )
		{
			if ( alpha[i] < Opaque ) continue;
			drawn++;
			if ( blue[i] <= MostBlue && red[i] >= LeastRed && red[i] >= green[i] * RedOverGreen ) orange++;
		}
		if ( drawn == 0 ) return Unknown;
		return orange >= drawn * ErrorShare ? Failed : Drawn;
	}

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
