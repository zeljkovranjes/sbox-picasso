/// <summary>
/// <c>shape.Morph( from, to, amount )</c>: makes the shape a blend between two others, each resampled along its
/// outline to <see cref="PicassoFxCaps.MorphPoints"/> points (so any two shapes blend, whatever their points), as one
/// stroke, closed when both start closed. Rebuilt at most once a frame a shape, and not at all when nothing changed.
/// </summary>
public sealed class PicassoFxMorph
{
	PicassoFxShapeGeometry _a = new PicassoFxShapeGeometry();
	PicassoFxShapeGeometry _b = new PicassoFxShapeGeometry();

	// What each shape was last built from, and when, by the target's id (a few shapes an effect)
	List<int> _targets = new List<int>();
	List<float> _builtAt = new List<float>();
	List<long> _builtFrom = new List<long>();

	/// <summary>Makes <paramref name="target"/> the blend at <paramref name="amount"/> (0 all <paramref name="from"/>, 1 all <paramref name="to"/>) at effect time <paramref name="now"/>; false when either shape has no outline.</summary>
	public bool Build( PicassoFxShape target, PicassoFxShape from, PicassoFxShape to, float amount, float now )
	{
		if ( target is null || from is null || to is null ) return false;
		amount = float.IsFinite( amount ) ? Math.Clamp( amount, 0f, 1f ) : 0f;
		// The same blend as last time, or a second one this frame: kept as it is
		long made = ((long)from.Id * 7919L + from.Version) * 1000003L + ((long)to.Id * 7919L + to.Version) * 1009L + (long)MathF.Round( amount * 1000f );
		var slot = _targets.IndexOf( target.Id );
		if ( slot >= 0 && (_builtAt[slot] == now || _builtFrom[slot] == made) ) return true;
		if ( !_a.Use( from ) || !_b.Use( to ) ) return false;

		var closed = Closed( from ) && Closed( to );
		target.Clear();
		var points = PicassoFxCaps.MorphPoints;
		for ( int i = 0; i < points; i++ )
		{
			float share = closed ? (float)i / points : (float)i / (points - 1);
			_a.Along( share );
			_b.Along( share );
			target.Point( _a.X + (_b.X - _a.X) * amount, _a.Y + (_b.Y - _a.Y) * amount, _a.Z + (_b.Z - _a.Z) * amount );
		}
		if ( closed ) target.EndLoop();
		else target.EndLine();

		if ( slot < 0 )
		{
			_targets.Add( target.Id );
			_builtAt.Add( now );
			_builtFrom.Add( made );
		}
		else
		{
			_builtAt[slot] = now;
			_builtFrom[slot] = made;
		}
		return true;
	}

	static bool Closed( PicassoFxShape shape ) => shape.StrokeCount > 0 && shape.StrokeKinds[0] != PicassoFxShape.Open;
}
