/// <summary>
/// Reads an MMD motion (a MikuMikuDance <c>.vmd</c>, "Vocaloid Motion Data" 0001 or 0002) pasted as base64 into a
/// <see cref="PicassoAnimationSource"/>. Scripts can't read a file's bytes, so the file comes as base64 text: line
/// breaks, spaces, certutil's BEGIN and END lines and a data URL's head are let through. Only the bytes needed are
/// decoded (<see cref="PicassoAnimationBase64"/>):
/// - the bone keys of the standard MMD body bones (<see cref="PicassoAnimationMmdBones"/>; hair, skirts, fingers, eyes
///   are skipped: the code has no tracks for them), at 30 frames a second, cut at 30 seconds;
/// - the face morph keys of the common MMD face morphs (<see cref="PicassoAnimationMmdMorphs"/>: blinks, the vowels
///   for lip sync, smiles, brows), as Picasso's face shapes (<see cref="PicassoAnimationFaces"/>);
/// - the IK switches at the end, when the file has them (a leg whose IK is off plays its own keys);
/// - then every frame baked: each bone along MMD's Bezier curves, the bones' world places and turns down the MMD
///   hierarchy, each leg's IK solved (the ankle on its IK bone, the knee bent the way its own keys aim it, the foot
///   turned as the IK bone), made into the source's joints (Mixamo's names; the twist bones, the center, groove and
///   waist fold into them) and mirrored out of MMD's left-handed axes (Z flipped).
/// Spread over calls (<see cref="Step"/>). Engine-free.
/// </summary>
public sealed class PicassoAnimationVmd
{
	// The base64 of "Vocaloid Motion Data " (the header's first 21 bytes)
	const string Signature = "Vm9jYWxvaWQgTW90aW9uIERhdGEg";
	const int KeyBytes = 111;
	const int KeysPerStep = 300;
	const int SwitchesPerStep = 100;
	const int MorphBytes = 23;
	const int MorphsPerStep = 200;
	const int FramesPerStep = 15;

	public PicassoAnimationSource Source { get; private set; } = new PicassoAnimationSource();
	public string Error { get; private set; } = "";
	public bool Done { get; private set; }
	public float Progress { get; private set; }

	string _text;
	int _start;
	int _phase;
	int _offset;
	int _keys;
	int _key;
	int _hint = -1;
	int _switches;
	int _switch;
	int _morphs;
	int _morph;
	PicassoAnimationMmdMorphs _faces = new PicassoAnimationMmdMorphs();
	PicassoAnimationVmdTrack[] _faceTracks;
	float[] _amounts = new float[PicassoAnimationFaces.Count];
	int _most;
	int _last;
	bool _cut;
	int _frame;
	PicassoAnimationMmdBones _bones = new PicassoAnimationMmdBones();
	PicassoAnimationVmdTrack[] _tracks;
	// Per bone: its world turn and place this frame; its joint in the source (-1 for none) and the joint's parent bone
	Rotation[] _turns;
	Vector3[] _places;
	int[] _jointOf;
	int[] _jointParent;
	List<int> _jointBones = new List<int>();

	public PicassoAnimationVmd( string text )
	{
		Source.Format = PicassoAnimationImport.Vmd;
		Source.Fps = 30f;
		_text = text ?? "";
		_most = (int)MathF.Floor( PicassoAnimationLimits.MostSeconds * Source.Fps );
		_tracks = new PicassoAnimationVmdTrack[_bones.Count];
		for ( int b = 0; b < _bones.Count; b++ ) _tracks[b] = new PicassoAnimationVmdTrack();
		_faceTracks = new PicassoAnimationVmdTrack[_faces.Count];
		for ( int m = 0; m < _faces.Count; m++ ) _faceTracks[m] = new PicassoAnimationVmdTrack();
	}

	/// <summary>Whether <paramref name="text"/> looks like an MMD motion as base64.</summary>
	public static bool Is( string text )
	{
		if ( text is null ) return false;
		var at = Head( text );
		return at >= 0 && string.CompareOrdinal( text, at, Signature, 0, Signature.Length ) == 0;
	}

