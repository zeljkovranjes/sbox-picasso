/// <summary>
/// Every item paint canvas in use (<see cref="PicassoItemCanvas"/>), shared by content: a canvas is kept by its shape,
/// its parts and their strokes (<see cref="KeyOf"/>), so a world model and its first-person model, or two players with
/// the same paint, draw from one picture. Each frame (<see cref="Tick"/>) it draws part masks, plays strokes back
/// within a budget of texels, uploads what changed, and lets canvases nobody has used for a while go.
/// </summary>
public sealed class PicassoItemCanvases
{
	// Texels touched by play-back a frame, across every canvas (a few hundred thousand instructions)
	const float TexelsPerFrame = 24000f;
	const float KeepUnusedSeconds = 20f;
	const int MostUnused = 24;
	// A canvas let go this recently stays a moment: copies destroyed this frame may still draw its picture
	const float ReleaseGraceSeconds = 1f;

	Dictionary<string, PicassoItemCanvas> _canvases = new Dictionary<string, PicassoItemCanvas>();
	List<PicassoItemCanvas> _all = new List<PicassoItemCanvas>();
	// Canvases made so far: each gets the next number as its id (script objects can't be compared)
	int _made;

	public PicassoItemPaintMasks Masks { get; private set; } = new PicassoItemPaintMasks();

	/// <summary>How many canvases are kept (for checks).</summary>
	public int Count => _all.Count;

	// Canvases being painted on now, by shape path and part name: shown on that part whatever its strokes say
	Dictionary<string, PicassoItemCanvas> _live = new Dictionary<string, PicassoItemCanvas>();

	/// <summary>Goes up whenever a part starts or stops being painted live (overlays then show again).</summary>
	public int LiveVersion { get; private set; }

	/// <summary>The canvas being painted on part <paramref name="part"/> of <paramref name="shape"/>, or null.</summary>
	public PicassoItemCanvas LiveOf( PicassoItemShape shape, string part )
	{
		var key = shape.Path + "#" + part;
		return _live.ContainsKey( key ) ? _live[key] : null;
	}

	/// <summary>Whether anything is being painted live now.</summary>
	public bool Painting => _live.Count > 0;

	/// <summary>Whether any part of <paramref name="shape"/> is being painted live now.</summary>
	public bool HasLive( PicassoItemShape shape )
	{
		if ( shape is null || _live.Count == 0 ) return false;
		var start = shape.Path + "#";
		foreach ( var key in _live.Keys )
			if ( key.StartsWith( start ) ) return true;
		return false;
	}

	/// <summary>Shows <paramref name="canvas"/> on part <paramref name="part"/> of <paramref name="shape"/> while it is painted (null: no longer).</summary>
	public void SetLive( PicassoItemShape shape, string part, PicassoItemCanvas canvas )
	{
		var key = shape.Path + "#" + part;
		if ( canvas is null ) _live.Remove( key );
		else _live[key] = canvas;
		LiveVersion++;
	}

	/// <summary>A new canvas on <paramref name="shape"/> filed nowhere yet (a live copy), used by one: give it back with <see cref="Release"/>.</summary>
	public PicassoItemCanvas Fresh( PicassoItemShape shape )
	{
		var canvas = new PicassoItemCanvas( "live#" + (_made + 1), shape );
		canvas.Id = ++_made;
		canvas.Users = 1;
		canvas.Laid = true;
		_all.Add( canvas );
		return canvas;
	}

	/// <summary>
	/// The key of a canvas showing <paramref name="strokes"/> on part <paramref name="part"/> of
	/// <paramref name="shape"/>: the shape's path, the part, and the strokes' content.
	/// </summary>
	public static string KeyOf( PicassoItemShape shape, string part, List<PicassoItemPaintStroke> strokes ) => shape.Path + "#" + part + "#" + Content( strokes ).Md5();

