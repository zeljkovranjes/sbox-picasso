/// <summary>
/// A custom animation as read from its code (<see cref="PicassoAnimationCode"/>): its name, length, whether it loops,
/// its speed, whether keys ease (smooth) and whether the pelvis travels, one track per humanoid bone that moves
/// (<see cref="PicassoAnimationBones"/>) and the pelvis's move. A bone's turns are from where it rests on its parent,
/// about the character's own axes (forward X, left Y, up Z); <see cref="Sample"/> chains them from the pelvis out into
/// model-space turns from the rest pose, the shape posing uses. Engine-free; sampling allocates nothing.
/// </summary>
public sealed class PicassoAnimationClip
{
	public string Name { get; set; } = "Untitled";
	/// <summary>Seconds it lasts (0: one held pose).</summary>
	public float Seconds { get; set; }
	public bool Loop { get; set; } = true;
	public float Speed { get; set; } = 1f;
	/// <summary>Keys ease in and out of each other (else they blend evenly, as mocap wants).</summary>
	public bool Smooth { get; set; }
	/// <summary>The pelvis travels as its move track says; else its sideways drift over the whole clip is taken out, so it plays on the spot.</summary>
	public bool Travel { get; set; }

	/// <summary>One track per bone (null where the bone doesn't move: it rides its parent).</summary>
	public PicassoAnimationTrack[] Bones { get; set; } = new PicassoAnimationTrack[PicassoAnimationBones.Count];

	/// <summary>The pelvis's move in inches (forward, left, up from where it stands), or null.</summary>
	public PicassoAnimationTrack Move { get; set; }

	/// <summary>The eye tracks: fields of the eye drawing (<see cref="PicassoEyeFields"/>), blends towards designs, and the look.</summary>
	public List<PicassoAnimationTrack> Eyes { get; set; } = new List<PicassoAnimationTrack>();

	/// <summary>One track per face shape (<see cref="PicassoAnimationFaces"/>), null where the face doesn't change.</summary>
	public PicassoAnimationTrack[] Faces { get; set; } = new PicassoAnimationTrack[PicassoAnimationFaces.Count];

	/// <summary>Mistakes found reading it (line and message); none when it plays.</summary>
	public List<PicassoFxError> Errors { get; set; } = new List<PicassoFxError>();

	public bool IsGood => Errors.Count == 0;

	public PicassoFxError FirstError() => Errors.Count == 0 ? null : Errors[0];

	/// <summary>The pelvis's move at the last <see cref="Sample"/>, inches in model space.</summary>
	public Vector3 Root { get; private set; }

	/// <summary>How many keys it has, every track together.</summary>
	public int KeyCount
	{
		get
		{
			var keys = Move is null ? 0 : Move.Count;
			for ( int i = 0; i < Bones.Length; i++ )
				if ( Bones[i] is not null ) keys += Bones[i].Count;
			for ( int i = 0; i < Faces.Length; i++ )
				if ( Faces[i] is not null ) keys += Faces[i].Count;
			for ( int i = 0; i < Eyes.Count; i++ ) keys += Eyes[i].Count;
			return keys;
		}
	}

	/// <summary>How many bones move.</summary>
	public int BoneCount
	{
		get
		{
			var bones = 0;
			for ( int i = 0; i < Bones.Length; i++ )
				if ( Bones[i] is not null && Bones[i].Count > 0 ) bones++;
			return bones;
		}
	}

	/// <summary>How many face shapes change.</summary>
	public int FaceCount
	{
		get
		{
			var faces = 0;
			for ( int i = 0; i < Faces.Length; i++ )
				if ( Faces[i] is not null && Faces[i].Count > 0 ) faces++;
			return faces;
		}
	}

	/// <summary>
	/// Each face shape's amount <paramref name="seconds"/> into the clip (see <see cref="TimeAt"/>) into
	/// <paramref name="amounts"/> (<see cref="PicassoAnimationFaces.Count"/> long), 0 where it has no track.
	/// </summary>
	public void SampleFaces( float seconds, float[] amounts )
	{
		var t = TimeAt( seconds );
		for ( int i = 0; i < PicassoAnimationFaces.Count; i++ )
		{
			var track = Faces[i];
			amounts[i] = track is null || track.Count == 0 ? 0f : Math.Clamp( track.AmountAt( t, Seconds, Loop, Smooth ), 0f, 1f );
		}
	}

	/// <summary>Eye track <paramref name="track"/>'s numbers <paramref name="seconds"/> into the clip, into <paramref name="into"/> from <paramref name="at"/>.</summary>
	public void SampleEye( int track, float seconds, float[] into, int at )
	{
		var eye = Eyes[track];
		if ( eye.Count == 0 ) return;
		eye.ValuesAt( TimeAt( seconds ), Seconds, Loop, Smooth, into, at );
	}

	/// <summary><paramref name="seconds"/> of play as a time in the clip: round again while it loops, else held at its end.</summary>
	public float TimeAt( float seconds )
	{
		if ( Seconds <= 0f ) return 0f;
		if ( !Loop ) return Math.Clamp( seconds, 0f, Seconds );
		var t = seconds % Seconds;
		return t < 0f ? t + Seconds : t;
	}

	/// <summary>
	/// The pose <paramref name="seconds"/> into the clip (see <see cref="TimeAt"/>): each humanoid bone's model-space
	/// turn from the rest pose into <paramref name="turns"/> (<see cref="PicassoAnimationBones.Count"/> long), parents
	/// before children, and the pelvis's move into <see cref="Root"/>.
	/// </summary>
	public void Sample( float seconds, Rotation[] turns )
	{
		var t = TimeAt( seconds );
		for ( int i = 0; i < PicassoAnimationBones.Count; i++ )
		{
			var track = Bones[i];
			var local = track is null || track.Count == 0 ? Rotation.Identity : track.TurnAt( t, Seconds, Loop, Smooth );
			var parent = PicassoAnimationBones.ParentOf( i );
			turns[i] = parent < 0 ? local : turns[parent] * local;
		}
		Root = RootAt( t );
	}

	Vector3 RootAt( float t )
	{
		if ( Move is null || Move.Count == 0 ) return Vector3.Zero;
		var move = Move.MoveAt( t, Seconds, Loop, Smooth );
		var start = Move.Moves[0];
		// From where it stands: the first key's place along the ground is the start
		move = new Vector3( move.x - start.x, move.y - start.y, move.z );
		if ( Travel || Seconds <= 0f ) return move;
		// On the spot: the drift from start to end, spread evenly over the clip, taken out
		var end = Move.MoveAt( Seconds, Seconds, false, Smooth );
		var share = t / Seconds;
		return new Vector3( move.x - (end.x - start.x) * share, move.y - (end.y - start.y) * share, move.z );
	}
}