	// Where the base64 starts: past spaces, a certutil BEGIN line and a data URL's head; -1 when nothing is left
	static int Head( string text )
	{
		var at = 0;
		while ( at < text.Length && char.IsWhiteSpace( text[at] ) ) at++;
		if ( string.CompareOrdinal( text, at, "-----BEGIN", 0, 10 ) == 0 )
		{
			var line = text.IndexOf( '\n', at );
			if ( line < 0 ) return -1;
			at = line + 1;
		}
		else if ( string.CompareOrdinal( text, at, "data:", 0, 5 ) == 0 )
		{
			var comma = text.IndexOf( ',', at );
			if ( comma < 0 ) return -1;
			at = comma + 1;
		}
		while ( at < text.Length && char.IsWhiteSpace( text[at] ) ) at++;
		return at < text.Length ? at : -1;
	}

	public bool Step()
	{
		if ( Done ) return true;
		if ( _phase == 0 ) Begin();
		else if ( _phase == 1 ) Keys();
		else if ( _phase == 2 ) Morphs();
		else if ( _phase == 3 ) Sections();
		else if ( _phase == 4 ) Switches();
		else if ( _phase == 5 ) Skeleton();
		else Bake();
		if ( Error != "" ) Done = true;
		return Done;
	}

	// ------------------------------------------------------------------ reading

	// The base64 in one piece (the host's string calls do the long work), the header and the bone keys' count
	void Begin()
	{
		var at = Head( _text );
		if ( at < 0 )
		{
			Error = "This isn't an MMD motion";
			return;
		}
		var text = _text.Substring( at );
		var end = text.IndexOf( "-----END" );
		if ( end >= 0 ) text = text.Substring( 0, end );
		if ( text.IndexOf( ' ' ) >= 0 || text.IndexOf( '\n' ) >= 0 || text.IndexOf( '\r' ) >= 0 || text.IndexOf( '\t' ) >= 0 )
			text = text.Replace( "\r", "" ).Replace( "\n", "" ).Replace( " ", "" ).Replace( "\t", "" );
		_text = text;
		_start = 0;
		var head = Read( 0, 30 );
		if ( head is null || head[21] != (byte)'0' || head[22] != (byte)'0' || head[23] != (byte)'0' || (head[24] != (byte)'1' && head[24] != (byte)'2') )
		{
			Error = "This isn't an MMD motion (Vocaloid Motion Data) Picasso reads";
			return;
		}
		// The model's name: 20 bytes in 0002, 10 in 0001
		_offset = 30 + (head[24] == (byte)'2' ? 20 : 10);
		_keys = Int( _offset );
		_offset += 4;
		if ( _keys < 0 || (_keys > 0 && Read( _offset + _keys * KeyBytes - 1, 1 ) is null) )
		{
			Error = "This MMD motion is cut off: copy all of it";
			return;
		}
		_phase = 1;
	}

	// A slice of bone keys: each one's name and frame, and the rest only for a body bone
	void Keys()
	{
		for ( int n = 0; n < KeysPerStep && _key < _keys; n++ )
		{
			var at = _offset + _key * KeyBytes;
			_key++;
			var head = Read( at, 19 );
			if ( head is null )
			{
				Error = "This MMD motion is cut off: copy all of it";
				return;
			}
			var bone = _bones.Match( head, 0, 15, _hint );
			if ( bone < 0 ) continue;
			_hint = bone;
			var frame = (int)(head[15] | (head[16] << 8) | (head[17] << 16) | (head[18] << 24));
			if ( frame < 0 ) continue;
			if ( frame > _most ) _cut = true;
			var body = Read( at + 19, 92 );
			if ( body is null )
			{
				Error = "This MMD motion is cut off: copy all of it";
				return;
			}
			var move = new Vector3( PicassoAnimationBase64.Float( body, 0 ), PicassoAnimationBase64.Float( body, 4 ), PicassoAnimationBase64.Float( body, 8 ) );
			var turn = new Rotation( PicassoAnimationBase64.Float( body, 12 ), PicassoAnimationBase64.Float( body, 16 ), PicassoAnimationBase64.Float( body, 20 ), PicassoAnimationBase64.Float( body, 24 ) );
			turn = PicassoIkMath.Size( turn ) < 0.000001f ? Rotation.Identity : PicassoIkMath.Normalize( turn );
			var curve = new byte[16];
			for ( int k = 0; k < 16; k++ ) curve[k] = body[28 + k];
			_tracks[bone].Add( frame, move, turn, curve, _most );
		}
		Progress = _keys == 0 ? 0.5f : 0.5f * _key / _keys;
		if ( _key < _keys ) return;
		_offset += _keys * KeyBytes;
		_morphs = -1;
		_phase = 2;
	}

