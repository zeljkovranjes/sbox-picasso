/// <summary>
/// One piece of the body's volume, in the model's space at its bind pose: a capsule (a segment and a radius) or a
/// turned box, as the player model's physics describes it, or a turned ellipsoid round the part's own mesh where the
/// physics is too rough to fit to (the head, the neck). What auto-fit keeps cosmetics out of, and how big a part is.
/// </summary>
public sealed class PicassoBodyVolume
{
	/// <summary>The bone it belongs to.</summary>
	public string Bone { get; set; } = "";

	/// <summary>Whether it is a box, or an ellipsoid; else a capsule.</summary>
	public bool IsBox { get; set; }
	public bool IsEllipsoid { get; set; }

	/// <summary>A capsule: its segment's ends and its radius.</summary>
	public Vector3 A { get; set; }
	public Vector3 B { get; set; }
	public float Radius { get; set; }

	/// <summary>A box or an ellipsoid: its centre, half size (its radii, for an ellipsoid) and turn.</summary>
	public Vector3 Centre { get; set; }
	public Vector3 Half { get; set; }
	public Rotation Turn { get; set; } = Rotation.Identity;

	bool Turned => IsBox || IsEllipsoid;

	/// <summary>Its size: a capsule's length end to end, a box's or an ellipsoid's longest side.</summary>
	public float Size => Turned ? MathF.Max( Half.x, MathF.Max( Half.y, Half.z ) ) * 2f : (B - A).Length + Radius * 2f;

	/// <summary>Its middle.</summary>
	public Vector3 Middle => Turned ? Centre : (A + B) * 0.5f;

	/// <summary>How deep <paramref name="point"/> is inside it (0 or less: outside).</summary>
	public float Depth( Vector3 point )
	{
		if ( IsEllipsoid )
		{
			// How far out it is in radii, against the ellipsoid's shortest radius: exact on its axes, close between
			var local = Turn.Inverse * (point - Centre);
			var reach = new Vector3( local.x / Half.x, local.y / Half.y, local.z / Half.z ).Length;
			return (1f - reach) * MathF.Min( Half.x, MathF.Min( Half.y, Half.z ) );
		}

		if ( IsBox )
		{
			var local = Turn.Inverse * (point - Centre);
			var x = Half.x - MathF.Abs( local.x );
			var y = Half.y - MathF.Abs( local.y );
			var z = Half.z - MathF.Abs( local.z );
			return MathF.Min( x, MathF.Min( y, z ) );
		}

		var along = B - A;
		var length = along.LengthSquared;
		var t = length > 0f ? Math.Clamp( Vector3.Dot( point - A, along ) / length, 0f, 1f ) : 0f;
		return Radius - (point - (A + along * t)).Length;
	}
}
