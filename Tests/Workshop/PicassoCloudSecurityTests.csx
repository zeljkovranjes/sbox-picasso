/// <summary>
/// Engine-free checks of the audit fixes PICA-001 (per-workshop keys, consent material) and PICA-004 (hostile answer
/// frames, hostile collections). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoCloudSecurityTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var keys = new PicassoCloudKeys();
		var hash = new PicassoCloudHash();
		var codec = new PicassoCloudCodec();
		var master = codec.FromHex( "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff" );

		// The official workshop keeps the key it always had (SHA-256 of the secret): enrolled devices stay valid
		var legacy = codec.Hex( hash.Sha256( master ) );
		if ( codec.Hex( keys.OriginKey( master, PicassoCloudKeys.OfficialUrl ) ) != legacy ) failures.Add( "Keys: the official key changed" );
		if ( codec.Hex( keys.OriginKey( master, "HTTPS://API.chomnr.com:443/sbox/picasso/" ) ) != legacy ) failures.Add( "Keys: the official URL written another way gets another key" );
		var a = codec.Hex( keys.OriginKey( master, "https://evil.example/picasso" ) );
		// Other workshops: HMAC of the label and the canonical URL with no separator, as the game has always derived it
		if ( a != codec.Hex( hash.Hmac( master, codec.Utf8( "picasso-cloud-v1" + keys.Canonical( "https://evil.example/picasso" ) ) ) ) ) failures.Add( "Keys: another workshop's key isn't HMAC(master, label + canonical)" );
		var b = codec.Hex( keys.OriginKey( master, "https://other.example/picasso" ) );
		if ( a == legacy || b == legacy || a == b ) failures.Add( "Keys: two workshops share a key" );
		if ( a != codec.Hex( keys.OriginKey( master, "https://EVIL.example:443/picasso/" ) ) ) failures.Add( "Keys: one workshop written two ways gets two keys" );
		if ( codec.Hex( keys.OriginKey( master, "https://evil.example:8443/picasso" ) ) == a ) failures.Add( "Keys: the port isn't part of the origin" );
		if ( keys.Device( keys.OriginKey( master, PicassoCloudKeys.OfficialUrl ) ) != legacy.Substring( 0, 16 ) ) failures.Add( "Keys: the official device id changed" );
		var fp = keys.Fingerprint( keys.OriginKey( master, PicassoCloudKeys.OfficialUrl ) );
		if ( fp == legacy || fp.Length != 64 ) failures.Add( "Keys: the fingerprint is the key" );

		// Canonical URLs and transport
		if ( keys.Canonical( "https://API.Chomnr.com/sbox/picasso/" ) != "https://api.chomnr.com:443/sbox/picasso" ) failures.Add( "Keys: canonical " + keys.Canonical( "https://API.Chomnr.com/sbox/picasso/" ) );
		if ( keys.Canonical( "http://localhost:8080/" ) != "http://localhost:8080" ) failures.Add( "Keys: canonical localhost" );
		if ( keys.Secure( "http://evil.example/picasso" ) ) failures.Add( "Keys: plain http to another machine allowed" );
		// The URL tidy step refuses addresses (the engine can't reach them): Secure agrees
		if ( keys.Secure( "http://127.0.0.1:8080/sbox/picasso" ) ) failures.Add( "Keys: http to 127.0.0.1 allowed though the URL step refuses addresses" );
		if ( !keys.Secure( "http://localhost:8080/sbox/picasso" ) || !keys.Secure( "https://evil.example" ) ) failures.Add( "Keys: https or localhost refused" );
		if ( keys.Host( "https://Evil.Example:8443/x" ) != "evil.example" ) failures.Add( "Keys: host" );

		// The title bar's server chip: nothing for the official workshop however it is written
		var chips = new string[] {
			PicassoCloudKeys.OfficialUrl, "",
			"https://API.chomnr.com:443/sbox/picasso/", "",
			"", "Host-kept workshop",
			"http://localhost:8080/sbox/picasso", "Local: localhost:8080",
			"http://127.0.0.1:8787", "Local: 127.0.0.1:8787",
			"https://other.example/picasso", "Other: other.example",
			"https://other.example:8443/picasso", "Other: other.example:8443" };
		for ( int i = 0; i < chips.Length; i += 2 )
			if ( keys.ServerChip( chips[i] ) != chips[i + 1] ) failures.Add( "Keys: chip for \"" + chips[i] + "\" is \"" + keys.ServerChip( chips[i] ) + "\"" );

		// Hostile answer frames: lengths outside 0..MaxAnswerBytes are refused before anything is allocated
		if ( codec.FramedLength( 0xFF, 0xFF, 0xFF, 0xFF ) != -1 ) failures.Add( "Frames: a 4 GB length was accepted" );
		if ( codec.FramedLength( 0x00, 0x08, 0x00, 0x01 ) != -1 ) failures.Add( "Frames: a length over the most was accepted" );
		if ( codec.Unframe( new byte[] { 0x7F, 0xFF, 0xFF, 0xFF, 1, 2, 3 } ) is not null ) failures.Add( "Frames: a hostile frame was read" );
		if ( codec.Unframe( new byte[] { 0, 0, 0, 9, 1, 2 } ) is not null ) failures.Add( "Frames: a frame longer than its data was read" );
		if ( codec.Unframe( codec.Frame( "{\"Ok\":true}" ) ) != "{\"Ok\":true}" ) failures.Add( "Frames: a real answer didn't round-trip" );
		if ( PicassoCloudCodec.MaxRows * PicassoCloudCodec.Width * 3 < PicassoCloudCodec.MaxAnswerBytes + 4 || PicassoCloudCodec.MaxRows > 1000 ) failures.Add( "Frames: MaxRows " + PicassoCloudCodec.MaxRows );

		// Hostile collections: nulls out, capped to page sizes
		var reply = new PicassoCloudReply();
		reply.Shares = null;
		reply.Reviews = null;
		reply.Devices = new List<PicassoCloudDevice>();
		for ( int i = 0; i < 5000; i++ ) reply.Devices.Add( i % 2 == 0 ? null : new PicassoCloudDevice() );
		reply.Missing = new List<int>();
		for ( int i = 0; i < 100000; i++ ) reply.Missing.Add( i );
		reply.Normalise();
		if ( reply.Shares is null || reply.Reviews is null || reply.Users is null || reply.Own is null ) failures.Add( "Replies: a null list stayed null" );
		if ( reply.Devices.Count != 50 || reply.Devices.Contains( null ) ) failures.Add( "Replies: devices not capped or nulls kept (" + reply.Devices.Count + ")" );
		if ( reply.Missing.Count != 64 ) failures.Add( "Replies: missing pieces not capped" );
		return failures;
	}
}
