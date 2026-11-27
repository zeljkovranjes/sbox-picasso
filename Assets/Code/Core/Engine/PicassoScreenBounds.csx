/// <summary>
/// Screen rectangles (screen pixels) of things in the 3D view, for popups to keep clear of
/// (<see cref="PicassoKeepClear"/>): a box's corners, or a body's bones padded by a limb's thickness. Points behind
/// the camera are left out; nothing in front gives an empty rectangle.
/// </summary>
public static class PicassoScreenBounds
{
	/// <summary>The screen rectangle of a world box's eight corners.</summary>
	public static Rect OfBox( CameraComponent camera, BBox box )
	{
		var left = float.MaxValue;
		var top = float.MaxValue;
		var right = float.MinValue;
		var bottom = float.MinValue;
		for ( int c = 0; c < 8; c++ )
		{
			var corner = new Vector3( (c & 1) == 0 ? box.Mins.x : box.Maxs.x, (c & 2) == 0 ? box.Mins.y : box.Maxs.y, (c & 4) == 0 ? box.Mins.z : box.Maxs.z );
			if ( Vector3.Dot( camera.WorldRotation.Forward, corner - camera.WorldPosition ) <= 0f ) continue;
			var at = camera.PointToScreenPixels( corner );
			left = MathF.Min( left, at.x );
			top = MathF.Min( top, at.y );
			right = MathF.Max( right, at.x );
			bottom = MathF.Max( bottom, at.y );
		}
		return left <= right ? new Rect( left, top, right - left, bottom - top ) : new Rect( 0f, 0f, 0f, 0f );
	}

	/// <summary>
	/// The screen rectangle of <paramref name="body"/>'s posed bones that <paramref name="takes"/> accepts (by name;
	/// null: all), each grown by <paramref name="pad"/> inches round it.
	/// </summary>
	public static Rect OfBones( CameraComponent camera, SkinnedModelRenderer body, System.Func<string, bool> takes, float pad )
	{
		var model = body.SceneModel;
		if ( model is null || body.Model is null ) return new Rect( 0f, 0f, 0f, 0f );

		var up = camera.WorldRotation.Up * pad;
		var left = float.MaxValue;
		var top = float.MaxValue;
		var right = float.MinValue;
		var bottom = float.MinValue;
		var bones = body.Model.BoneCount;
		for ( int b = 0; b < bones; b++ )
		{
			if ( takes is not null && !takes.Invoke( body.Model.GetBoneName( b ) ) ) continue;
			var world = model.GetBoneWorldTransform( b ).Position;
			if ( Vector3.Dot( camera.WorldRotation.Forward, world - camera.WorldPosition ) <= 0f ) continue;
			var at = camera.PointToScreenPixels( world );
			var reach = (camera.PointToScreenPixels( world + up ) - at).Length;
			left = MathF.Min( left, at.x - reach );
			top = MathF.Min( top, at.y - reach );
			right = MathF.Max( right, at.x + reach );
			bottom = MathF.Max( bottom, at.y + reach );
		}
		return left <= right ? new Rect( left, top, right - left, bottom - top ) : new Rect( 0f, 0f, 0f, 0f );
	}
}
