/// <summary>
/// Reads a glTF as text (a <c>.gltf</c> with its data embedded as base64, as Blender, Mixamo conversions and most
/// tools write it) into a <see cref="PicassoAnimationSource"/>: its first skin's joints and every node above them
/// (an armature's turn and scale count), and its first animation's rotation and translation channels (linear, step or
/// cubic), sampled at up to 30 frames a second and cut at 30 seconds. Only the data the animation needs is decoded.
/// Spread over calls (<see cref="Step"/>). Engine-free.
/// </summary>
public sealed class PicassoAnimationGltf
{
	const int FramesPerStep = 10;
	// JSON values read per Step, and key elements decoded per Step
	const int ValuesPerStep = 1500;
	const int ElementsPerStep = 300;
	// The most keys one channel may have (a 30 s take at 120 fps is 3,600)
	const int MostKeys = 100000;

	public PicassoAnimationSource Source { get; private set; } = new PicassoAnimationSource();
	public string Error { get; private set; } = "";
	public bool Done { get; private set; }
	public float Progress { get; private set; }
	/// <summary>The animation's name in the file ("" for none).</summary>
	public string Name { get; private set; } = "";

	PicassoAnimationJsonReader _reader;
	PicassoAnimationJson _json;
	int _phase;
	List<string> _buffers = new List<string>();
	List<int> _bufferStarts = new List<int>();
	// Channels: their joint, what they move (0 rotation, 1 translation), interpolation (0 linear, 1 step, 2 cubic),
	// accessors, and once read their times and values
	List<int> _joints = new List<int>();
	List<int> _paths = new List<int>();
	List<int> _modes = new List<int>();
	List<int> _inputs = new List<int>();
	List<int> _outputs = new List<int>();
	List<float[]> _times = new List<float[]>();
	List<float[]> _values = new List<float[]>();
	int _read;
	int _frame;
	float _duration;

	public PicassoAnimationGltf( string text )
	{
		Source.Format = "glTF";
		_reader = new PicassoAnimationJsonReader( text ?? "" );
	}

	/// <summary>Whether <paramref name="text"/> looks like a glTF's JSON.</summary>
	public static bool Is( string text )
	{
		if ( text is null ) return false;
		var trimmed = text.TrimStart();
		if ( !trimmed.StartsWith( "{" ) ) return false;
		var head = trimmed.Length > 4000 ? trimmed.Substring( 0, 4000 ) : trimmed;
		return head.Contains( "\"asset\"" ) || head.Contains( "\"nodes\"" ) || head.Contains( "\"accessors\"" );
	}

	public bool Step()
	{
		if ( Done ) return true;
		if ( _phase == 0 ) ReadJson();
		else if ( _phase == 1 ) Structure();
		else if ( _phase == 2 ) ReadChannel();
		else Sample();
		if ( Error != "" ) Done = true;
		return Done;
	}

	void ReadJson()
	{
		if ( !_reader.Step( ValuesPerStep ) )
		{
			Progress = 0.3f * _reader.Progress;
			return;
		}
		_json = _reader.Failed ? null : _reader.Root;
		_reader = null;
		_phase = 1;
	}

