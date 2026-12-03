/// <summary>
/// Reads a BVH (text mocap: Mixamo through converters, CMU, ActorCore, Blender, MotionBuilder) into a
/// <see cref="PicassoAnimationSource"/>: the HIERARCHY (joints, offsets, channels in their written order, any order of
/// Z/X/Y rotations), then the MOTION frames, thinned to at most 30 a second (every second frame of 60 fps, every fourth
/// of 120) and cut at 30 seconds. Spread over calls (<see cref="Step"/>): a long take reads in many small slices.
/// Engine-free.
/// </summary>
public sealed class PicassoAnimationBvh
{
	// Motion frames read per Step
	const int FramesPerStep = 20;

	public PicassoAnimationSource Source { get; private set; } = new PicassoAnimationSource();
	/// <summary>What went wrong, "" while fine.</summary>
	public string Error { get; private set; } = "";
	public bool Done { get; private set; }
	/// <summary>0 to 1.</summary>
	public float Progress { get; private set; }

	string[] _lines;
	int _phase;
	int _motion;
	int _stride = 1;
	int _frame;
	// Each channel's joint and what it is (0, 1, 2: X, Y, Z position; 3, 4, 5: X, Y, Z rotation)
	List<int> _channelJoint = new List<int>();
	List<int> _channelKind = new List<int>();
	bool[] _hasPosition;
	Rotation[] _rotation;
	Vector3[] _position;
	float[] _values;

	public PicassoAnimationBvh( string text )
	{
		Source.Format = "BVH";
		_lines = (text ?? "").Split( '\n' );
	}

	/// <summary>Whether <paramref name="text"/> looks like a BVH.</summary>
	public static bool Is( string text ) => text is not null && text.TrimStart().StartsWith( "HIERARCHY", System.StringComparison.OrdinalIgnoreCase );

	/// <summary>Reads the next slice; true once done (see <see cref="Error"/>).</summary>
	public bool Step()
	{
		if ( Done ) return true;
		if ( _phase == 0 )
		{
			Hierarchy();
			if ( Error != "" ) Done = true;
			return Done;
		}
		Motion();
		return Done;
	}

