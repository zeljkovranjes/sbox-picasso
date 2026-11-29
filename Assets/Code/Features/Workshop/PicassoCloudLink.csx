/// <summary>
/// The line to a cloud workshop. Scripts can't make HTTP requests, but <c>Texture.Load( url )</c> makes the engine GET
/// the URL and decode the PNG it answers; so a request is a URL (a fresh nonce each: the engine caches a URL's bytes
/// for 10 minutes) and the answer is the picture's pixels (<see cref="PicassoCloudCodec.Unframe"/>).
/// - Requests wait in a queue: at most <see cref="MostFlying"/> on their way, <see cref="StartsAFrame"/> started a frame
///   (signing one costs up to a million script instructions), and at most <see cref="MostIn10"/> started in any 10 s and
///   <see cref="MostIn60"/> in any minute: the workshop's edge allows 50 requests in 10 s from one address and the
///   worker 120 a minute, so a whole listing (20 pages) or the biggest publish (47 pieces) never trips either.
/// - Each frame the textures are looked at: loaded and 256 pixels wide, the picture's pixels are taken, the texture
///   disposed, and the answer read over frames (<see cref="ReadAFrame"/> bytes copied or decoded a frame, one answer at
///   a time: a whole 512 KB answer in one frame is past the script instruction limit) and then handed over; loaded as
///   anything else (the engine's 1×1 placeholder: the download failed), or not loaded after
///   <see cref="TimeoutSeconds"/>, the answer is "".
/// - Every request's outcome goes to <see cref="Outcome"/>: true when the server answered a picture of the protocol's
///   width, false when nothing came (the placeholder, a timeout, a download that couldn't start). The cloud store's
///   <see cref="PicassoCloudReach"/> decides from them whether the server is offline.
/// - While <see cref="Offline"/>, every request but a probe (<see cref="Probe"/>) is answered "" at once, and nothing
///   waiting or on its way is kept: nothing waits its 15 s for a server that's gone.
/// - Failures slow the link down (<see cref="PicassoCloudBackoff"/>): after one, a request at a time after a pause
///   doubling from 2 s to 5 minutes, until something is answered. Each failed request is an engine
///   "HttpRequestException" line in the player's console, so a queue of them must never fail one after another.
/// Nothing is allocated in a frame with nothing to do.
/// </summary>
public sealed class PicassoCloudLink
{
	const int MostFlying = 4;
	const int StartsAFrame = 2;
	const int MostIn10 = 40;
	const int MostIn60 = 110;
	const double TimeoutSeconds = 15.0;
	const long TicksAt1970 = 621355968000000000L;
	// Answer bytes copied from the pixels or decoded from UTF-8 a frame: a frame's script instruction budget holds about
	// 400 KB of copying alone (measured in play, 2026-11-27), so this leaves room for the rest of the frame
	const int ReadAFrame = 120000;

	// When the last MostIn60 requests started, oldest at _nextStart (a ring: no allocation)
	double[] _starts = NewStarts();
	int _nextStart;

	PicassoCloudCodec _codec = new PicassoCloudCodec();
	PicassoCloudBackoff _backoff = new PicassoCloudBackoff();
	PicassoCloudHash _hash = new PicassoCloudHash();
	List<PicassoCloudRequest> _waiting = new List<PicassoCloudRequest>();
	List<PicassoCloudRequest> _flying = new List<PicassoCloudRequest>();
	// The answer being read over frames (null for none)
	PicassoCloudRequest _reading;

	public PicassoCloudLink( string url )
	{
		Url = url;
	}

	/// <summary>The workshop's base URL (e.g. https://api.chomnr.com/sbox/picasso).</summary>
	public string Url { get; private set; }

	/// <summary>Requests waiting, on their way, or having their answer read.</summary>
	public int Busy => _waiting.Count + _flying.Count + (_reading is null ? 0 : 1);

	/// <summary>
	/// Fault injection for in-play tests (off unless a probe sets it): the next <see cref="FaultCount"/> requests of op
	/// <see cref="FaultOp"/> ("*" for every op) are, by <see cref="FaultMode"/>: 1 never sent and answered
	/// <c>{"Ok":true}</c> (the server misses it), 2 sent with the answer lost, 3 never sent and nothing answered (the
	/// server is offline), 4 answered by the picture at <see cref="FaultPicture"/> (a mounted path) instead of the server's.
	/// </summary>
	public string FaultOp { get; set; } = "";
	public int FaultCount { get; set; }
	public int FaultMode { get; set; }
	public string FaultPicture { get; set; } = "";

	/// <summary>Told each request's outcome: true when the server answered, false when nothing came.</summary>
	public System.Action<bool> Outcome { get; set; }

	/// <summary>While true, requests other than probes are answered "" at once instead of going out.</summary>
	public bool Offline { get; set; }