	// A slice of face morph keys (a 15-byte name, a frame, a weight), read in one piece; the common ones kept. A file
	// that ends here (an old one, or cut off after its bones) has no face
	void Morphs()
	{
		if ( _morphs < 0 )
		{
			_morphs = Int( _offset );
			_offset += 4;
			if ( _morphs <= 0 )
			{
				_phase = _morphs < 0 ? 5 : 3;
				return;
			}
		}
		var count = Math.Min( MorphsPerStep, _morphs - _morph );
		var bytes = Read( _offset + _morph * MorphBytes, count * MorphBytes );
		if ( bytes is null )
		{
			_phase = 5;
			return;
		}
		for ( int n = 0; n < count; n++ )
		{
			var at = n * MorphBytes;
			var morph = _faces.Match( bytes, at );
			if ( morph < 0 ) continue;
			var frame = bytes[at + 15] | (bytes[at + 16] << 8) | (bytes[at + 17] << 16) | (bytes[at + 18] << 24);
			if ( frame < 0 ) continue;
			if ( frame > _most ) _cut = true;
			var weight = Math.Clamp( PicassoAnimationBase64.Float( bytes, at + 19 ), 0f, 1f );
			_faceTracks[morph].Add( frame, new Vector3( weight, 0f, 0f ), Rotation.Identity, null, _most );
		}
		_morph += count;
		if ( _morph < _morphs ) return;
		_offset += _morphs * MorphBytes;
		_phase = 3;
	}

	// Past the camera, the light and the shadow (each a count and fixed-size entries) to the IK switches; an older file
	// ends before them
	void Sections()
	{
		var sizes = new int[] { 61, 28, 9 };
		for ( int s = 0; s < sizes.Length; s++ )
		{
			var count = Int( _offset );
			if ( count < 0 )
			{
				_phase = 5;
				return;
			}
			_offset += 4 + count * sizes[s];
		}
		_switches = Int( _offset );
		_offset += 4;
		_phase = _switches > 0 ? 4 : 5;
	}

	// A slice of IK switches: a frame, the model shown, then each IK's 20-byte name and whether it is on
	void Switches()
	{
		for ( int n = 0; n < SwitchesPerStep && _switch < _switches; n++ )
		{
			_switch++;
			var frame = Int( _offset );
			var iks = Int( _offset + 5 );
			if ( frame < 0 || iks < 0 || iks > 1000 )
			{
				_phase = 5;
				return;
			}
			var list = Read( _offset + 9, iks * 21 );
			if ( list is null )
			{
				_phase = 5;
				return;
			}
			for ( int k = 0; k < iks; k++ )
			{
				var bone = _bones.Match( list, k * 21, 20, -1 );
				if ( bone == PicassoAnimationMmdBones.IkL || bone == PicassoAnimationMmdBones.IkR ) _tracks[bone].Switch( frame, list[k * 21 + 20] != 0 );
			}
			_offset += 9 + iks * 21;
		}
		if ( _switch >= _switches ) _phase = 5;
	}

	// ------------------------------------------------------------------ baking