	void Hierarchy()
	{
		var words = new List<string>();
		var stack = new List<int>();
		var made = -1;
		var n = 0;
		while ( n < _lines.Length && _lines[n].Trim() == "" ) n++;
		if ( n >= _lines.Length || !_lines[n].Trim().StartsWith( "HIERARCHY", System.StringComparison.OrdinalIgnoreCase ) )
		{
			Error = "This isn't a BVH: it should start with HIERARCHY";
			return;
		}
		for ( n = n + 1; n < _lines.Length; n++ )
		{
			Words( _lines[n], words );
			if ( words.Count == 0 ) continue;
			var word = words[0].ToUpperInvariant();
			if ( word == "MOTION" ) break;
			if ( word == "ROOT" || word == "JOINT" )
			{
				if ( words.Count < 2 )
				{
					Error = "Line " + (n + 1) + ": a joint without a name";
					return;
				}
				var parent = stack.Count > 0 ? stack[stack.Count - 1] : -1;
				if ( word == "JOINT" && parent < 0 )
				{
					Error = "Line " + (n + 1) + ": a JOINT outside any joint";
					return;
				}
				var name = words[1];
				for ( int w = 2; w < words.Count; w++ ) name += " " + words[w];
				made = Source.Add( name, word == "ROOT" && stack.Count == 0 ? -1 : parent, Vector3.Zero, Rotation.Identity, 1f );
				if ( Source.Count > 1000 )
				{
					Error = "It has more than 1,000 joints";
					return;
				}
			}
			else if ( word == "END" ) made = -2;
			else if ( word == "{" )
			{
				stack.Add( made );
				made = -1;
			}
			else if ( word == "}" )
			{
				if ( stack.Count == 0 )
				{
					Error = "Line " + (n + 1) + ": a } with no { before it";
					return;
				}
				stack.RemoveAt( stack.Count - 1 );
			}
			else if ( word == "OFFSET" )
			{
				var joint = stack.Count > 0 ? stack[stack.Count - 1] : -1;
				if ( words.Count < 4 )
				{
					Error = "Line " + (n + 1) + ": OFFSET needs three numbers";
					return;
				}
				var x = PicassoAnimationNumbers.ParseAll( words[1] );
				var y = PicassoAnimationNumbers.ParseAll( words[2] );
				var z = PicassoAnimationNumbers.ParseAll( words[3] );
				if ( float.IsNaN( x ) || float.IsNaN( y ) || float.IsNaN( z ) )
				{
					Error = "Line " + (n + 1) + ": OFFSET needs three numbers";
					return;
				}
				if ( joint >= 0 ) Source.RestOffsets[joint] = new Vector3( x, y, z );
			}
			else if ( word == "CHANNELS" )
			{
				var joint = stack.Count > 0 ? stack[stack.Count - 1] : -1;
				if ( joint < 0 )
				{
					Error = "Line " + (n + 1) + ": CHANNELS outside a joint";
					return;
				}
				for ( int w = 2; w < words.Count; w++ )
				{
					var kind = KindOf( words[w] );
					if ( kind < 0 )
					{
						Error = "Line " + (n + 1) + ": \"" + words[w] + "\" isn't a channel (Xposition to Zrotation)";
						return;
					}
					_channelJoint.Add( joint );
					_channelKind.Add( kind );
				}
			}
		}
		if ( Source.Count == 0 )
		{
			Error = "It has no joints (no ROOT)";
			return;
		}
		if ( n >= _lines.Length )
		{
			Error = "It has no MOTION part: copy the whole file";
			return;
		}

		// Frames: N, Frame Time: t
		var frames = -1;
		var frameTime = -1f;
		for ( n = n + 1; n < _lines.Length && (frames < 0 || frameTime < 0f); n++ )
		{
			var line = _lines[n].Trim();
			if ( line == "" ) continue;
			var colon = line.IndexOf( ':' );
			if ( colon < 0 ) break;
			var key = line.Substring( 0, colon ).Trim().ToLowerInvariant();
			var value = PicassoAnimationNumbers.ParseAll( line.Substring( colon + 1 ).Trim() );
			if ( key == "frames" ) frames = float.IsNaN( value ) ? 0 : (int)value;
			else if ( key == "frame time" ) frameTime = float.IsNaN( value ) ? 0f : value;
		}
		if ( frames <= 0 || frameTime <= 0f )
		{
			Error = "The MOTION part needs \"Frames:\" and \"Frame Time:\" lines";
			return;
		}
		_motion = n;
		// The frame lines there are (blank lines at the end aside)
		var last = _lines.Length - 1;
		while ( last >= _motion && _lines[last].Trim() == "" ) last--;
		var lines = Math.Min( frames, last - _motion + 1 );
		if ( lines <= 0 )
		{
			Error = "It has no frames: copy the whole file";
			return;
		}

		var fps = 1f / frameTime;
		_stride = Math.Max( 1, (int)MathF.Ceiling( fps / PicassoAnimationLimits.MostKeysPerSecond - 0.01f ) );
		Source.Fps = fps / _stride;
		var kept = (lines + _stride - 1) / _stride;
		var most = (int)MathF.Floor( PicassoAnimationLimits.MostSeconds * Source.Fps ) + 1;
		if ( kept > most )
		{
			kept = most;
			Source.Note = "Cut to the first " + (int)PicassoAnimationLimits.MostSeconds + " seconds, the most an animation lasts";
		}
		Source.Allocate( kept );

		var count = Source.Count;
		_hasPosition = new bool[count];
		_rotation = new Rotation[count];
		_position = new Vector3[count];
		_values = new float[_channelKind.Count];
		for ( int c = 0; c < _channelKind.Count; c++ )
			if ( _channelKind[c] < 3 ) _hasPosition[_channelJoint[c]] = true;
		_phase = 1;
	}

