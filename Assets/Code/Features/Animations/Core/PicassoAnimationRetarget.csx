/// <summary>
/// Makes a pasted mocap (<see cref="PicassoAnimationSource"/>) Picasso animation code, for any humanoid skeleton the
/// armature reading knows (<see cref="PicassoArmature"/>: Mixamo, Unreal's mannequin, Unity's humanoid, ActorCore and
/// Character Creator, VRM, CMU, Valve's biped, Blender's, the citizen):
/// - its 22 humanoid bones by role, and the file's own axes (Y up or Z up, any facing) found from the rest pose: up
///   from the pelvis to the head, left from the right shoulder and hip to the left ones;
/// - each bone's turn from its rest in the file, put in the character's axes and lined up limb by limb with the
///   target's rest (<see cref="PicassoAnimationRest"/>: the citizen's), so a T-pose's take plays right on an A-pose;
///   then made relative to its parent bone, the way the code writes it;
/// - the pelvis's travel from its first place, its height above the take's floor (the lowest the ankles go), scaled
///   by the two skeletons' hip heights;
/// - a take's face (an MMD motion's morphs, <see cref="PicassoAnimationSource.Faces"/>) as face tracks;
/// - each track thinned where its motion is even (keys kept by how far the motion strays from a straight blend), as
///   little as it takes to fit <see cref="PicassoAnimationLimits.MostCode"/>.
/// Spread over calls (<see cref="Step"/>). Engine-free.
/// </summary>
public sealed class PicassoAnimationRetarget
{
	const int FramesPerStep = 15;
	// Work (blends checked) thinning tracks may do in one Step
	const int ThinPerStep = 1500;
	// About how many characters one written key takes (a tab, a time and three turns), for the size estimate
	const int KeyCharacters = 20;
	// Below this many degrees (inches for the move) a stray is never worth a key
	const float LeastStray = 0.15f;
	const float Never = 100000f;
	// Below this a face amount's stray is never worth a key
	const float LeastAmount = 0.005f;
	// About how many characters one written face key takes (a tab, a time and an amount)
	const int FaceKeyCharacters = 11;
	// The bones, the move, then the face shapes
	const int Tracks = PicassoAnimationBones.Count + 1 + PicassoAnimationFaces.Count;
	const int FirstFace = PicassoAnimationBones.Count + 1;

	public string Error { get; private set; } = "";
	public bool Done { get; private set; }
	public float Progress { get; private set; }
	/// <summary>The code made.</summary>
	public string Code { get; private set; } = "";
	/// <summary>The made code read back.</summary>
	public PicassoAnimationClip Clip { get; private set; }
	/// <summary>The skeleton it read as ("Mixamo", "Unreal", "ActorCore"...; "" when unsure).</summary>
	public string Skeleton { get; private set; } = "";
	/// <summary>How many of the 22 bones were found.</summary>
	public int Found { get; private set; }
	/// <summary>The steps it took (checks).</summary>
	public int Steps { get; private set; }

	PicassoAnimationSource _source;
	PicassoAnimationRest _onto;
	string _name;
	int _phase;
	int _frame;
	int[] _roles = new int[PicassoAnimationBones.Count];
	bool[] _needed;
	Rotation[] _restRotations;
	Vector3[] _restPositions;
	Rotation[] _rotations;
	Vector3[] _positions;
	float[] _scales;
	Rotation _toCharacter;
	Rotation _fromCharacter;
	Rotation[] _align = new Rotation[PicassoAnimationBones.Count];
	Rotation[] _canon = new Rotation[PicassoAnimationBones.Count];
	float _scale = 1f;
	float _hipHeight;
	float _floor = Never;

	// Frame × bone turns on their parents; the pelvis's place per frame (character axes, file units); then moves (inches)
	Rotation[] _locals;
	Vector3[] _pelvis;
	Vector3[] _moves;
	// Per track: each frame's worth as a key (degrees or inches it would stray without it)
	float[] _worth;
	// Each frame's time as the code writes it; per bone, the most it strays from its first turn and from rest
	float[] _times;
	float[] _fromFirst;
	float[] _fromRest;
	int _track;
	List<int> _starts = new List<int>();
	List<int> _ends = new List<int>();
	List<float> _caps = new List<float>();
	int _pass;

