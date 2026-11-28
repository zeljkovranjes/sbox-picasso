/// <summary>
/// A spring chain hanging from a joint (<c>Chain( Joint.Hips, 8, 3 )</c>: a tail, a ribbon, a pony tail), drawn as a
/// line from the joint to its <see cref="Tip"/>. Verlet points under gravity, held to their segment's length, pulled
/// towards their rest shape (<see cref="Direction"/> in the body's frame) by <see cref="Stiffness"/>, slowed by
/// <see cref="Damping"/>. It steps in fixed 1/120 s steps (at most 8 a frame, the rest of a long frame dropped), so it
/// moves the same at 30 or 240 frames a second; a joint that jumps far (a teleport) puts it back at rest. At most
/// <see cref="PicassoFxCaps.ChainMostSegments"/> segments of at most <see cref="PicassoFxCaps.ChainMostSegmentLength"/>.
/// Engine-free; the run draws it and places its tip anchor.
/// </summary>
public sealed class PicassoFxChain
{
	public const float StepSeconds = 1f / 120f;
	public const int MostSteps = 8;
	const int Points = PicassoFxCaps.ChainMostSegments + 1;
	const float TeleportDistance = 200f;
	const int Iterations = 4;

	public float[] X { get; set; } = new float[Points];
	public float[] Y { get; set; } = new float[Points];
	public float[] Z { get; set; } = new float[Points];
	float[] _ox = new float[Points];
	float[] _oy = new float[Points];
	float[] _oz = new float[Points];
	float _carry;
	bool _placed;

