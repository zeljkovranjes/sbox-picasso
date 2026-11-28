/// <summary>
/// A recorded trail (<c>Trail.Record( seconds )</c>): where a joint or anchor of the wearer was over its last
/// <see cref="Seconds"/>, newest first. <see cref="Record"/> is given the place each frame: a point is kept every
/// <see cref="Seconds"/> / (<see cref="PicassoFxCaps.RecordingMostPoints"/> - 1) seconds, and point 0 is always where
/// it is now. At most <see cref="PicassoFxCaps.RecordingMostPoints"/> points, at most
/// <see cref="PicassoFxCaps.RecordingMostSeconds"/>; a jump of <see cref="PicassoFxCaps.RecordingTeleport"/> starts it
/// again. A script rides it (<c>layer.Path = rec</c>), draws it as a ribbon (<c>rec.Width</c>) or emits along it
/// (<c>rec.Along( share )</c>). The arrays are made once: nothing is allocated per frame. Engine-free.
/// </summary>
public sealed class PicassoFxRecording
{
	const int Kept = PicassoFxCaps.RecordingMostPoints - 1;

	float[] _x = new float[Kept];
	float[] _y = new float[Kept];
	float[] _z = new float[Kept];
	float[] _times = new float[Kept];
	// The newest kept point's slot, and how many are kept
	int _newest = -1;
	int _kept;
	float _headX;
	float _headY;
	float _headZ;
	bool _hasHead;

	/// <summary>The recording's place in the effect (0 to 3).</summary>
	public int Index { get; set; }

	/// <summary>The joint or anchor it records; -1 for the effect's own joint.</summary>
	public int Joint { get; set; } = -1;

	/// <summary>How long it remembers (<see cref="PicassoFxCaps.RecordingLeastSeconds"/> to <see cref="PicassoFxCaps.RecordingMostSeconds"/>).</summary>
	public float Seconds { get; private set; } = 1f;

	/// <summary>Its ribbon's width at its newest end (inches, scaled with the body); 0 (unless set) draws no ribbon.</summary>
	public float Width { get; private set; }

	/// <summary>The ribbon's colour at its newest end, and at its oldest (fading out unless set).</summary>
	public Color Colour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public Color ColourEnd { get; set; } = new Color( 1f, 1f, 1f, 0f );
	public bool HasColourEnd { get; set; }

	/// <summary>Whether its ribbon is hidden.</summary>
	public bool Off { get; set; }

	/// <summary>How many points it has now: where the joint is, then the kept ones, newest first.</summary>
	public int Count => _hasHead ? _kept + 1 : 0;

	public void SetSeconds( float s ) => Seconds = Math.Clamp( float.IsFinite( s ) ? s : 1f, PicassoFxCaps.RecordingLeastSeconds, PicassoFxCaps.RecordingMostSeconds );
	public void SetWidth( float w ) => Width = Math.Clamp( float.IsFinite( w ) ? w : 0f, 0f, PicassoFxLayer.MaxWidth );

	/// <summary>Seconds between two kept points.</summary>
	public float Interval => Seconds / Kept;

	/// <summary>Forgets every point.</summary>
	public void Clear()
	{
		_newest = -1;
		_kept = 0;
		_hasHead = false;
	}

	/// <summary>The joint is at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) at <paramref name="now"/> (seconds): keeps a point when one is due and lets go of those older than <see cref="Seconds"/>.</summary>
	public void Record( float now, float x, float y, float z )
	{
		if ( !float.IsFinite( now ) || !float.IsFinite( x ) || !float.IsFinite( y ) || !float.IsFinite( z ) ) return;
		// Time went back (a new run's clock) or a teleport: start again
		if ( _kept > 0 && now < _times[_newest] ) Clear();
		if ( _hasHead )
		{
			var dx = x - _headX;
			var dy = y - _headY;
			var dz = z - _headZ;
			if ( dx * dx + dy * dy + dz * dz > PicassoFxCaps.RecordingTeleport * PicassoFxCaps.RecordingTeleport ) Clear();
		}
		_headX = x;
		_headY = y;
		_headZ = z;
		_hasHead = true;

		if ( _kept == 0 || now - _times[_newest] >= Interval )
		{
			_newest = (_newest + 1) % Kept;
			_x[_newest] = x;
			_y[_newest] = y;
			_z[_newest] = z;
			_times[_newest] = now;
			if ( _kept < Kept ) _kept++;
		}

		// The oldest go once they are older than Seconds
		while ( _kept > 0 && now - _times[Slot( _kept - 1 )] > Seconds ) _kept--;
	}

	// The slot of kept point i (0 the newest)
	int Slot( int i ) => ((_newest - i) % Kept + Kept) % Kept;

	/// <summary>Point <paramref name="i"/>: 0 where the joint is now, then the kept points, newest first (held to the points it has).</summary>
	public Vector3 Point( int i )
	{
		if ( !_hasHead ) return Vector3.Zero;
		if ( i <= 0 || _kept == 0 ) return new Vector3( _headX, _headY, _headZ );
		var s = Slot( Math.Min( i, _kept ) - 1 );
		return new Vector3( _x[s], _y[s], _z[s] );
	}

	/// <summary>The place <paramref name="share"/> of the way along it: 0 where the joint is now, 1 its oldest point (held to 0..1).</summary>
	public Vector3 Along( float share )
	{
		var count = Count;
		if ( count < 2 ) return Point( 0 );
		share = float.IsFinite( share ) ? Math.Clamp( share, 0f, 1f ) : 0f;
		var along = share * (count - 1);
		var a = Math.Min( (int)along, count - 2 );
		var f = along - a;
		var pa = Point( a );
		var pb = Point( a + 1 );
		return pa + (pb - pa) * f;
	}
}