	// Thinning passes: degrees a turn may stray, decimals turns are written with, inches a move may stray
	float[] _degrees = new float[] { 0.25f, 0.5f, 1f, 2f, 3.5f, 6f };
	int[] _decimals = new int[] { 1, 1, 0, 0, 0, 0 };
	float[] _inches = new float[] { 0.1f, 0.2f, 0.3f, 0.5f, 1f, 2f };
	float[] _amounts = new float[] { 0.01f, 0.02f, 0.03f, 0.05f, 0.08f, 0.12f };

	public PicassoAnimationRetarget( PicassoAnimationSource source, PicassoAnimationRest onto, string name )
	{
		_source = source;
		_onto = onto ?? PicassoAnimationRest.Standard();
		_name = string.IsNullOrWhiteSpace( name ) ? "Imported animation" : name;
	}

	public bool Step()
	{
		if ( Done ) return true;
		Steps++;
		if ( _phase == 0 ) Start();
		else if ( _phase == 1 ) Frames();
		else if ( _phase == 2 ) Thin();
		else if ( _phase == 3 ) Write();
		else Check();
		if ( Error != "" ) Done = true;
		return Done;
	}

	// ------------------------------------------------------------------ the skeleton

	void Start()
	{
		var names = _source.Names;
		var count = names.Count;
		if ( _source.Frames == 0 )
		{
			Error = "It has no frames";
			return;
		}
		var armature = PicassoArmature.Read( names, _source.Parents, null, null, null );
		// An MMD motion's joints carry Mixamo's names (Picasso named them): its note says MMD alone
		Skeleton = _source.Format == PicassoAnimationImport.Vmd ? "" : FamilyOf( names );
		if ( armature.Kind != PicassoModelKind.Human )
		{
			Error = "Picasso found no human skeleton in it (" + armature.Reason.ToLowerInvariant() + "): it needs a pelvis, a spine, a head, both arms and both legs, named as Mixamo, Unreal, Unity, ActorCore, VRM or CMU name them";
			return;
		}
		Found = 0;
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			var role = PicassoAnimationBones.NameOf( b );
			_roles[b] = armature.Roles.ContainsKey( role ) ? names.IndexOf( armature.Roles[role] ) : -1;
			if ( _roles[b] >= 0 ) Found++;
		}
		// A neck the armature passed over (Character Creator's NeckTwist01): the first bone named neck above the head
		if ( _roles[PicassoAnimationBones.Neck] < 0 && _roles[PicassoAnimationBones.Head] >= 0 )
		{
			var at = _source.Parents[_roles[PicassoAnimationBones.Head]];
			for ( int guard = 0; guard < 8 && at >= 0 && at != _roles[PicassoAnimationBones.Spine2]; guard++ )
			{
				if ( names[at].ToLowerInvariant().Contains( "neck" ) )
				{
					_roles[PicassoAnimationBones.Neck] = at;
					Found++;
				}
				at = _source.Parents[at];
			}
		}

		_needed = new bool[count];
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
			for ( int at = _roles[b], guard = 0; at >= 0 && guard < 1000 && !_needed[at]; guard++ )
			{
				_needed[at] = true;
				at = _source.Parents[at];
			}
		_restRotations = new Rotation[count];
		_restPositions = new Vector3[count];
		_rotations = new Rotation[count];
		_positions = new Vector3[count];
		_scales = new float[count];
		_source.Solve( -1, _needed, _restRotations, _restPositions, _scales );