	void Motion()
	{
		var count = Source.Count;
		var channels = _channelKind.Count;
		var x = new Vector3( 1f, 0f, 0f );
		var y = new Vector3( 0f, 1f, 0f );
		var z = new Vector3( 0f, 0f, 1f );
		for ( int step = 0; step < FramesPerStep && _frame < Source.Frames; step++ )
		{
			var n = _motion + _frame * _stride;
			var line = _lines[n];
			var found = Numbers( line, _values );
			if ( found != channels )
			{
				Error = found < 0 ? "Frame " + (_frame * _stride + 1) + " has something that isn't a number" : "Frame " + (_frame * _stride + 1) + " has " + found + " numbers; its skeleton needs " + channels;
				Done = true;
				return;
			}
			for ( int j = 0; j < count; j++ )
			{
				_rotation[j] = Rotation.Identity;
				_position[j] = _hasPosition[j] ? Vector3.Zero : Source.RestOffsets[j];
			}
			for ( int c = 0; c < channels; c++ )
			{
				var j = _channelJoint[c];
				var v = _values[c];
				int kind = _channelKind[c];
				switch ( kind )
				{
					case 0:
						_position[j] = new Vector3( v, _position[j].y, _position[j].z );
						break;
					case 1:
						_position[j] = new Vector3( _position[j].x, v, _position[j].z );
						break;
					case 2:
						_position[j] = new Vector3( _position[j].x, _position[j].y, v );
						break;
					case 3:
						_rotation[j] = _rotation[j] * Rotation.FromAxis( x, v );
						break;
					case 4:
						_rotation[j] = _rotation[j] * Rotation.FromAxis( y, v );
						break;
					default:
						_rotation[j] = _rotation[j] * Rotation.FromAxis( z, v );
						break;
				}
			}
			var at = _frame * count;
			for ( int j = 0; j < count; j++ )
			{
				Source.Rotations[at + j] = _rotation[j];
				Source.Offsets[at + j] = _position[j];
			}
			_frame++;
		}
		Progress = Source.Frames == 0 ? 1f : (float)_frame / Source.Frames;
		if ( _frame >= Source.Frames ) Done = true;
	}

	// The numbers on a line into values (as many as fit); returns how many there were
	static int Numbers( string line, float[] values )
	{
		var found = 0;
		var start = -1;
		for ( int i = 0; i <= line.Length; i++ )
		{
			var gap = i == line.Length || line[i] == ' ' || line[i] == '\t' || line[i] == '\r' || line[i] == ',';
			if ( !gap )
			{
				if ( start < 0 ) start = i;
				continue;
			}
			if ( start < 0 ) continue;
			var value = PicassoAnimationNumbers.Parse( line, start, i );
			if ( found < values.Length ) values[found] = float.IsNaN( value ) ? 0f : value;
			if ( float.IsNaN( value ) ) return -1;
			found++;
			start = -1;
		}
		return found;
	}

	static int KindOf( string channel )
	{
		switch ( channel.ToLowerInvariant() )
		{
			case "xposition": return 0;
			case "yposition": return 1;
			case "zposition": return 2;
			case "xrotation": return 3;
			case "yrotation": return 4;
			case "zrotation": return 5;
		}
		return -1;
	}

	static void Words( string line, List<string> into )
	{
		into.Clear();
		var start = -1;
		for ( int i = 0; i <= line.Length; i++ )
		{
			var gap = i == line.Length || char.IsWhiteSpace( line[i] );
			if ( gap )
			{
				if ( start >= 0 ) into.Add( line.Substring( start, i - start ) );
				start = -1;
			}
			else if ( start < 0 ) start = i;
		}
	}
}