	// The source's joints and their rest (mirrored), and its frames
	void Skeleton()
	{
		var count = _bones.Count;
		var any = false;
		_last = 0;
		for ( int b = 0; b < count; b++ )
		{
			var track = _tracks[b];
			if ( track.Count == 0 ) continue;
			any = true;
			var last = track.Frames[track.Count - 1];
			if ( last > _last ) _last = last;
		}
		var faces = false;
		for ( int m = 0; m < _faces.Count; m++ )
		{
			var track = _faceTracks[m];
			if ( track.Count == 0 ) continue;
			faces = true;
			var last = track.Frames[track.Count - 1];
			if ( last > _last ) _last = last;
		}
		if ( !any && !faces )
		{
			Error = "This MMD motion moves no body bone or face Picasso knows (it may be a camera or light motion)";
			return;
		}
		if ( _last > _most ) _last = _most;
		if ( _cut ) Source.Note = "Cut to the first " + (int)PicassoAnimationLimits.MostSeconds + " seconds, the most an animation lasts";

		_turns = new Rotation[count];
		_places = new Vector3[count];
		_jointOf = new int[count];
		_jointParent = new int[count];
		var hips = -1;
		for ( int b = 0; b < count; b++ )
		{
			_jointOf[b] = -1;
			_jointParent[b] = -1;
			if ( _bones.Joints[b] == "" ) continue;
			// The nearest bone above with a joint; the upper body (beside the lower body in MMD) hangs under the hips
			var parent = _bones.Parents[b];
			while ( parent >= 0 && _jointOf[parent] < 0 ) parent = _bones.Parents[parent];
			if ( parent < 0 && hips >= 0 ) parent = hips;
			_jointParent[b] = parent;
			var offset = parent < 0 ? _bones.Rests[b] : _bones.Rests[b] - _bones.Rests[parent];
			_jointOf[b] = Source.Add( _bones.Joints[b], parent < 0 ? -1 : _jointOf[parent], Mirror( offset ), Rotation.Identity, 1f );
			_jointBones.Add( b );
			if ( hips < 0 ) hips = b;
		}
		// A pose (one frame) holds for a second
		Source.Allocate( _last == 0 ? 31 : _last + 1 );
		if ( faces ) Source.AllocateFaces();
		_phase = 6;
	}

	void Bake()
	{
		var frames = Source.Frames;
		for ( int n = 0; n < FramesPerStep && _frame < frames; n++ )
		{
			var f = _frame;
			Pose( f );
			Leg( f, PicassoAnimationMmdBones.IkL, PicassoAnimationMmdBones.LegL );
			Leg( f, PicassoAnimationMmdBones.IkR, PicassoAnimationMmdBones.LegR );
			Write( f );
			if ( Source.HasFaces ) Face( f );
			_frame++;
		}
		Progress = 0.5f + 0.5f * _frame / frames;
		if ( _frame >= frames ) Done = true;
	}

	// Every bone's world turn and place at frame f (MMD's axes), its keys down the hierarchy
	void Pose( int f )
	{
		var count = _bones.Count;
		for ( int b = 0; b < count; b++ )
		{
			var track = _tracks[b];
			track.Sample( f );
			var parent = _bones.Parents[b];
			if ( parent < 0 )
			{
				_turns[b] = track.Turn;
				_places[b] = _bones.Rests[b] + track.Move;
				continue;
			}
			_turns[b] = _turns[parent] * track.Turn;
			_places[b] = _places[parent] + _turns[parent] * (_bones.Rests[b] - _bones.Rests[parent] + track.Move);
		}
	}