		// The file's axes, from the rest pose
		var pelvis = _roles[PicassoAnimationBones.Pelvis];
		var head = _roles[PicassoAnimationBones.Head];
		var up = _restPositions[head] - _restPositions[pelvis];
		var left = Between( PicassoAnimationBones.UpperArmR, PicassoAnimationBones.UpperArmL ) + Between( PicassoAnimationBones.ThighR, PicassoAnimationBones.ThighL );
		if ( up.Length < 0.000001f )
		{
			Error = "Its head rests where its pelvis does: Picasso can't tell which way is up";
			return;
		}
		up = up.Normal;
		left = left - up * Vector3.Dot( left, up );
		if ( left.Length < 0.000001f )
		{
			Error = "Its left and right rest in the same place: Picasso can't tell which way it faces";
			return;
		}
		left = left.Normal;
		var forward = Vector3.Cross( left, up );
		_fromCharacter = Rotation.LookAt( forward, up );
		_toCharacter = _fromCharacter.Inverse;

		// Hip height above the ankles; without ankles, twice the height above the knees
		var hip = _restPositions[pelvis];
		_hipHeight = Has( PicassoAnimationBones.AnkleL, PicassoAnimationBones.AnkleR ) ? Vector3.Dot( hip - Middle( PicassoAnimationBones.AnkleL, PicassoAnimationBones.AnkleR ), up )
			: Has( PicassoAnimationBones.CalfL, PicassoAnimationBones.CalfR ) ? 2f * Vector3.Dot( hip - Middle( PicassoAnimationBones.CalfL, PicassoAnimationBones.CalfR ), up ) : 0f;
		var target = _onto.Height;
		_scale = _hipHeight > 0.000001f && target > 0f ? target / _hipHeight : 1f;

		// Limbs lined up with the target's rest
		for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
		{
			_align[b] = Rotation.Identity;
			var from = PicassoAnimationBones.AlignFrom( b );
			var aim = PicassoAnimationBones.AimOf( from );
			if ( aim < 0 || _roles[from] < 0 || _roles[aim] < 0 ) continue;
			var mine = _toCharacter * (_restPositions[_roles[aim]] - _restPositions[_roles[from]]);
			var theirs = _onto.Direction( b );
			if ( mine.Length < 0.000001f || theirs.Length < 0.5f ) continue;
			_align[b] = PicassoIkMath.Between( theirs, mine.Normal );
		}

