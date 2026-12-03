/// <summary>
/// Per-workshop signing keys (audit PICA-001): one 32-byte master secret stays on this machine
/// (<c>identity.json</c>); each cloud workshop gets its own key, so a workshop a server host picks never learns a key the
/// official workshop accepts.
/// - <see cref="Canonical"/>: scheme and host lower case, the effective port always written, the base path without a
///   trailing slash ("https://api.chomnr.com:443/sbox/picasso").
/// - <see cref="OriginKey"/>: HMAC-SHA256(master, "picasso-cloud-v1" + canonical), no separator (the game lost the "\0" the
///   const once ended in, so it always derived it this way; the source says so too); the official workshop keeps the
///   key it always had, SHA-256(master), so enrolled devices and registrations stay valid.
/// - <see cref="Device"/>: the first 16 hex of the origin key; <see cref="Fingerprint"/>: SHA-256("fp" + key), the only
///   form of a key ever shown.
/// - <see cref="Secure"/>: https, or http to this machine (development).
/// Engine-free.
/// </summary>
public sealed class PicassoCloudKeys
{
	/// <summary>The official cloud workshop (PicassoWorkshopSystem.DefaultCloudUrl).</summary>
	public const string OfficialUrl = "https://api.chomnr.com/sbox/picasso";

	const string Label = "picasso-cloud-v1";

	PicassoCloudHash _hash = new PicassoCloudHash();
	PicassoCloudCodec _codec = new PicassoCloudCodec();

	/// <summary><paramref name="url"/> canonical; "" when it isn't an http(s) URL.</summary>
	public string Canonical( string url )
	{
		var text = (url ?? "").Trim();
		var lower = text.ToLowerInvariant();
		var https = lower.StartsWith( "https://" );
		if ( !https && !lower.StartsWith( "http://" ) ) return "";
		var start = https ? 8 : 7;
		var slash = text.IndexOf( '/', start );
		var host = (slash < 0 ? text.Substring( start ) : text.Substring( start, slash - start )).ToLowerInvariant();
		var path = slash < 0 ? "" : text.Substring( slash );
		while ( path.EndsWith( "/" ) ) path = path.Substring( 0, path.Length - 1 );
		var colon = host.LastIndexOf( ':' );
		var port = https ? "443" : "80";
		if ( colon >= 0 )
		{
			var written = host.Substring( colon + 1 );
			host = host.Substring( 0, colon );
			if ( written != "" ) port = written.TrimStart( '0' ) == "" ? "0" : written.TrimStart( '0' );
		}
		if ( host == "" ) return "";
		return (https ? "https://" : "http://") + host + ":" + port + path;
	}

	/// <summary>Whether <paramref name="url"/> is the official workshop.</summary>
	public bool IsOfficial( string url ) => Canonical( url ) == Canonical( OfficialUrl );

	/// <summary>
	/// Whether requests to <paramref name="url"/> may go: https, or http to localhost (development). Not 127.0.0.1: the
	/// engine refuses addresses, so <see cref="PicassoCloudCodec.TidyUrl"/> never keeps one.
	/// </summary>
	public bool Secure( string url )
	{
		var canonical = Canonical( url );
		if ( canonical.StartsWith( "https://" ) ) return true;
		return canonical.StartsWith( "http://localhost:" );
	}

	/// <summary>The host name of <paramref name="url"/> (for the consent prompt).</summary>
	public string Host( string url )
	{
		var canonical = Canonical( url );
		if ( canonical == "" ) return "";
		var start = canonical.IndexOf( "://" ) + 3;
		var colon = canonical.IndexOf( ':', start );
		return canonical.Substring( start, colon - start );
	}

	/// <summary>
	/// What a workshop window's title bar says about the workshop at <paramref name="url"/>: "" for the official one;
	/// "Host-kept workshop" when there is none ("": the game server keeps it); "Local: localhost:8080" for this machine;
	/// "Other: host" (with its port when it isn't the scheme's own) for any other.
	/// </summary>
	public string ServerChip( string url )
	{
		if ( string.IsNullOrWhiteSpace( url ) ) return "Host-kept workshop";
		if ( IsOfficial( url ) ) return "";
		var canonical = Canonical( url );
		if ( canonical == "" ) return "Other: " + url.Trim();
		var host = Host( url );
		var start = canonical.IndexOf( "://" ) + 3;
		var colon = canonical.IndexOf( ':', start );
		var slash = canonical.IndexOf( '/', colon );
		var port = slash < 0 ? canonical.Substring( colon + 1 ) : canonical.Substring( colon + 1, slash - colon - 1 );
		var plain = port == (canonical.StartsWith( "https://" ) ? "443" : "80");
		var where = plain ? host : host + ":" + port;
		var local = host == "localhost" || host == "127.0.0.1";
		return (local ? "Local: " : "Other: ") + where;
	}

	/// <summary>The signing key for the workshop at <paramref name="url"/> from the 32-byte <paramref name="master"/>.</summary>
	public byte[] OriginKey( byte[] master, string url )
	{
		if ( IsOfficial( url ) ) return _hash.Sha256( master );
		return _hash.Hmac( master, _codec.Utf8( Label + Canonical( url ) ) );
	}

	/// <summary>The device id a key signs as: its first 16 hex characters.</summary>
	public string Device( byte[] key ) => _codec.Hex( key ).Substring( 0, 16 );

	/// <summary>A one-way fingerprint of <paramref name="key"/> (hex), safe to show.</summary>
	public string Fingerprint( byte[] key )
	{
		var prefix = _codec.Utf8( "fp" );
		var data = new byte[prefix.Length + key.Length];
		for ( int i = 0; i < prefix.Length; i++ ) data[i] = prefix[i];
		for ( int i = 0; i < key.Length; i++ ) data[prefix.Length + i] = key[i];
		return _codec.Hex( _hash.Sha256( data ) );
	}
}