	void Structure()
	{
		if ( _json is null || _json.Kind != PicassoAnimationJson.Object )
		{
			Error = "This isn't a whole glTF: copy all of the .gltf file";
			return;
		}
		var nodes = _json.Get( "nodes" );
		var animations = _json.Get( "animations" );
		if ( nodes is null || nodes.Kind != PicassoAnimationJson.Array || nodes.Count == 0 )
		{
			Error = "This glTF has no skeleton (no nodes)";
			return;
		}
		if ( animations is null || animations.Count == 0 )
		{
			Error = "This glTF has no animation: export it with its animation included";
			return;
		}
		var buffers = _json.Get( "buffers" );
		for ( int b = 0; buffers is not null && b < buffers.Count; b++ )
		{
			var uri = buffers.At( b ).TextOf( "uri" );
			var comma = uri.IndexOf( ',' );
			if ( !uri.StartsWith( "data:" ) || comma < 0 )
			{
				Error = "This glTF keeps its data in another file (" + (uri == "" ? "a .glb" : "a .bin") + "): export it as one .gltf with the data embedded";
				return;
			}
			_buffers.Add( uri );
			_bufferStarts.Add( comma + 1 );
		}

		var animation = animations.At( 0 );
		Name = animation.TextOf( "name" );
		if ( animations.Count > 1 ) Source.Note = "It has " + animations.Count + " animations: the first" + (Name == "" ? "" : " (" + Name + ")") + " was taken";

		// Parents from children
		var count = nodes.Count;
		var parents = new int[count];
		for ( int i = 0; i < count; i++ ) parents[i] = -1;
		for ( int i = 0; i < count; i++ )
		{
			var children = nodes.At( i ).Get( "children" );
			for ( int c = 0; children is not null && c < children.Count; c++ )
			{
				var child = (int)children.At( c ).Value;
				if ( child >= 0 && child < count && child != i ) parents[child] = i;
			}
		}

		// The joints (the first skin's, else every animated node) and every node above them
		var kept = new bool[count];
		var skins = _json.Get( "skins" );
		var joints = skins is not null && skins.Count > 0 ? skins.At( 0 ).Get( "joints" ) : null;
		if ( joints is not null )
			for ( int j = 0; j < joints.Count; j++ ) Keep( kept, parents, (int)joints.At( j ).Value );
		var channels = animation.Get( "channels" );
		var samplers = animation.Get( "samplers" );
		if ( channels is null || samplers is null || channels.Count == 0 )
		{
			Error = "This glTF's animation has no channels";
			return;
		}
		if ( joints is null )
			for ( int c = 0; c < channels.Count; c++ )
			{
				var target = channels.At( c ).Get( "target" );
				if ( target is not null ) Keep( kept, parents, (int)target.NumberOf( "node", -1 ) );
			}

		// Parents first: each kept root, then down
		var jointOf = new int[count];
		for ( int i = 0; i < count; i++ ) jointOf[i] = -1;
		var stack = new List<int>();
		for ( int i = count - 1; i >= 0; i-- )
			if ( kept[i] && (parents[i] < 0 || !kept[parents[i]]) ) stack.Add( i );
		while ( stack.Count > 0 )
		{
			var node = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			var data = nodes.At( node );
			var parent = parents[node] >= 0 ? jointOf[parents[node]] : -1;
			var name = data.TextOf( "name" );
			jointOf[node] = Source.Add( name == "" ? "node" + node : name, parent, Vector3Of( data.Get( "translation" ) ), RotationOf( data.Get( "rotation" ) ), ScaleOf( data.Get( "scale" ) ) );
			var children = data.Get( "children" );
			for ( int c = children is null ? -1 : children.Count - 1; c >= 0; c-- )
			{
				var child = (int)children.At( c ).Value;
				if ( child >= 0 && child < count && kept[child] && jointOf[child] < 0 ) stack.Add( child );
			}
		}

		for ( int c = 0; c < channels.Count; c++ )
		{
			var channel = channels.At( c );
			var target = channel.Get( "target" );
			if ( target is null ) continue;
			var node = (int)target.NumberOf( "node", -1 );
			var path = target.TextOf( "path" );
			if ( node < 0 || node >= count || jointOf[node] < 0 || (path != "rotation" && path != "translation") ) continue;
			var sampler = samplers.At( (int)channel.NumberOf( "sampler", -1 ) );
			if ( sampler is null ) continue;
			var mode = sampler.TextOf( "interpolation" );
			_joints.Add( jointOf[node] );
			_paths.Add( path == "rotation" ? 0 : 1 );
			_modes.Add( mode == "STEP" ? 1 : mode == "CUBICSPLINE" ? 2 : 0 );
			_inputs.Add( (int)sampler.NumberOf( "input", -1 ) );
			_outputs.Add( (int)sampler.NumberOf( "output", -1 ) );
		}
		if ( _joints.Count == 0 )
		{
			Error = "This glTF's animation turns none of its skeleton's joints";
			return;
		}
		_phase = 2;
	}

	static void Keep( bool[] kept, int[] parents, int node )
	{
		for ( int guard = 0; guard < 1000 && node >= 0 && node < kept.Length && !kept[node]; guard++ )
		{
			kept[node] = true;
			node = parents[node];
		}
	}

	// The accessor being decoded: its floats, how far, and how to read it
	float[] _data;
	int _next;
	int _count;
	int _components;
	int _type;
	int _size;
	int _stride;
	int _start;
	int _buffer;
	bool _normalized;
	bool _decodingValues;
	float[] _keyTimes;

