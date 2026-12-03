/// <summary>
/// One bone's keys in an animation (<see cref="PicassoAnimationClip"/>): times in seconds, rising, and at each the
/// bone's turn from where it rests on its parent, or (the pelvis's move track) its travel in inches, or (a face track,
/// <see cref="PicassoAnimationFaces"/>) the shape's amount, 0 to 1, or (an eye track) an eye field's values
/// (<see cref="PicassoEyeFields"/>; the eye's look: left and up in degrees). Sampled with a blend between the two keys
/// around a time, eased when the clip is smooth or as the track's own <see cref="Ease"/> says; a looping clip blends
/// its last key into its first across the loop, and a track that <see cref="Repeat"/>s loops on its own. Engine-free;
/// sampling allocates nothing.
/// </summary>
public sealed class PicassoAnimationTrack
{
	/// <summary>The bone (<see cref="PicassoAnimationBones"/>), or -1 for the pelvis's move and face tracks.</summary>
	public int Bone { get; set; } = -1;

	/// <summary>The face shape (<see cref="PicassoAnimationFaces"/>) for a face track, else -1.</summary>
	public int Face { get; set; } = -1;

	/// <summary>The eye field (<see cref="PicassoEyeFields"/>) for an eye track, else -1.</summary>
	public int Eye { get; set; } = -1;

	/// <summary>The eyes' look (left and up, degrees), an eye track of Animations' own.</summary>
	public bool Look { get; set; }

	/// <summary>The design an eye blend track blends towards ("" for none).</summary>
	public string Design { get; set; } = "";

	/// <summary>Numbers per key of an eye track (1 to 3; a colour is 3).</summary>
	public int Arity { get; set; } = 1;

	/// <summary>Easings: the clip's (smooth or even), or the track's own.</summary>
	public const int EaseClip = -1;
	public const int EaseLinear = 0;
	public const int EaseSmooth = 1;
	public const int EaseIn = 2;
	public const int EaseOut = 3;
	public const int EaseStep = 4;

	/// <summary>How it blends between keys (<see cref="EaseClip"/>...).</summary>
	public int Ease { get; set; } = EaseClip;

	/// <summary>Seconds after which it starts over on its own (0: it follows the clip).</summary>
	public float Repeat { get; set; }

	/// <summary>The code line its first key was on (for mistakes found later).</summary>
	public int Line { get; set; }

	public List<float> Times { get; set; } = new List<float>();
	public List<Rotation> Turns { get; set; } = new List<Rotation>();
	public List<Vector3> Moves { get; set; } = new List<Vector3>();
	public List<float> Amounts { get; set; } = new List<float>();
	/// <summary>An eye track's numbers, <see cref="Arity"/> per key.</summary>
	public List<float> Values { get; set; } = new List<float>();

	public int Count => Times.Count;

	public bool IsMove => Bone < 0 && Face < 0 && !IsEye;

	public bool IsEye => Eye >= 0 || Look;

	public bool IsFace => Face >= 0;

	// The last Segment: the keys around a time and how far from the first to the second
	int _a;
	int _b;
	float _f;

	/// <summary>The turn at <paramref name="t"/> seconds into a clip <paramref name="length"/> long.</summary>
	public Rotation TurnAt( float t, float length, bool loop, bool smooth )
	{
		if ( Turns.Count == 0 ) return Rotation.Identity;
		Segment( t, length, loop, smooth );
		if ( _a == _b || _f <= 0f ) return Turns[_a];
		return PicassoIkMath.Normalize( PicassoIkMath.Slerp( Turns[_a], Turns[_b], _f ) );
	}

	/// <summary>The move at <paramref name="t"/> seconds into a clip <paramref name="length"/> long.</summary>
	public Vector3 MoveAt( float t, float length, bool loop, bool smooth )
	{
		if ( Moves.Count == 0 ) return Vector3.Zero;
		Segment( t, length, loop, smooth );
		if ( _a == _b || _f <= 0f ) return Moves[_a];
		return Moves[_a] + (Moves[_b] - Moves[_a]) * _f;
	}

	/// <summary>The face amount at <paramref name="t"/> seconds into a clip <paramref name="length"/> long.</summary>
	public float AmountAt( float t, float length, bool loop, bool smooth )
	{
		if ( Amounts.Count == 0 ) return 0f;
		Segment( t, length, loop, smooth );
		if ( _a == _b || _f <= 0f ) return Amounts[_a];
		return Amounts[_a] + (Amounts[_b] - Amounts[_a]) * _f;
	}

	/// <summary>An eye track's numbers at <paramref name="t"/> into <paramref name="into"/> from <paramref name="at"/>.</summary>
	public void ValuesAt( float t, float length, bool loop, bool smooth, float[] into, int at )
	{
		var n = Arity;
		if ( Values.Count < n ) return;
		Segment( t, length, loop, smooth );
		var a = _a * n;
		var b = _b * n;
		for ( int k = 0; k < n; k++ )
		{
			var va = Values[a + k];
			into[at + k] = _a == _b || _f <= 0f ? va : va + (Values[b + k] - va) * _f;
		}
	}

	// Sets _a, _b and _f for time t (a track that repeats: its own time, round its own loop)
	void Segment( float t, float length, bool loop, bool smooth )
	{
		if ( Repeat > 0f )
		{
			t %= Repeat;
			if ( t < 0f ) t += Repeat;
			length = Repeat;
			loop = true;
		}
		var count = Times.Count;
		var last = count - 1;
		if ( count == 1 )
		{
			_a = 0;
			_b = 0;
			_f = 0f;
			return;
		}
		var first = Times[0];
		var end = Times[last];
		// Before the first key or after the last: held, or across the loop from the last key to the first
		if ( t < first || t >= end )
		{
			var gap = length - end + first;
			if ( !loop || gap <= 0.0001f )
			{
				_a = t < first ? 0 : last;
				_b = _a;
				_f = 0f;
				return;
			}
			var into = t >= end ? t - end : t + length - end;
			_a = last;
			_b = 0;
			_f = Eased( Math.Clamp( into / gap, 0f, 1f ), smooth );
			return;
		}
		// The last key at or before t, by halves
		var low = 0;
		var high = last;
		while ( high - low > 1 )
		{
			var mid = (low + high) / 2;
			if ( Times[mid] <= t ) low = mid;
			else high = mid;
		}
		_a = low;
		_b = low + 1;
		var span = Times[_b] - Times[_a];
		_f = span <= 0f ? 0f : Eased( Math.Clamp( (t - Times[_a]) / span, 0f, 1f ), smooth );
	}

	float Eased( float f, bool smooth )
	{
		var mode = Ease == EaseClip ? (smooth ? EaseSmooth : EaseLinear) : Ease;
		if ( mode == EaseSmooth ) return f * f * (3f - 2f * f);
		if ( mode == EaseIn ) return f * f;
		if ( mode == EaseOut ) return 1f - (1f - f) * (1f - f);
		if ( mode == EaseStep ) return f >= 1f ? 1f : 0f;
		return f;
	}
}