	/// <summary>
	/// Sends <paramref name="op"/> with <paramref name="query"/> (parameters, URL-safe already, without the nonce),
	/// signed with <paramref name="key"/> when it isn't null; <paramref name="done"/> gets the answer's JSON, or "" when
	/// none came.
	/// </summary>
	public void Send( string op, string query, byte[] key, System.Action<string> done )
	{
		Queue( op, query, key, done, false );
	}

	/// <summary>As <see cref="Send"/>, but it goes out while the link is <see cref="Offline"/> too: the check whether the server is back.</summary>
	public void Probe( string op, string query, byte[] key, System.Action<string> done )
	{
		Queue( op, query, key, done, true );
	}

	void Queue( string op, string query, byte[] key, System.Action<string> done, bool probe )
	{
		var request = new PicassoCloudRequest();
		request.Op = op;
		request.Query = query ?? "";
		request.Key = key;
		request.Done = done;
		request.Probe = probe;
		_waiting.Add( request );
	}

	/// <summary>Each frame: reads some of the answer under way, starts reading at most one more, gives up on late ones,
	/// starts waiting requests.</summary>
	public void Tick( double now )
	{
		if ( _waiting.Count == 0 && _flying.Count == 0 && _reading is null ) return;
		if ( Offline ) Drop();

		var budget = _reading is null ? ReadAFrame : ReadSome( ReadAFrame );
		for ( int i = _flying.Count - 1; i >= 0; i-- )
		{
			var request = _flying[i];
			var texture = request.Texture;
			// Late: still not loaded after TimeoutSeconds (a loaded answer waiting its turn to be read isn't late)
			var loaded = texture.IsValid() && texture.IsLoaded;
			if ( !loaded && texture.IsValid() && now - request.Started <= TimeoutSeconds ) continue;
			// Exactly the protocol width, and never taller than the biggest answer (a hostile image is never decoded)
			var answered = loaded && texture.Width == PicassoCloudCodec.Width && texture.Height > 0 && texture.Height <= PicassoCloudCodec.MaxRows;
			// One answer read at a time, and none started in a frame that already read one
			if ( answered && (_reading is not null || budget < ReadAFrame) ) continue;
			_flying.RemoveAt( i );
			if ( answered ) _backoff.Answered();
			else _backoff.Missed( now );
			Outcome?.Invoke( answered );
			var begun = answered && Begin( request );
			if ( texture.IsValid() ) texture.Dispose();
			request.Texture = null;
			if ( begun ) budget = ReadSome( budget );
			else request.Done?.Invoke( "" );
		}

		for ( int started = 0; started < StartsAFrame && _waiting.Count > 0 && _flying.Count < MostFlying && MayStart( now ) && _backoff.MayStart( now, _flying.Count ); started++ )
		{
			var request = _waiting[0];
			_waiting.RemoveAt( 0 );
			_starts[_nextStart] = now;
			_nextStart = (_nextStart + 1) % MostIn60;
			Start( request, now );
		}
	}

	// The MostIn60th start back is a minute old and the MostIn10th ten seconds old
	bool MayStart( double now )
	{
		return now - _starts[_nextStart] >= 60.0 && now - _starts[(_nextStart + MostIn60 - MostIn10) % MostIn60] >= 10.0;
	}

	static double[] NewStarts()
	{
		var starts = new double[MostIn60];
		for ( int i = 0; i < starts.Length; i++ ) starts[i] = -1000.0;
		return starts;
	}

	// Offline: everything but probes is answered "" now, without going out or waiting for its timeout (in the order sent)
	void Drop()
	{
		List<PicassoCloudRequest> dropped = null;
		for ( int i = 0; i < _flying.Count; i++ )
		{
			if ( _flying[i].Probe ) continue;
			if ( dropped is null ) dropped = new List<PicassoCloudRequest>();
			dropped.Add( _flying[i] );
		}
		for ( int i = 0; i < _waiting.Count; i++ )
		{
			if ( _waiting[i].Probe ) continue;
			if ( dropped is null ) dropped = new List<PicassoCloudRequest>();
			dropped.Add( _waiting[i] );
		}
		if ( dropped is null ) return;
		for ( int i = _flying.Count - 1; i >= 0; i-- )
			if ( !_flying[i].Probe ) _flying.RemoveAt( i );
		for ( int i = _waiting.Count - 1; i >= 0; i-- )
			if ( !_waiting[i].Probe ) _waiting.RemoveAt( i );
		foreach ( var request in dropped )
		{
			if ( request.Texture is not null && request.Texture.IsValid() ) request.Texture.Dispose();
			request.Texture = null;
			request.Done?.Invoke( "" );
		}
	}