		var frames = _source.Frames;
		_locals = new Rotation[frames * PicassoAnimationBones.Count];
		_pelvis = new Vector3[frames];
		_moves = new Vector3[frames];
		_worth = new float[frames * Tracks];
		_times = new float[frames];
		_fromFirst = new float[PicassoAnimationBones.Count];
		_fromRest = new float[PicassoAnimationBones.Count];
		_phase = 1;
	}

	Vector3 Between( int from, int to )
	{
		var a = _roles[from];
		var b = _roles[to];
		return a < 0 || b < 0 ? Vector3.Zero : _restPositions[b] - _restPositions[a];
	}

	bool Has( int a, int b ) => _roles[a] >= 0 || _roles[b] >= 0;

	// The rest place between two bones (one alone when the other is missing)
	Vector3 Middle( int a, int b )
	{
		var ra = _roles[a];
		var rb = _roles[b];
		if ( ra < 0 ) return rb < 0 ? Vector3.Zero : _restPositions[rb];
		if ( rb < 0 ) return _restPositions[ra];
		return (_restPositions[ra] + _restPositions[rb]) * 0.5f;
	}

	// ------------------------------------------------------------------ frames

	void Frames()
	{
		var frames = _source.Frames;
		var pelvis = _roles[PicassoAnimationBones.Pelvis];
		for ( int step = 0; step < FramesPerStep && _frame < frames; step++ )
		{
			var f = _frame;
			_source.Solve( f, _needed, _rotations, _positions, _scales );
			for ( int b = 0; b < PicassoAnimationBones.Count; b++ )
			{
				var j = _roles[b];
				var parent = PicassoAnimationBones.ParentOf( b );
				Rotation local;
				if ( j < 0 )
				{
					_canon[b] = parent < 0 ? Rotation.Identity : _canon[parent];
					local = Rotation.Identity;
				}
				else
				{
					var turn = _rotations[j] * _restRotations[j].Inverse;
					_canon[b] = PicassoIkMath.Normalize( _toCharacter * turn * _fromCharacter * _align[b] );
					local = parent < 0 ? _canon[b] : _canon[parent].Inverse * _canon[b];
				}
				_locals[f * PicassoAnimationBones.Count + b] = PicassoIkMath.Normalize( local );
				// How far each bone ever strays from its first turn and from rest (whether it is written at all)
				var made = _locals[f * PicassoAnimationBones.Count + b];
				_fromFirst[b] = MathF.Max( _fromFirst[b], Degrees( made, _locals[b] ) );
				_fromRest[b] = MathF.Max( _fromRest[b], Degrees( made, Rotation.Identity ) );
			}
			_pelvis[f] = _toCharacter * _positions[pelvis];
			_times[f] = TimeOf( f );
			Floor( PicassoAnimationBones.AnkleL );
			Floor( PicassoAnimationBones.AnkleR );
			_frame++;
		}
		Progress = 0.6f * _frame / frames;
		if ( _frame < frames ) return;

		// Without ankles, the knees stand in for the floor (half the hip height below them)
		if ( _floor >= Never ) _floor = _pelvis[0].z - _hipHeight;
		var start = _pelvis[0];
		for ( int f = 0; f < frames; f++ )
		{
			var p = _pelvis[f];
			_moves[f] = new Vector3( p.x - start.x, p.y - start.y, p.z - _floor - _hipHeight ) * _scale;
		}
		_phase = 2;
		_track = 0;
		Begin();
	}

	void Floor( int bone )
	{
		var j = _roles[bone];
		if ( j < 0 ) return;
		var z = (_toCharacter * _positions[j]).z;
		if ( z < _floor ) _floor = z;
	}

	// ------------------------------------------------------------------ thinning

	// Starts a track: its ends always kept, the whole span to split
	void Begin()
	{
		var frames = _source.Frames;
		var at = _track * frames;
		for ( int f = 0; f < frames; f++ ) _worth[at + f] = 0f;
		_worth[at] = Never;
		_worth[at + frames - 1] = Never;
		_starts.Clear();
		_ends.Clear();
		_caps.Clear();
		if ( frames > 2 )
		{
			_starts.Add( 0 );
			_ends.Add( frames - 1 );
			_caps.Add( Never );
		}
	}

	// Each frame's worth: split a span at the frame that strays most from the blend of its ends (a key's worth never
	// above the span's own, so a smaller stray always goes first); spread over steps
	void Thin()
	{
		var frames = _source.Frames;
		var work = 0;
		var bones = PicassoAnimationBones.Count;
		var move = _track == bones;
		var face = _track - FirstFace;
		var at = _track * frames;
		var faces = _source.Faces;
		var shapes = PicassoAnimationFaces.Count;
		while ( work < ThinPerStep )
		{
			if ( _starts.Count == 0 )
			{
				_track++;
				// A take without a face has nothing on its face tracks
				if ( _track == FirstFace && !_source.HasFaces ) _track = Tracks;
				Progress = 0.6f + 0.3f * _track / Tracks;
				if ( _track >= Tracks )
				{
					_phase = 3;
					_pass = 0;
					return;
				}
				Begin();
				move = _track == bones;
				face = _track - FirstFace;
				at = _track * frames;
				continue;
			}
			var last = _starts.Count - 1;
			var s = _starts[last];
			var e = _ends[last];
			var cap = _caps[last];
			_starts.RemoveAt( last );
			_ends.RemoveAt( last );
			_caps.RemoveAt( last );
			var worst = 0f;
			var best = -1;
			var span = (float)(e - s);
			for ( int i = s + 1; i < e; i++ )
			{
				var f = (i - s) / span;
				float stray;
				if ( face >= 0 ) stray = MathF.Abs( faces[s * shapes + face] + (faces[e * shapes + face] - faces[s * shapes + face]) * f - faces[i * shapes + face] );
				else if ( move ) stray = (_moves[s] + (_moves[e] - _moves[s]) * f - _moves[i]).Length;
				else stray = Degrees( PicassoIkMath.Slerp( _locals[s * bones + _track], _locals[e * bones + _track], f ), _locals[i * bones + _track] );
				if ( stray > worst )
				{
					worst = stray;
					best = i;
				}
			}
			work += e - s;
			if ( best < 0 || worst < (face >= 0 ? LeastAmount : LeastStray) ) continue;
			var worth = MathF.Min( worst, cap );
			_worth[at + best] = worth;
			if ( best - s >= 2 )
			{
				_starts.Add( s );
				_ends.Add( best );
				_caps.Add( worth );
			}
			if ( e - best >= 2 )
			{
				_starts.Add( best );
				_ends.Add( e );
				_caps.Add( worth );
			}
		}
	}

	static float Degrees( Rotation a, Rotation b )
	{
		var dot = MathF.Abs( a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w );
		return 2f * MathF.Acos( MathF.Min( dot, 1f ) ) * 180f / MathF.PI;
	}

	// ------------------------------------------------------------------ writing

	// One pass a step: skipped when its keys clearly can't fit, else the code at this pass's thinning; the first that
	// fits wins, read back in a step of its own
	void Write()
	{
		Progress = 0.9f + 0.08f * (_pass + 1) / _degrees.Length;
		var estimate = Estimate( _degrees[_pass], _inches[_pass], _amounts[_pass] );
		var code = estimate > PicassoAnimationLimits.MostCode * 1.2f ? "" : PicassoAnimationCode.Write( ClipAt( _degrees[_pass], _inches[_pass], _amounts[_pass] ), Comment(), _decimals[_pass] );
		if ( code == "" || code.Length > PicassoAnimationLimits.MostCode )
		{
			var length = code == "" ? estimate : code.Length;
			_pass++;
			if ( _pass < _degrees.Length ) return;
			var seconds = _source.Seconds * PicassoAnimationLimits.MostCode / MathF.Max( length, 1f );
			Error = "It moves too much to fit in " + PicassoAnimationCode.Thousands( PicassoAnimationLimits.MostCode ) + " characters even thinned: cut it to about " + PicassoAnimationNumbers.Write( MathF.Max( 1f, MathF.Floor( seconds ) ), 0 ) + " seconds and paste it again";
			return;
		}
		Code = code;
		_phase = 4;
	}

	void Check()
	{
		Clip = PicassoAnimationCode.Read( Code );
		if ( !Clip.IsGood ) Error = "The converted code didn't read back (" + PicassoAnimationCode.Why( Clip ) + ")";
		Progress = 1f;
		Done = true;
	}

	// About how many characters the code at these tolerances takes
	float Estimate( float degrees, float inches, float amount )
	{
		var frames = _source.Frames;
		var keys = 0;
		var bones = 0;
		var faceKeys = 0;
		for ( int k = 0; k < PicassoAnimationFaces.Count && _source.HasFaces; k++ )
		{
			if ( !FaceMoves( k, amount ) ) continue;
			faceKeys++;
			var at = (FirstFace + k) * frames;
			for ( int f = 1; f < frames; f++ )
				if ( _worth[at + f] > amount ) faceKeys++;
		}
		for ( int b = 0; b < FirstFace; b++ )
		{
			var move = b == PicassoAnimationBones.Count;
			if ( !move && _fromRest[b] <= degrees ) continue;
			bones++;
			keys++;
			if ( !move && _fromFirst[b] <= degrees ) continue;
			var limit = move ? inches : degrees;
			var at = b * frames;
			for ( int f = 1; f < frames; f++ )
				if ( _worth[at + f] > limit ) keys++;
		}
		return 300f + bones * 16f + keys * KeyCharacters + faceKeys * FaceKeyCharacters;
	}

	// Whether face shape k ever shows more than amount
	bool FaceMoves( int k, float amount )
	{
		var faces = _source.Faces;
		var shapes = PicassoAnimationFaces.Count;
		for ( int f = 0; f < _source.Frames; f++ )
			if ( faces[f * shapes + k] > amount ) return true;
		return false;
	}

	string Comment()
	{
		var made = "From " + (_source.Format == "" ? "a take" : PicassoAnimationImport.Article( _source.Format )) + (Skeleton == "" ? "" : " on a " + Skeleton + " skeleton") + ": " + Found + " of " + PicassoAnimationBones.Count + " bones, " + PicassoAnimationNumbers.Write( _source.Fps, 1 ) + " frames a second";
		if ( _source.Note != "" ) made += "\n" + _source.Note;
		return made;
	}

	PicassoAnimationClip ClipAt( float degrees, float inches, float amount )
	{
		var frames = _source.Frames;
		var bones = PicassoAnimationBones.Count;
		var clip = new PicassoAnimationClip();
		clip.Name = _name;
		clip.Seconds = PicassoAnimationNumbers.ParseAll( PicassoAnimationNumbers.Write( _source.Seconds, 2 ) );
		clip.Speed = 1f;
		clip.Smooth = false;
		clip.Travel = false;
		clip.Loop = Loops();
		for ( int b = 0; b < bones; b++ )
		{
			// A bone that stays at rest on its parent isn't written; one that holds still gets one key
			if ( _fromRest[b] <= degrees ) continue;
			var still = _fromFirst[b] <= degrees;
			var track = new PicassoAnimationTrack();
			track.Bone = b;
			for ( int f = 0; f < frames; f++ )
			{
				if ( f > 0 && (still || _worth[b * frames + f] <= degrees) ) continue;
				track.Times.Add( _times[f] );
				track.Turns.Add( _locals[f * bones + b] );
			}
			clip.Bones[b] = track;
		}

		var moveAt = bones * frames;
		var moves = false;
		for ( int f = 0; f < frames && !moves; f++ ) moves = _moves[f].Length > inches;
		if ( moves )
		{
			var track = new PicassoAnimationTrack();
			for ( int f = 0; f < frames; f++ )
			{
				if ( f > 0 && _worth[moveAt + f] <= inches ) continue;
				track.Times.Add( _times[f] );
				track.Moves.Add( _moves[f] );
			}
			clip.Move = track;
		}

		for ( int k = 0; k < PicassoAnimationFaces.Count && _source.HasFaces; k++ )
		{
			if ( !FaceMoves( k, amount ) ) continue;
			var track = new PicassoAnimationTrack();
			track.Face = k;
			var at = (FirstFace + k) * frames;
			for ( int f = 0; f < frames; f++ )
			{
				if ( f > 0 && _worth[at + f] <= amount ) continue;
				track.Times.Add( _times[f] );
				track.Amounts.Add( _source.Faces[f * PicassoAnimationFaces.Count + k] );
			}
			clip.Faces[k] = track;
		}
		return clip;
	}

	float TimeOf( int frame ) => PicassoAnimationNumbers.ParseAll( PicassoAnimationNumbers.Write( frame / _source.Fps, 2 ) );

	// A take that ends as it starts (a walk cycle, an idle) loops
	bool Loops()
	{
		var frames = _source.Frames;
		if ( frames < 3 ) return false;
		var bones = PicassoAnimationBones.Count;
		var last = (frames - 1) * bones;
		for ( int b = 0; b < bones; b++ )
			if ( Degrees( _locals[b], _locals[last + b] ) > 12f ) return false;
		return MathF.Abs( _moves[frames - 1].z - _moves[0].z ) < 2f;
	}

	// The skeleton's family by its names, for the note
	static string FamilyOf( List<string> names )
	{
		foreach ( var name in names )
		{
			var lower = (name ?? "").ToLowerInvariant();
			if ( lower.StartsWith( "cc_base" ) || lower.StartsWith( "rl_" ) ) return "ActorCore";
			if ( lower.StartsWith( "j_bip" ) ) return "VRM";
		}
		string family = PicassoModelsAssetConventions.SkeletonFamily( names );
		switch ( family )
		{
			case "mixamo": return "Mixamo";
			case "unreal": return "Unreal";
			case "unity": return "Unity";
			case "citizen": return "citizen";
			case "valvebiped": return "Valve biped";
			case "bip01": return "3ds Max biped";
		}
		foreach ( var name in names )
			if ( name == "LHipJoint" || name == "LowerBack" ) return "CMU";
		return "";
	}
}