	/// <summary>Which of the effect's chains it is (0 to 3): its tip's anchor.</summary>
	public int Index { get; set; }
	public int Joint { get; set; } = PicassoFxJoints.Hips;
	public int Segments { get; private set; } = 4;
	public float Length { get; private set; } = 4f;
	public float Stiffness { get; private set; } = 0.3f;
	public float Damping { get; private set; } = 0.03f;
	public float Gravity { get; private set; } = 386f;
	/// <summary>Its rest way in the body's frame: x forward, y left, z up (straight down unless set).</summary>
	public Vector3 Direction { get; private set; } = new Vector3( 0f, 0f, -1f );
	public Color Colour { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public Color ColourEnd { get; set; } = new Color( 1f, 1f, 1f, 1f );
	public float Width { get; private set; } = 1f;
	public float WidthEnd { get; private set; } = 1f;
	public bool Off { get; set; }

	/// <summary>Its tip's anchor: a joint value (<see cref="PicassoFxAnchors.ChainTip"/> + <see cref="Index"/>) layers can sit on.</summary>
	public int Tip => PicassoFxAnchors.ChainTip + Index;

	public void SetSegments( float v ) => Segments = Math.Clamp( (int)PicassoFxCaps.Clean( v ), 1, PicassoFxCaps.ChainMostSegments );
	public void SetLength( float v ) => Length = Math.Clamp( PicassoFxCaps.Clean( v ), 0.1f, PicassoFxCaps.ChainMostSegmentLength );
	public void SetStiffness( float v ) => Stiffness = Math.Clamp( PicassoFxCaps.Clean( v ), 0f, 1f );
	public void SetDamping( float v ) => Damping = Math.Clamp( PicassoFxCaps.Clean( v ), 0f, 1f );
	public void SetGravity( float v ) => Gravity = Math.Clamp( PicassoFxCaps.Clean( v ), -PicassoFxLayer.MaxGravity, 2f * PicassoFxLayer.MaxGravity );
	public void SetWidth( float v ) => Width = Math.Clamp( PicassoFxCaps.Clean( v ), PicassoFxLayer.MinWidth, PicassoFxLayer.MaxWidth );
	public void SetWidthEnd( float v ) => WidthEnd = Math.Clamp( PicassoFxCaps.Clean( v ), PicassoFxLayer.MinWidth, PicassoFxLayer.MaxWidth );

	/// <summary>Its rest way (any length; none: straight down).</summary>
	public void SetDirection( Vector3 v )
	{
		var x = PicassoFxCaps.Clean( v.x );
		var y = PicassoFxCaps.Clean( v.y );
		var z = PicassoFxCaps.Clean( v.z );
		var length = MathF.Sqrt( x * x + y * y + z * z );
		Direction = length > 0.0001f ? new Vector3( x / length, y / length, z / length ) : new Vector3( 0f, 0f, -1f );
	}

	/// <summary>
	/// Moves it on <paramref name="dt"/> seconds with its root at <paramref name="root"/>, the body facing
	/// <paramref name="facing"/>, <paramref name="scale"/> times the citizen's size.
	/// </summary>
	public void Step( Vector3 root, Rotation facing, float scale, float dt )
	{
		if ( !PicassoFxCaps.Finite( root ) ) return;
		scale = PicassoFxCaps.CleanScale( scale );
		var rest = facing * Direction;
		var length = Length * scale;
		var dx = X[0] - root.x;
		var dy = Y[0] - root.y;
		var dz = Z[0] - root.z;
		if ( !_placed || dx * dx + dy * dy + dz * dz > TeleportDistance * TeleportDistance ) Rest( root, rest, length );

		_carry = MathF.Min( _carry + (float.IsFinite( dt ) ? Math.Max( dt, 0f ) : 0f), StepSeconds * MostSteps );
		// The root moves evenly across this frame's steps
		var fromX = X[0];
		var fromY = Y[0];
		var fromZ = Z[0];
		var steps = (int)(_carry / StepSeconds);
		for ( int s = 1; s <= steps; s++ )
		{
			var f = (float)s / steps;
			Substep( fromX + (root.x - fromX) * f, fromY + (root.y - fromY) * f, fromZ + (root.z - fromZ) * f, rest, length );
		}
		_carry -= steps * StepSeconds;
		if ( steps == 0 )
		{
			X[0] = root.x;
			Y[0] = root.y;
			Z[0] = root.z;
		}
	}

	void Substep( float rx, float ry, float rz, Vector3 rest, float length )
	{
		var h = StepSeconds;
		var keep = 1f - Damping;
		var fall = Gravity * h * h;
		X[0] = rx;
		Y[0] = ry;
		Z[0] = rz;
		_ox[0] = rx;
		_oy[0] = ry;
		_oz[0] = rz;
		var pull = Stiffness * 0.25f;
		for ( int i = 1; i <= Segments; i++ )
		{
			var x = X[i];
			var y = Y[i];
			var z = Z[i];
			var nx = x + (x - _ox[i]) * keep;
			var ny = y + (y - _oy[i]) * keep;
			var nz = z + (z - _oz[i]) * keep - fall;
			// Towards its rest place: straight on from the point before it along the rest way
			var tx = X[i - 1] + rest.x * length;
			var ty = Y[i - 1] + rest.y * length;
			var tz = Z[i - 1] + rest.z * length;
			nx += (tx - nx) * pull;
			ny += (ty - ny) * pull;
			nz += (tz - nz) * pull;
			_ox[i] = x;
			_oy[i] = y;
			_oz[i] = z;
			X[i] = nx;
			Y[i] = ny;
			Z[i] = nz;
		}

		for ( int k = 0; k < Iterations; k++ )
		{
			for ( int i = 1; i <= Segments; i++ )
			{
				var ax = X[i] - X[i - 1];
				var ay = Y[i] - Y[i - 1];
				var az = Z[i] - Z[i - 1];
				var d = MathF.Sqrt( ax * ax + ay * ay + az * az );
				if ( d < 0.0001f )
				{
					X[i] = X[i - 1] + rest.x * length;
					Y[i] = Y[i - 1] + rest.y * length;
					Z[i] = Z[i - 1] + rest.z * length;
					continue;
				}
				// The root is held; every other point takes the whole correction (a chain hangs from its root)
				var f = length / d;
				X[i] = X[i - 1] + ax * f;
				Y[i] = Y[i - 1] + ay * f;
				Z[i] = Z[i - 1] + az * f;
			}
		}

		for ( int i = 0; i <= Segments; i++ )
		{
			if ( float.IsFinite( X[i] ) && float.IsFinite( Y[i] ) && float.IsFinite( Z[i] ) ) continue;
			Rest( new Vector3( rx, ry, rz ), rest, length );
			return;
		}
	}

	// Straight along its rest way, still
	void Rest( Vector3 root, Vector3 rest, float length )
	{
		for ( int i = 0; i < Points; i++ )
		{
			X[i] = root.x + rest.x * length * i;
			Y[i] = root.y + rest.y * length * i;
			Z[i] = root.z + rest.z * length * i;
			_ox[i] = X[i];
			_oy[i] = Y[i];
			_oz[i] = Z[i];
		}
		_placed = true;
		_carry = 0f;
	}

	/// <summary>Where point <paramref name="i"/> is (0 the root, <see cref="Segments"/> the tip).</summary>
	public Vector3 Point( int i )
	{
		i = Math.Clamp( i, 0, Segments );
		return new Vector3( X[i], Y[i], Z[i] );
	}

	/// <summary>Where its tip is.</summary>
	public Vector3 End => Point( Segments );
}