	// A leg's IK at frame f (while on): the ankle on the IK bone (as near as the leg reaches), the knee in the plane its
	// own keys bend it in (else the thigh's forward), the foot turned as the IK bone; the toe follows
	void Leg( int f, int ik, int leg )
	{
		if ( !_tracks[ik].On( f ) ) return;
		var knee = leg + 1;
		var ankle = leg + 2;
		var toe = leg + 3;
		var rests = _bones.Rests;
		var a = (rests[knee] - rests[leg]).Length;
		var b = (rests[ankle] - rests[knee]).Length;
		var hip = _places[leg];
		var reach = _places[ik] - hip;
		var distance = reach.Length;
		if ( distance < 0.0001f ) return;
		var e = reach / distance;
		distance = Math.Clamp( distance, MathF.Abs( a - b ) + 0.001f, a + b - 0.0001f );
		var target = hip + e * distance;
		var x = (a * a - b * b + distance * distance) / (2f * distance);
		var h = MathF.Sqrt( MathF.Max( a * a - x * x, 0f ) );
		// The bend's plane: square to the thigh's own side axis (MMD's knee turns about it alone), as its keys turned it
		var restE = (rests[ankle] - rests[leg]).Normal;
		var restPole = Across( rests[knee] - rests[leg], restE ).Normal;
		var restNormal = Vector3.Cross( restPole, restE ).Normal;
		var side = Across( _turns[leg] * restNormal, e );
		if ( side.Length < 0.001f ) side = Across( _turns[PicassoAnimationMmdBones.Lower] * restNormal, e );
		if ( side.Length < 0.001f ) return;
		var normal = side.Normal;
		var pole = Vector3.Cross( e, normal );
		var kneeAt = hip + e * x + pole * h;

		var thigh = Rotation.LookAt( (kneeAt - hip).Normal, normal ) * Rotation.LookAt( (rests[knee] - rests[leg]).Normal, restNormal ).Inverse;
		var calf = Rotation.LookAt( (target - kneeAt).Normal, normal ) * Rotation.LookAt( (rests[ankle] - rests[knee]).Normal, restNormal ).Inverse;
		_turns[leg] = thigh;
		_turns[knee] = calf;
		_places[knee] = kneeAt;
		_places[ankle] = target;
		_turns[ankle] = _turns[ik];
		_tracks[toe].Sample( f );
		_turns[toe] = _turns[ankle] * _tracks[toe].Turn;
		_places[toe] = target + _turns[ankle] * (rests[toe] - rests[ankle] + _tracks[toe].Move);
	}

	// Frame f's face: each kept morph's weight spread over its shapes, each shape at most 1
	void Face( int f )
	{
		var shapes = PicassoAnimationFaces.Count;
		for ( int k = 0; k < shapes; k++ ) _amounts[k] = 0f;
		for ( int m = 0; m < _faces.Count; m++ )
		{
			var track = _faceTracks[m];
			if ( track.Count == 0 ) continue;
			track.Sample( f );
			var weight = track.Move.x;
			if ( weight <= 0f ) continue;
			_amounts[_faces.FirstShapes[m]] += weight * _faces.FirstWeights[m];
			var second = _faces.SecondShapes[m];
			if ( second >= 0 ) _amounts[second] += weight * _faces.SecondWeights[m];
		}
		var at = f * shapes;
		for ( int k = 0; k < shapes; k++ ) Source.Faces[at + k] = MathF.Min( _amounts[k], 1f );
	}

	// v without its part along unit e
	static Vector3 Across( Vector3 v, Vector3 e ) => v - e * Vector3.Dot( v, e );

	// Frame f's joints: each one's turn and place on its joint parent, mirrored
	void Write( int f )
	{
		var count = Source.Count;
		var at = f * count;
		for ( int i = 0; i < _jointBones.Count; i++ )
		{
			var b = _jointBones[i];
			var parent = _jointParent[b];
			var turn = _turns[b];
			var offset = _places[b];
			if ( parent >= 0 )
			{
				var up = _turns[parent].Inverse;
				turn = up * _turns[b];
				offset = up * (_places[b] - _places[parent]);
			}
			Source.Rotations[at + _jointOf[b]] = MirrorTurn( PicassoIkMath.Normalize( turn ) );
			Source.Offsets[at + _jointOf[b]] = Mirror( offset );
		}
	}

	// Out of MMD's left-handed axes: Z flipped
	static Vector3 Mirror( Vector3 v ) => new Vector3( v.x, v.y, -v.z );

	static Rotation MirrorTurn( Rotation q ) => new Rotation( -q.x, -q.y, q.z, q.w );

	// ------------------------------------------------------------------ bytes

	byte[] Read( int offset, int count ) => PicassoAnimationBase64.Read( _text, _start, offset, count );

	// The little-endian 32-bit integer at offset; -1 when the text ends first
	int Int( int offset )
	{
		var bytes = Read( offset, 4 );
		if ( bytes is null ) return -1;
		return bytes[0] | (bytes[1] << 8) | (bytes[2] << 16) | (bytes[3] << 24);
	}
}