	/// <summary>Drops everything waiting, on its way and being read, each answered "".</summary>
	public void Clear()
	{
		var all = new List<PicassoCloudRequest>();
		if ( _reading is not null ) all.Add( _reading );
		all.AddRange( _flying );
		all.AddRange( _waiting );
		_reading = null;
		_flying.Clear();
		_waiting.Clear();
		foreach ( var request in all )
		{
			if ( request.Texture is not null && request.Texture.IsValid() ) request.Texture.Dispose();
			request.Pixels = null;
			request.Data = null;
			request.Text = null;
			request.Done?.Invoke( "" );
		}
	}

	// Takes the answer's pixels and checks its framed length (before anything is allocated for it); false when it isn't one
	bool Begin( PicassoCloudRequest request )
	{
		var pixels = request.Texture.GetPixels( 0 );
		if ( pixels is null || pixels.Length < 2 ) return false;
		var length = _codec.FramedLength( pixels[0].r, pixels[0].g, pixels[0].b, pixels[1].r );
		if ( length < 0 || 4 + length > (long)pixels.Length * 3 ) return false;
		request.Pixels = pixels;
		request.Data = new byte[(int)(4 + length)];
		request.Copied = 0;
		request.Decoded = 4;
		request.Text = new System.Text.StringBuilder();
		_reading = request;
		return true;
	}

	// Copies, then decodes, up to budget bytes of the answer being read; hands it over once whole. Returns what's left.
	int ReadSome( int budget )
	{
		var request = _reading;
		var data = request.Data;
		var pixels = request.Pixels;
		// Red, green and blue of as many pixels as the length needs (whole pixels: Copied stays a multiple of 3)
		var at = request.Copied;
		var stop = Math.Min( data.Length, at + budget );
		while ( at < stop )
		{
			var pixel = pixels[at / 3];
			data[at++] = pixel.r;
			if ( at < data.Length ) data[at++] = pixel.g;
			if ( at < data.Length ) data[at++] = pixel.b;
		}
		budget -= at - request.Copied;
		request.Copied = at;
		if ( at < data.Length ) return 0;
		request.Pixels = null;
		// UTF-8 in parts that end before a character's first byte (never inside one)
		while ( budget > 0 && request.Decoded < data.Length )
		{
			var start = request.Decoded;
			var end = Math.Min( data.Length, start + budget );
			while ( end < data.Length && end > start && (data[end] & 0xC0) == 0x80 ) end--;
			// Too little budget left for the next character: the rest waits for the next frame
			if ( end == start && budget < 4 ) return 0;
			var part = end > start ? _codec.FromUtf8( data, start, end - start ) : null;
			if ( part is null )
			{
				Finish( request, "" );
				return 0;
			}
			request.Text.Append( part );
			budget -= end - start;
			request.Decoded = end;
		}
		if ( request.Decoded < data.Length ) return 0;
		Finish( request, request.Text.ToString() );
		return budget;
	}

	void Finish( PicassoCloudRequest request, string text )
	{
		_reading = null;
		request.Data = null;
		request.Text = null;
		request.Done?.Invoke( text );
	}

	void Start( PicassoCloudRequest request, double now )
	{
		// Signed: a random nonce. Unsigned public reads: the minute as the nonce (hex, 32 wide), so the same read repeats
		// one URL within the minute and the edge's cache (max-age 60) answers it
		var minute = (System.DateTime.UtcNow.Ticks - TicksAt1970) / 10000 / 60000;
		var nonce = request.Key is not null ? System.Guid.NewGuid().ToString( "N" ) : minute.ToString( "x" ).PadLeft( 32, '0' );
		var query = (request.Query == "" ? "" : request.Query + "&") + "n=" + nonce;
		if ( request.Key is not null )
		{
			query += "&t=" + (System.DateTime.UtcNow.Ticks - TicksAt1970) / 10000;
			query += "&sig=" + _codec.Hex( _hash.Hmac( request.Key, _codec.Utf8( request.Op + "?" + query ) ) );
		}
		var address = Url + "/v1/" + request.Op + "?" + query;
		if ( FaultCount > 0 && (request.Op == FaultOp || FaultOp == "*") )
		{
			FaultCount--;
			if ( FaultMode == 1 || FaultMode == 3 )
			{
				if ( FaultMode == 3 )
				{
					_backoff.Missed( now );
					Outcome?.Invoke( false );
				}
				request.Done?.Invoke( FaultMode == 1 ? "{\"Ok\":true}" : "" );
				return;
			}
			if ( FaultMode == 4 ) address = FaultPicture;
			else
			{
				var heard = request.Done;
				System.Action<string> lost = text => { if ( heard is not null ) heard( "" ); };
				request.Done = lost;
			}
		}
		request.Started = now;
		Texture texture = null;
		try
		{
			texture = Texture.Load( address );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso cloud workshop: couldn't ask {request.Op}: {e.Message}" );
		}
		if ( texture is null )
		{
			_backoff.Missed( now );
			Outcome?.Invoke( false );
			request.Done?.Invoke( "" );
			return;
		}
		request.Texture = texture;
		_flying.Add( request );
	}
}
