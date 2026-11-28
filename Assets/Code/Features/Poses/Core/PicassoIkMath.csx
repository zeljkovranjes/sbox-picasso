/// <summary>
/// The quaternion and vector helpers the pose editor's IK solver needs, with Unreal PBIK's tolerances. Quaternions are
/// s&amp;box <c>Rotation</c> values used as plain 4-vectors where the solver adds or scales them (the engine's
/// <c>+</c> and <c>* float</c> mean other things). Engine-free.
/// </summary>
public static class PicassoIkMath
{
	public const float SmallNumber = 1e-8f;
	public const float KindaSmallNumber = 1e-4f;
	/// <summary>The solver's mass scale for centimetres (PBIK::GLOBAL_UNITS); s&amp;box inches are close enough.</summary>
	public const float GlobalUnits = 100f;

	public static float Radians( float degrees ) => degrees * (MathF.PI / 180f);
	public static float Degrees( float radians ) => radians * (180f / MathF.PI);
	public static bool NearlyZero( float value ) => MathF.Abs( value ) <= SmallNumber;
	public static bool NearlyEqual( float a, float b ) => MathF.Abs( a - b ) <= SmallNumber;

	/// <summary>A C2 continuous ease out over 0 to 1.</summary>
	public static float CircularEaseOut( float t ) => MathF.Sqrt( MathF.Max( 0f, 1f - (t - 1f) * (t - 1f) ) );

	public static Vector3 Lerp( Vector3 a, Vector3 b, float alpha ) => a + (b - a) * alpha;

	/// <summary>Unit vector, or zero when shorter than <see cref="SmallNumber"/>.</summary>
	public static Vector3 SafeNormal( Vector3 v )
	{
		var square = v.x * v.x + v.y * v.y + v.z * v.z;
		if ( square == 1f ) return v;
		if ( square < SmallNumber ) return Vector3.Zero;
		return v * (1f / MathF.Sqrt( square ));
	}

	/// <summary><paramref name="v"/> no longer than <paramref name="most"/> (zero below <see cref="KindaSmallNumber"/>).</summary>
	public static Vector3 ClampLength( Vector3 v, float most )
	{
		if ( most < KindaSmallNumber ) return Vector3.Zero;
		var square = v.x * v.x + v.y * v.y + v.z * v.z;
		if ( square > most * most ) return v * (most / MathF.Sqrt( square ));
		return v;
	}

	/// <summary><paramref name="v"/> without its part along the unit <paramref name="normal"/>.</summary>
	public static Vector3 PlaneProject( Vector3 v, Vector3 normal ) => v - normal * Vector3.Dot( v, normal );

	public static float Acos( float value ) => MathF.Acos( Math.Clamp( value, -1f, 1f ) );

	/// <summary>The quaternion's 4-vector length.</summary>
	public static float Size( Rotation q ) => MathF.Sqrt( q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w );

	public static Rotation Normalize( Rotation q )
	{
		var size = Size( q );
		if ( size < SmallNumber ) return Rotation.Identity;
		var s = 1f / size;
		return new Rotation( q.x * s, q.y * s, q.z * s, q.w * s );
	}

	public static Rotation Scale( Rotation q, float s ) => new Rotation( q.x * s, q.y * s, q.z * s, q.w * s );

	public static Rotation Add( Rotation a, Rotation b ) => new Rotation( a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w );

	/// <summary>A pure quaternion (w 0) from a vector, for the solver's infinitesimal rotations.</summary>
	public static Rotation Pure( Vector3 v ) => new Rotation( v.x, v.y, v.z, 0f );

	/// <summary>Unreal's FQuat::FastLerp: a 4-vector lerp along the shorter way, not normalised.</summary>
	public static Rotation FastLerp( Rotation a, Rotation b, float alpha )
	{
		var dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
		var bias = dot >= 0f ? 1f : -1f;
		var keep = 1f - alpha;
		var take = alpha * bias;
		return new Rotation( a.x * keep + b.x * take, a.y * keep + b.y * take, a.z * keep + b.z * take, a.w * keep + b.w * take );
	}

	/// <summary>Spherical blend (the engine's, clamped).</summary>
	public static Rotation Slerp( Rotation a, Rotation b, float alpha ) => Rotation.Slerp( a, b, alpha, true );

	/// <summary>The rotation about the unit <paramref name="axis"/> by <paramref name="radians"/>.</summary>
	public static Rotation AxisAngle( Vector3 axis, float radians )
	{
		var half = radians * 0.5f;
		var s = MathF.Sin( half );
		return new Rotation( axis.x * s, axis.y * s, axis.z * s, MathF.Cos( half ) );
	}

	/// <summary>The shortest rotation turning unit <paramref name="from"/> onto unit <paramref name="to"/> (FQuat::FindBetweenNormals).</summary>
	public static Rotation Between( Vector3 from, Vector3 to )
	{
		var w = 1f + Vector3.Dot( from, to );
		Rotation result;
		if ( w >= 1e-6f )
		{
			var c = Vector3.Cross( from, to );
			result = new Rotation( c.x, c.y, c.z, w );
		}
		else
		{
			// Opposite: half a turn about any axis square to from
			result = MathF.Abs( from.x ) > MathF.Abs( from.y ) ? new Rotation( -from.z, 0f, from.x, 0f ) : new Rotation( 0f, -from.z, from.y, 0f );
		}
		return Normalize( result );
	}

	/// <summary>The rotation turning <paramref name="from"/> onto <paramref name="to"/>, any lengths (FQuat::FindBetweenVectors).</summary>
	public static Rotation BetweenVectors( Vector3 from, Vector3 to ) => Between( SafeNormal( from ), SafeNormal( to ) );
}
