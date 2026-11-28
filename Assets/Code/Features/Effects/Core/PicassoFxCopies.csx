/// <summary>
/// Where a sprite's mirror and radial copies go (<c>layer.Mirror</c>, <c>layer.Radial</c>): copy 0 is the sprite
/// itself; the radial copies turn round the layer's out axis (the way its <c>Facing</c> points: with Facing.Up they
/// circle the body), each also mirrored left to right across the layer's middle when Mirror is on. At most
/// <see cref="PicassoFxCaps.MostCopies"/> together, one level only; each copy is drawn as a sprite and counts as one.
/// </summary>
public static class PicassoFxCopies
{
	/// <summary>How many copies (the sprite itself included) <paramref name="mirror"/> and <paramref name="radial"/> make, held to the cap.</summary>
	public static int Count( bool mirror, int radial )
	{
		var turns = RadialOf( mirror, radial );
		return mirror ? turns * 2 : turns;
	}

	/// <summary>How many turns round the axis are kept (radial held so the copies stay within the cap).</summary>
	public static int RadialOf( bool mirror, int radial )
	{
		var most = mirror ? PicassoFxCaps.MostCopies / 2 : PicassoFxCaps.MostCopies;
		return Math.Clamp( radial, 1, most );
	}

	/// <summary>Copy <paramref name="copy"/> of a sprite at <paramref name="at"/> on a layer at <paramref name="place"/> turned <paramref name="facing"/>.</summary>
	public static Vector3 Place( Vector3 at, Vector3 place, Rotation facing, int copy, bool mirror, int turns )
	{
		if ( copy <= 0 || turns < 1 ) return at;
		var d = at - place;
		var turn = copy % turns;
		if ( mirror && copy >= turns )
		{
			var side = facing * new Vector3( 0f, 1f, 0f );
			d = d - side * (2f * Vector3.Dot( d, side ));
		}
		if ( turn > 0 ) d = Rotation.FromAxis( facing * new Vector3( 1f, 0f, 0f ), 360f * turn / turns ) * d;
		return place + d;
	}

	/// <summary>The extra roll a copy's sprite gets, degrees (radial copies turn with their place; mirrored ones roll the other way).</summary>
	public static float Roll( float roll, int copy, bool mirror, int turns )
	{
		if ( copy <= 0 || turns < 1 ) return roll;
		var turned = roll + 360f * (copy % turns) / turns;
		return mirror && copy >= turns ? -turned : turned;
	}
}
