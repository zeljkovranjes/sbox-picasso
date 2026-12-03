/// <summary>
/// Numbers for what the Weapons window's gizmo places (<see cref="PicassoWeaponPropTarget"/>,
/// <see cref="PicassoWeaponStickerTarget"/>): a placing kept for undo is an array of its numbers.
/// </summary>
public static class PicassoWeaponGizmoNumbers
{
	/// <summary>Whether two placings are the same.</summary>
	public static bool Same( float[] a, float[] b )
	{
		if ( a is null || b is null || a.Length != b.Length ) return false;
		for ( var i = 0; i < a.Length; i++ )
		{
			if ( a[i] != b[i] ) return false;
		}

		return true;
	}

	/// <summary>To the thousandth the skin's code keeps, so a value read back is the one written.</summary>
	public static float Round( float value ) => MathF.Round( value * 1000f ) / 1000f;
}
