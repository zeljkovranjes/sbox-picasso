/// <summary>
/// What you keep of stickers outside any one character (<c>picasso/stickers.json</c>): your own designs (at most
/// <see cref="MostDesigns"/>, names unique) and the stickers on your weapons (on whatever character holds them).
/// </summary>
public sealed class PicassoStickerLibrary
{
	public const int MostDesigns = 200;

	public List<PicassoStickerSaved> Designs { get; set; } = new List<PicassoStickerSaved>();
	public PicassoStickerSet Weapons { get; set; } = new PicassoStickerSet();

	public int IndexOf( string name )
	{
		for ( var i = 0; i < Designs.Count; i++ )
		{
			if ( Designs[i].Name == name ) return i;
		}

		return -1;
	}

	/// <summary><paramref name="name"/>, or with " 2", " 3" … after it when taken (by yours, or a stock sticker's when <paramref name="stock"/> has it).</summary>
	public string FreeName( string name, PicassoStickerStock stock )
	{
		name = ( name ?? "" ).Trim();
		if ( name == "" ) name = "My sticker";
		if ( name.Length > PicassoStickerDesign.MostNameLength - 3 ) name = name.Substring( 0, PicassoStickerDesign.MostNameLength - 3 );
		var candidate = name;
		for ( var n = 2; IndexOf( candidate ) >= 0 || ( stock is not null && stock.CodeOf( candidate ) != "" ); n++ ) candidate = name + " " + n;
		return candidate;
	}
}
