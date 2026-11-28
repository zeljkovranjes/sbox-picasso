/// <summary>
/// Engine-free checks of the cloud workshop's wire format against known values (the server's tests check the same
/// constants): UTF-8 and base64url, pieces, the PNG answer framing, cloud URLs, SHA-256 and HMAC-SHA256 (FIPS 180-4
/// and RFC 4231 vectors), and the fingerprint the server shares with the addon. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCloudTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var codec = new PicassoCloudCodec();
		Text( failures, codec );
		Framing( failures, codec );
		Urls( failures, codec );
		Hashes( failures, codec );
		return failures;
	}

	static void Text( List<string> failures, PicassoCloudCodec codec )
	{
		if ( codec.Text64( "hello" ) != "aGVsbG8" ) failures.Add( "base64url of hello: " + codec.Text64( "hello" ) );
		// The same bytes Node's Buffer.from( text, "utf8" ).toString( "base64url" ) makes
		var mixed = "é ✓ 漢字 🎨";
		if ( codec.Text64( mixed ) != "w6kg4pyTIOa8ouWtlyDwn46o" ) failures.Add( "base64url of mixed text: " + codec.Text64( mixed ) );
		var back = codec.FromBase64Url( codec.Text64( mixed ) );
		if ( back is null || codec.FromUtf8( back, 0, back.Length ) != mixed ) failures.Add( "Mixed text didn't come back from base64url" );
		if ( codec.FromBase64Url( "a*b" ) is not null ) failures.Add( "A bad base64url character was read" );
		if ( codec.FromUtf8( new byte[] { 0xC3 }, 0, 1 ) is not null ) failures.Add( "A cut UTF-8 sequence was read" );
		if ( codec.FromUtf8( new byte[] { 0x80, 0x41 }, 0, 2 ) is not null ) failures.Add( "A stray continuation byte was read" );
		foreach ( var length in new int[] { 0, 1, 2, 3, 4, 5 } )
		{
			var bytes = new byte[length];
			for ( int i = 0; i < length; i++ ) bytes[i] = (byte)(250 - i * 40);
			var again = codec.FromBase64Url( codec.Base64Url( bytes ) );
			if ( again is null || again.Length != length ) failures.Add( "base64url of " + length + " bytes didn't round trip" );
			else
				for ( int i = 0; i < length; i++ )
					if ( again[i] != bytes[i] ) failures.Add( "base64url byte " + i + " of " + length + " changed" );
		}
		var text = new string( 'x', 13001 );
		var pieces = codec.Pieces( text, PicassoCloudCodec.Piece );
		if ( pieces.Count != 3 || pieces[0].Length != 6000 || pieces[2].Length != 1001 || string.Join( "", pieces ) != text ) failures.Add( "Pieces of 13001 characters: " + pieces.Count );
		if ( codec.Hex( new byte[] { 0, 15, 255 } ) != "000fff" ) failures.Add( "Hex: " + codec.Hex( new byte[] { 0, 15, 255 } ) );
		var hex = codec.FromHex( "00ff10" );
		if ( hex is null || hex.Length != 3 || hex[1] != 255 || codec.FromHex( "0g" ) is not null ) failures.Add( "Reading hex failed" );
	}

	static void Framing( List<string> failures, PicassoCloudCodec codec )
	{
		foreach ( var text in new string[] { "", "{\"Ok\":true}", "é ✓ 漢字 🎨", new string( 'z', 764 ), new string( 'z', 765 ), new string( 'q', 20000 ) } )
		{
			var data = codec.Frame( text );
			if ( data.Length % (PicassoCloudCodec.Width * 3) != 0 ) failures.Add( "A frame isn't whole rows (" + data.Length + ")" );
			if ( codec.Unframe( data ) != text ) failures.Add( "A frame of " + text.Length + " characters didn't come back" );
		}
		var framed = codec.Frame( "PICASSO" );
		if ( framed[3] != 7 || framed[4] != (byte)'P' ) failures.Add( "The frame's length or first byte is off" );
		framed[3] = 255;
		if ( codec.Unframe( new byte[] { 0, 0, 1, 0, 65 } ) is not null ) failures.Add( "A length past the data was read" );
		if ( codec.Unframe( null ) is not null || codec.Unframe( new byte[] { 0 } ) is not null ) failures.Add( "Nothing was read as something" );
	}

	static void Urls( List<string> failures, PicassoCloudCodec codec )
	{
		Url( failures, codec, "https://api.chomnr.com/sbox/picasso", "https://api.chomnr.com/sbox/picasso" );
		Url( failures, codec, "  https://api.chomnr.com/sbox/picasso/ ", "https://api.chomnr.com/sbox/picasso" );
		Url( failures, codec, "http://localhost:8080/sbox/picasso", "http://localhost:8080/sbox/picasso" );
		Url( failures, codec, "ftp://api.chomnr.com/x", "" );
		Url( failures, codec, "http://127.0.0.1:8080/sbox", "" );
		Url( failures, codec, "http://[::1]:8080/sbox", "" );
		Url( failures, codec, "https://api.chomnr.com/x?y=1", "" );
		Url( failures, codec, "https://user@api.chomnr.com/x", "" );
		Url( failures, codec, "https://api.chomnr.com:99999/x", "" );
		Url( failures, codec, "https://intranet/x", "" );
		Url( failures, codec, "", "" );
	}

	static void Url( List<string> failures, PicassoCloudCodec codec, string url, string expected )
	{
		var tidy = codec.TidyUrl( url );
		if ( tidy != expected ) failures.Add( "TidyUrl( \"" + url + "\" ) is \"" + tidy + "\", not \"" + expected + "\"" );
	}

	static void Hashes( List<string> failures, PicassoCloudCodec codec )
	{
		var hash = new PicassoCloudHash();
		Expect( failures, "SHA-256 of nothing", codec.Hex( hash.Sha256( new byte[0] ) ), "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855" );
		Expect( failures, "SHA-256 of abc", codec.Hex( hash.Sha256( codec.Utf8( "abc" ) ) ), "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad" );
		Expect( failures, "SHA-256 of two blocks", codec.Hex( hash.Sha256( codec.Utf8( "abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq" ) ) ), "248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1" );
		Expect( failures, "SHA-256 of 200 x", codec.Hex( hash.Sha256( codec.Utf8( new string( 'x', 200 ) ) ) ), "aa20c23e3201834050679e1d88941b9a6fed0557c9a705cb2c315e2e63fd486d" );
		// RFC 4231 test cases 2 and 6 (a key longer than a block)
		Expect( failures, "HMAC-SHA256 (RFC 4231 #2)", codec.Hex( hash.Hmac( codec.Utf8( "Jefe" ), codec.Utf8( "what do ya want for nothing?" ) ) ), "5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843" );
		var longKey = new byte[131];
		for ( int i = 0; i < longKey.Length; i++ ) longKey[i] = 0xaa;
		Expect( failures, "HMAC-SHA256 (RFC 4231 #6)", codec.Hex( hash.Hmac( longKey, codec.Utf8( "Test Using Larger Than Block-Size Key - Hash Key First" ) ) ), "60e431591ee0b67f0d8a26aacbf5b77f8e0bc6213728c5140546040f0ee37f54" );
		// The fingerprint the server works out from the same text (src/rules.ts)
		Expect( failures, "Fingerprint of a", PicassoFingerprint.Of( "a" ), "af63dc4c8601ec8c" );
		Expect( failures, "Fingerprint of nothing", PicassoFingerprint.Of( "" ), "cbf29ce484222325" );
	}

	static void Expect( List<string> failures, string what, string actual, string expected )
	{
		if ( actual != expected ) failures.Add( what + ": " + actual + ", not " + expected );
	}
}
