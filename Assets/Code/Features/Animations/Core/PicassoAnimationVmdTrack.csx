/// <summary>
/// One bone's keys in an MMD motion (<see cref="PicassoAnimationVmd"/>), in frame order: its move from rest, its turn
/// and the curves that lead into each key (MMD's four Bezier curves: X, Y, Z and the turn), sampled at whole frames
/// in order (<see cref="Sample"/>). Keys past the most frames read are dropped but the first, so the motion still
/// heads for it. For a leg's IK bone also when its IK is switched on or off. Engine-free.
/// </summary>
public sealed class PicassoAnimationVmdTrack
{
	public List<int> Frames { get; private set; } = new List<int>();
	public List<Vector3> Moves { get; private set; } = new List<Vector3>();
	public List<Rotation> Turns { get; private set; } = new List<Rotation>();
	/// <summary>Each key's 16 curve bytes: x1 of X, Y, Z and the turn, then their y1, x2, y2 (0 to 127).</summary>
	public List<byte[]> Curves { get; private set; } = new List<byte[]>();
	/// <summary>The move and turn <see cref="Sample"/> found.</summary>
	public Vector3 Move { get; private set; }
	public Rotation Turn { get; private set; } = Rotation.Identity;
	/// <summary>An IK bone's switches: frames where its IK went on or off.</summary>
	public List<int> Switches { get; private set; } = new List<int>();
	public List<bool> SwitchedOn { get; private set; } = new List<bool>();

	public int Count => Frames.Count;

	int _cursor;

	/// <summary>Adds a key, kept in frame order (a key on a frame already keyed replaces it); <paramref name="most"/> is the last frame read.</summary>
	public void Add( int frame, Vector3 move, Rotation turn, byte[] curve, int most )
	{
		var at = Frames.Count;
		while ( at > 0 && Frames[at - 1] > frame ) at--;
		if ( at > 0 && Frames[at - 1] == frame )
		{
			Moves[at - 1] = move;
			Turns[at - 1] = turn;
			Curves[at - 1] = curve;
			return;
		}
		// Past the end only the first: what the last frames head for
		if ( frame > most && at < Frames.Count ) RemoveAt( Frames.Count - 1 );
		else if ( frame > most && at > 0 && Frames[at - 1] > most ) return;
		Frames.Insert( at, frame );
		Moves.Insert( at, move );
		Turns.Insert( at, turn );
		Curves.Insert( at, curve );
	}

	void RemoveAt( int at )
	{
		Frames.RemoveAt( at );
		Moves.RemoveAt( at );
		Turns.RemoveAt( at );
		Curves.RemoveAt( at );
	}

	/// <summary>Adds an IK switch: on or off from <paramref name="frame"/> (in frame order).</summary>
	public void Switch( int frame, bool on )
	{
		var at = Switches.Count;
		while ( at > 0 && Switches[at - 1] > frame ) at--;
		if ( at > 0 && Switches[at - 1] == frame )
		{
			SwitchedOn[at - 1] = on;
			return;
		}
		Switches.Insert( at, frame );
		SwitchedOn.Insert( at, on );
	}

	/// <summary>Whether an IK bone's IK is on at <paramref name="frame"/> (on unless switched off).</summary>
	public bool On( int frame )
	{
		var on = true;
		for ( int i = 0; i < Switches.Count && Switches[i] <= frame; i++ ) on = SwitchedOn[i];
		return on;
	}

	/// <summary>
	/// The move and turn at <paramref name="frame"/> into <see cref="Move"/> and <see cref="Turn"/>: held before the
	/// first key and after the last, between keys along the curves of the key ahead. Frames are asked in order.
	/// </summary>
	public void Sample( int frame )
	{
		var count = Frames.Count;
		if ( count == 0 )
		{
			Move = Vector3.Zero;
			Turn = Rotation.Identity;
			return;
		}
		if ( _cursor > 0 && Frames[_cursor] > frame ) _cursor = 0;
		while ( _cursor + 1 < count && Frames[_cursor + 1] <= frame ) _cursor++;
		var from = _cursor;
		if ( Frames[from] >= frame || from + 1 >= count )
		{
			var held = Frames[from] > frame ? 0 : from;
			Move = Moves[held];
			Turn = Turns[held];
			return;
		}
		var to = from + 1;
		var t = (float)(frame - Frames[from]) / (Frames[to] - Frames[from]);
		var curve = Curves[to];
		var a = Moves[from];
		var b = Moves[to];
		Move = new Vector3( a.x + (b.x - a.x) * Curve( curve, 0, t ), a.y + (b.y - a.y) * Curve( curve, 1, t ), a.z + (b.z - a.z) * Curve( curve, 2, t ) );
		Turn = PicassoIkMath.Slerp( Turns[from], Turns[to], Curve( curve, 3, t ) );
	}

	/// <summary>
	/// How far along (0 to 1) channel <paramref name="channel"/> (0 X, 1 Y, 2 Z, 3 the turn) of <paramref name="curve"/>
	/// is at time <paramref name="t"/> (0 to 1): MMD's Bezier from (0, 0) to (1, 1) through (x1, y1) and (x2, y2) out of
	/// 127, solved for its x by halving; a straight one (x1 = y1, x2 = y2) at once.
	/// </summary>
	public static float Curve( byte[] curve, int channel, float t )
	{
		if ( curve is null || curve.Length < 16 ) return t;
		var x1 = curve[channel] / 127f;
		var y1 = curve[channel + 4] / 127f;
		var x2 = curve[channel + 8] / 127f;
		var y2 = curve[channel + 12] / 127f;
		if ( curve[channel] == curve[channel + 4] && curve[channel + 8] == curve[channel + 12] ) return t;
		var low = 0f;
		var high = 1f;
		var s = t;
		for ( int i = 0; i < 16; i++ )
		{
			s = (low + high) * 0.5f;
			if ( Bezier( x1, x2, s ) < t ) low = s;
			else high = s;
		}
		return Bezier( y1, y2, s );
	}

	static float Bezier( float p1, float p2, float s )
	{
		var r = 1f - s;
		return 3f * r * r * s * p1 + 3f * r * s * s * p2 + s * s * s;
	}
}