	// A slice of one channel's keys a step: its times, then its values
	void ReadChannel()
	{
		var c = _read;
		if ( _data is null )
		{
			if ( !Begin( _decodingValues ? _outputs[c] : _inputs[c], _decodingValues ? (_paths[c] == 0 ? 4 : 3) : 1 ) ) return;
		}
		if ( !Decode() ) return;
		if ( !_decodingValues )
		{
			_keyTimes = _data;
			_data = null;
			_decodingValues = true;
			return;
		}
		var values = _data;
		var times = _keyTimes;
		_data = null;
		_keyTimes = null;
		_decodingValues = false;
		var keys = times.Length;
		var needed = keys * (_modes[c] == 2 ? 3 : 1) * (_paths[c] == 0 ? 4 : 3);
		if ( keys == 0 || values.Length < needed )
		{
			Error = "A channel's keys and values don't match";
			return;
		}
		_times.Add( times );
		_values.Add( values );
		_duration = MathF.Max( _duration, times[keys - 1] );
		_read++;
		Progress = 0.3f + 0.3f * _read / _joints.Count;
		if ( _read < _joints.Count ) return;

		// The frame rate: the keys' own, at least 10 and at most 30 a second
		var rate = 10f;
		for ( int i = 0; i < _times.Count; i++ )
		{
			var t = _times[i];
			var span = t[t.Length - 1] - t[0];
			if ( t.Length > 1 && span > 0f ) rate = MathF.Max( rate, (t.Length - 1) / span );
		}
		Source.Fps = MathF.Min( MathF.Round( rate ), PicassoAnimationLimits.MostKeysPerSecond );
		var frames = (int)MathF.Floor( _duration * Source.Fps + 0.001f ) + 1;
		var most = (int)MathF.Floor( PicassoAnimationLimits.MostSeconds * Source.Fps ) + 1;
		if ( frames > most )
		{
			frames = most;
			Source.Note = "Cut to the first " + (int)PicassoAnimationLimits.MostSeconds + " seconds, the most an animation lasts";
		}
		Source.Allocate( frames );
		_phase = 3;
	}

	void Sample()
	{
		var count = Source.Count;
		for ( int step = 0; step < FramesPerStep && _frame < Source.Frames; step++ )
		{
			var t = _frame / Source.Fps;
			var at = _frame * count;
			for ( int c = 0; c < _joints.Count; c++ )
			{
				if ( _paths[c] == 0 ) Source.Rotations[at + _joints[c]] = TurnAt( c, t );
				else Source.Offsets[at + _joints[c]] = MoveAt( c, t );
			}
			_frame++;
		}
		Progress = 0.6f + 0.4f * _frame / Math.Max( Source.Frames, 1 );
		if ( _frame >= Source.Frames ) Done = true;
	}

	// The key at or before t, and how far towards the next (set by Find)
	int _key;
	float _towards;

	void Find( float[] times, float t )
	{
		var last = times.Length - 1;
		if ( last <= 0 || t <= times[0] )
		{
			_key = 0;
			_towards = 0f;
			return;
		}
		if ( t >= times[last] )
		{
			_key = last;
			_towards = 0f;
			return;
		}
		var low = 0;
		var high = last;
		while ( high - low > 1 )
		{
			var mid = (low + high) / 2;
			if ( times[mid] <= t ) low = mid;
			else high = mid;
		}
		_key = low;
		var span = times[low + 1] - times[low];
		_towards = span <= 0f ? 0f : Math.Clamp( (t - times[low]) / span, 0f, 1f );
	}

	Rotation TurnAt( int c, float t )
	{
		var values = _values[c];
		Find( _times[c], t );
		var cubic = _modes[c] == 2;
		var a = Quaternion( values, _key, cubic );
		if ( _towards <= 0f || _modes[c] == 1 ) return a;
		var b = Quaternion( values, _key + 1, cubic );
		return PicassoIkMath.Normalize( PicassoIkMath.Slerp( a, b, _towards ) );
	}

