/// <summary>
/// Draws a beam layer (<c>Beam()</c>): its kept points (<see cref="PicassoFxSwarm"/>, from the joint to its
/// <c>ToJoint</c> or the last shot, at most <see cref="PicassoFxCaps.BeamMostSegments"/> segments) as camera-facing
/// line segments, one <see cref="PicassoFxLines"/> line each, so every segment takes its own colour (gradient, colour
/// mode, rainbow), width (Size to SizeEnd) and brightness. Nothing is allocated per frame once its lines are made.
/// </summary>
public sealed class PicassoFxBeamDrawer
{
	PicassoFxLines _lines;

	public PicassoFxBeamDrawer( GameObject root )
	{
		_lines = root.Components.Create<PicassoFxLines>();
	}

	/// <summary>Draws <paramref name="layer"/>'s points placed at <paramref name="place"/> in <paramref name="facing"/>'s frame; <paramref name="shown"/> false draws nothing.</summary>
	public void Draw( PicassoFxLayer layer, Vector3 place, Rotation facing, bool shown )
	{
		var s = layer.Swarm;
		var segments = shown ? Math.Min( s.Count - 1, PicassoFxCaps.BeamMostSegments ) : 0;
		if ( segments < 0 ) segments = 0;
		_lines.Use( segments );
		_lines.Blend( !layer.Solid );
		for ( int i = 0; i < segments; i++ )
		{
			_lines.Size( i, 2 );
			var points = _lines.Points( i );
			points[0] = At( s, i, place, facing );
			points[1] = At( s, i + 1, place, facing );
			var alpha = Math.Clamp( (s.OutAlpha[i] + s.OutAlpha[i + 1]) * 0.5f, 0f, 1f );
			var colour = new Color( s.OutR[i], s.OutG[i], s.OutB[i], alpha );
			var width = MathF.Min( (s.OutSize[i] + s.OutSize[i + 1]) * 0.5f, PicassoFxCaps.BeamMostWidth * PicassoFxCaps.MostScale );
			_lines.Set( i, colour, width );
			_lines.Show( i, true );
		}

		_lines.Draw();
	}

	static Vector3 At( PicassoFxSwarm s, int i, Vector3 place, Rotation facing )
	{
		var at = s.Local ? place + facing * new Vector3( s.Pz[i], -s.Px[i], s.Py[i] ) : new Vector3( s.Px[i], s.Py[i], s.Pz[i] );
		return at + facing * new Vector3( s.OutZ[i], -s.OutX[i], s.OutY[i] );
	}

	/// <summary>Hides it from your own first-person camera.</summary>
	public void HideFromViewer( bool hide ) => _lines.HideFromViewer( hide );
}