	/// <summary>The strokes as one text (what a canvas key is made from).</summary>
	public static string Content( List<PicassoItemPaintStroke> strokes )
	{
		var text = new System.Text.StringBuilder();
		foreach ( var stroke in strokes )
		{
			text.Append( stroke.Tool ).Append( '|' ).Append( stroke.Colour ).Append( '|' ).Append( (int)MathF.Round( stroke.Softness * 1000f ) )
				.Append( '|' ).Append( stroke.Seed ).Append( '|' ).Append( stroke.Points );
			// A stroke edited after painting (finish, opacity, width) lays differently: its own key
			if ( stroke.Edited || stroke.Part != 0 )
				text.Append( '|' ).Append( stroke.Finish ).Append( '|' ).Append( (int)MathF.Round( stroke.Opacity * 1000f ) ).Append( '|' ).Append( (int)MathF.Round( stroke.Scale * 1000f ) ).Append( '|' ).Append( stroke.Part );
			text.Append( ';' );
		}
		return text.ToString();
	}

	/// <summary>The canvas called <paramref name="key"/> if there is one, used by one more (give it back with <see cref="Release"/>).</summary>
	public PicassoItemCanvas Find( string key )
	{
		if ( !_canvases.ContainsKey( key ) ) return null;
		var canvas = _canvases[key];
		canvas.Users++;
		return canvas;
	}

	/// <summary>
	/// A canvas called <paramref name="key"/> on <paramref name="shape"/>, used by one more (give it back with
	/// <see cref="Release"/>): the one there is, or a new one laying nothing yet (give it its strokes with
	/// <see cref="PicassoItemCanvas.Lay"/> while <see cref="PicassoItemCanvas.Laid"/> is false).
	/// </summary>
	public PicassoItemCanvas Acquire( string key, PicassoItemShape shape )
	{
		var found = Find( key );
		if ( found is not null ) return found;
		var canvas = new PicassoItemCanvas( key, shape );
		canvas.Id = ++_made;
		canvas.Users = 1;
		_canvases[key] = canvas;
		_all.Add( canvas );
		return canvas;
	}

	/// <summary>One user less of <paramref name="canvas"/> (null: nothing).</summary>
	public void Release( PicassoItemCanvas canvas )
	{
		if ( canvas is null ) return;
		canvas.Users = Math.Max( 0, canvas.Users - 1 );
		canvas.LastUsed = RealTime.Now;
	}

	/// <summary>
	/// Files <paramref name="canvas"/> under <paramref name="key"/> (its strokes changed as it was painted live: what
	/// it shows is what that key's strokes lay); a canvas there before goes once nothing uses it.
	/// </summary>
	public void Rekey( PicassoItemCanvas canvas, string key )
	{
		if ( canvas is null || canvas.Key == key ) return;
		if ( _canvases.ContainsKey( canvas.Key ) && _canvases[canvas.Key].Id == canvas.Id ) _canvases.Remove( canvas.Key );
		// Another canvas filed under key stays with its users, filed nowhere, and goes once they let it go
		canvas.Key = key;
		_canvases[key] = canvas;
	}

	/// <summary>A frame's work: masks, play-back, uploads, letting old canvases go.</summary>
	public void Tick()
	{
		Masks.Step();
		var left = TexelsPerFrame;
		var unused = 0;
		for ( int i = _all.Count - 1; i >= 0; i-- )
		{
			var canvas = _all[i];
			if ( left > 0f && !canvas.Ready ) left -= canvas.Step( left, Masks );
			canvas.Upload();
			if ( canvas.Users > 0 ) continue;
			unused++;
			var idle = RealTime.Now - canvas.LastUsed;
			if ( idle > KeepUnusedSeconds || (unused > MostUnused && idle > ReleaseGraceSeconds) ) Drop( i );
		}
	}

	void Drop( int index )
	{
		var canvas = _all[index];
		_all.RemoveAt( index );
		if ( _canvases.ContainsKey( canvas.Key ) && _canvases[canvas.Key].Id == canvas.Id ) _canvases.Remove( canvas.Key );
		canvas.Dispose();
	}
}