	Vector3 MoveAt( int c, float t )
	{
		var values = _values[c];
		Find( _times[c], t );
		var cubic = _modes[c] == 2;
		var a = Vector( values, _key, cubic );
		if ( _towards <= 0f || _modes[c] == 1 ) return a;
		var b = Vector( values, _key + 1, cubic );
		return a + (b - a) * _towards;
	}

	// A key's value (a cubic key's middle value, between its tangents)
	static Rotation Quaternion( float[] values, int key, bool cubic )
	{
		var i = (cubic ? key * 3 + 1 : key) * 4;
		return PicassoIkMath.Normalize( new Rotation( values[i], values[i + 1], values[i + 2], values[i + 3] ) );
	}

	static Vector3 Vector( float[] values, int key, bool cubic )
	{
		var i = (cubic ? key * 3 + 1 : key) * 3;
		return new Vector3( values[i], values[i + 1], values[i + 2] );
	}

	// Starts decoding accessor index (components per element); false and Error on anything off
	bool Begin( int index, int components )
	{
		var accessors = _json.Get( "accessors" );
		var views = _json.Get( "bufferViews" );
		var accessor = accessors is null ? null : accessors.At( index );
		if ( accessor is null || views is null )
		{
			Error = "A channel names an accessor the file doesn't have";
			return false;
		}
		var view = views.At( (int)accessor.NumberOf( "bufferView", -1 ) );
		if ( view is null )
		{
			Error = "Sparse accessors aren't read: export without compression";
			return false;
		}
		_type = (int)accessor.NumberOf( "componentType", 0 );
		_size = PicassoAnimationBase64.Size( _type );
		_count = (int)accessor.NumberOf( "count", 0 );
		var normalized = accessor.Get( "normalized" );
		_normalized = normalized is not null && normalized.Value != 0;
		_buffer = (int)view.NumberOf( "buffer", 0 );
		if ( _size == 0 || _count <= 0 || _count > MostKeys || _buffer < 0 || _buffer >= _buffers.Count )
		{
			Error = _size == 0 ? "This glTF stores keys in a way Picasso doesn't read (compressed): export it plain" : "A channel's keys are missing or too many";
			return false;
		}
		_components = components;
		_stride = (int)view.NumberOf( "byteStride", 0 );
		if ( _stride <= 0 ) _stride = _size * components;
		_start = (int)view.NumberOf( "byteOffset", 0 ) + (int)accessor.NumberOf( "byteOffset", 0 );
		_data = new float[_count * components];
		_next = 0;
		return true;
	}

	// The next slice of elements; true once all are decoded (Error on damaged data)
	bool Decode()
	{
		var take = Math.Min( ElementsPerStep, _count - _next );
		var element = _size * _components;
		var bytes = PicassoAnimationBase64.Read( _buffers[_buffer], _bufferStarts[_buffer], _start + _next * _stride, _stride * (take - 1) + element );
		if ( bytes is null )
		{
			Error = "This glTF's embedded data is cut short or damaged: copy the whole file";
			return false;
		}
		for ( int i = 0; i < take; i++ )
			for ( int k = 0; k < _components; k++ )
			{
				var value = PicassoAnimationBase64.Component( bytes, i * _stride + k * _size, _type, _normalized );
				_data[(_next + i) * _components + k] = float.IsFinite( value ) ? value : 0f;
			}
		_next += take;
		return _next >= _count;
	}

	static Vector3 Vector3Of( PicassoAnimationJson array )
	{
		if ( array is null || array.Count < 3 ) return Vector3.Zero;
		return new Vector3( (float)array.At( 0 ).Value, (float)array.At( 1 ).Value, (float)array.At( 2 ).Value );
	}

	static Rotation RotationOf( PicassoAnimationJson array )
	{
		if ( array is null || array.Count < 4 ) return Rotation.Identity;
		return PicassoIkMath.Normalize( new Rotation( (float)array.At( 0 ).Value, (float)array.At( 1 ).Value, (float)array.At( 2 ).Value, (float)array.At( 3 ).Value ) );
	}

	// A scale as one number (the average of its three; skeletons scale evenly)
	static float ScaleOf( PicassoAnimationJson array )
	{
		if ( array is null || array.Count < 3 ) return 1f;
		var s = ((float)array.At( 0 ).Value + (float)array.At( 1 ).Value + (float)array.At( 2 ).Value) / 3f;
		return MathF.Abs( s ) < 0.000001f ? 1f : s;
	}
}
