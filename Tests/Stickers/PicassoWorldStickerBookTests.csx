/// <summary>
/// Engine-free checks of the world's stickers: only stock designs by name or packed ones without links go on, numbers
/// are held to the world's limits, a player keeps at most MostPerPlayer (their oldest goes, the host is not held to
/// it), the server at most MostStickers, a player's go when they leave, removing is the placer's (or the host's), and a
/// list read back is cleaned again.
/// </summary>
public static class PicassoWorldStickerBookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var stock = new PicassoStickerStock();
		var name = stock.Names()[0];
		Cleaning( failures, stock, name );
		Caps( failures, stock, name );
		Removing( failures, stock, name );
		return failures;
	}

	static PicassoStickerPlacement At( string sticker, float x )
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = sticker;
		p.Px = x;
		p.Py = 20f;
		p.Pz = 30f;
		p.Nx = 0f;
		p.Ny = 0f;
		p.Nz = 2f;
		p.Size = 16f;
		return p;
	}

	static void Cleaning( List<string> failures, PicassoStickerStock stock, string name )
	{
		var book = new PicassoWorldStickerBook( stock );
		if ( book.Add( "1", "One", At( name, 5000f ), false ) != "" ) failures.Add( "a stock sticker far out on the map should go on" );
		var placed = book.Stickers.Count == 1 ? book.Stickers[0].Placement : null;
		if ( placed is null || placed.Nz != 1f || placed.Px != 5000f ) failures.Add( "a world sticker's normal should be made unit and its place kept" );

		if ( book.Add( "1", "One", At( "No such sticker", 0f ), false ) == "" ) failures.Add( "an unknown design by name should be refused" );
		var link = At( "http://example.com", 0f );
		link.Packed = true;
		if ( book.Add( "1", "One", link, false ) == "" ) failures.Add( "a packed design with a link should be refused" );
		var nan = At( name, float.NaN );
		if ( book.Add( "1", "One", nan, false ) == "" ) failures.Add( "a sticker at NaN should be refused" );
		var flat = At( name, 0f );
		flat.Nz = 0f;
		if ( book.Add( "1", "One", flat, false ) == "" ) failures.Add( "a sticker with no normal should be refused" );
		var far = At( name, PicassoWorldStickerBook.MostCoordinate * 2f );
		if ( book.Add( "1", "One", far, false ) == "" ) failures.Add( "a sticker past the world's edge should be refused" );

		var big = At( name, 0f );
		big.Size = 1000f;
		big.Turn = 540f;
		big.Tint = "#FFCC00";
		big.Mirror = true;
		book.Add( "1", "One", big, false );
		var last = book.Stickers[book.Stickers.Count - 1].Placement;
		if ( last.Size != PicassoWorldStickerBook.MostSize ) failures.Add( $"a huge sticker should be held to {PicassoWorldStickerBook.MostSize} inches, not {last.Size}" );
		if ( last.Turn != 180f && last.Turn != -180f ) failures.Add( $"a turn of 540 should be 180, not {last.Turn}" );
		if ( last.Tint != "#ffcc00" || last.Mirror ) failures.Add( "a world sticker keeps its tint (lower case) and is never mirrored" );
		var bad = At( name, 0f );
		bad.Tint = "red";
		if ( book.Clean( bad ).Tint != "" ) failures.Add( "a tint that isn't #rrggbb should be dropped" );
	}

	static void Caps( List<string> failures, PicassoStickerStock stock, string name )
	{
		var book = new PicassoWorldStickerBook( stock );
		for ( var i = 0; i < PicassoWorldStickerBook.MostPerPlayer + 3; i++ ) book.Add( "1", "One", At( name, i ), false );
		if ( book.CountOf( "1" ) != PicassoWorldStickerBook.MostPerPlayer ) failures.Add( $"a player should keep at most {PicassoWorldStickerBook.MostPerPlayer}, not {book.CountOf( "1" )}" );
		if ( book.Stickers[0].Placement.Px != 3f ) failures.Add( "a player's oldest stickers should go first" );
		for ( var i = 0; i < PicassoWorldStickerBook.MostPerPlayer + 3; i++ ) book.Add( "host", "Host", At( name, i ), true );
		if ( book.CountOf( "host" ) != PicassoWorldStickerBook.MostPerPlayer + 3 ) failures.Add( "the host isn't held to the per-player count" );
		for ( var i = 0; i < PicassoWorldStickerBook.MostStickers; i++ ) book.Add( "host", "Host", At( name, i ), true );
		if ( book.Stickers.Count != PicassoWorldStickerBook.MostStickers ) failures.Add( $"the server should keep at most {PicassoWorldStickerBook.MostStickers}" );

		var packed = new PicassoWorldStickerBook( stock );
		var design = new string( 'a', 7000 );
		for ( var i = 0; i < 4; i++ )
		{
			var p = At( design + i, i );
			p.Packed = true;
			packed.Add( "2", "Two", p, false );
		}
		if ( packed.CharsOf( "2" ) > PicassoWorldStickerBook.MostCharsPerPlayer ) failures.Add( $"a player's packed designs should stay within {PicassoWorldStickerBook.MostCharsPerPlayer} characters" );
		if ( packed.CountOf( "2" ) != 2 ) failures.Add( $"two 7000-character designs fit a player, not {packed.CountOf( "2" )}" );
	}

	static void Removing( List<string> failures, PicassoStickerStock stock, string name )
	{
		var book = new PicassoWorldStickerBook( stock );
		book.Add( "1", "One", At( name, 1f ), false );
		book.Add( "2", "Two", At( name, 2f ), false );
		book.Add( "2", "Two", At( name, 3f ), false );
		var theirs = book.Stickers[1].Id;
		if ( book.Remove( "1", theirs, false ) ) failures.Add( "a player shouldn't remove another's sticker" );
		if ( !book.Remove( "1", theirs, true ) ) failures.Add( "the host should remove anyone's sticker" );
		var present = new List<string> { "1" };
		if ( book.KeepOnly( present ) != 1 || book.CountOf( "2" ) != 0 ) failures.Add( "a player who left should lose their stickers" );

		var copy = new PicassoWorldStickerBook( stock );
		var sent = new List<PicassoWorldSticker>();
		var good = new PicassoWorldSticker();
		good.Id = 7;
		good.Owner = "1";
		good.Placement = At( name, 1f );
		sent.Add( good );
		var wrong = new PicassoWorldSticker();
		wrong.Id = 8;
		wrong.Owner = "1";
		wrong.Placement = At( "Nothing", 1f );
		sent.Add( wrong );
		copy.Load( sent );
		if ( copy.Stickers.Count != 1 || copy.Stickers[0].Id != 7 ) failures.Add( "a list read back should keep its numbers and drop what doesn't clean" );
		copy.Add( "1", "One", At( name, 2f ), false );
		if ( copy.Stickers[1].Id <= 7 ) failures.Add( "a sticker added after a list read back should get a new number" );
		if ( book.ClearAll() != 1 || book.Stickers.Count != 0 ) failures.Add( "clearing should take every sticker off" );
	}
}
