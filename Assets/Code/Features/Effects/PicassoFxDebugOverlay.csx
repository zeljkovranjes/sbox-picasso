/// <summary>
/// The authoring overlay (<c>Debug.Show = true</c>, or the code window's overlay button): drawn with the scene's
/// debug overlay for the wearer only, only while the code window is open, never for others. Joint markers with their
/// names, each layer's place and axes (red right, green up, blue out), its emit shape, path and chains, the planes
/// its sprites last hit, and a small panel per effect: sprites against their cap, instructions against the budget,
/// traces, lights and decals, and the frame's cost. Lines are drawn each frame from what is already there; the panel's
/// text is written again at most <see cref="PicassoFxCaps.DebugTextSeconds"/>. Nothing runs while it is off.
/// </summary>
public sealed class PicassoFxDebugOverlay
{
	// Emit circles are drawn with this many segments
	const int CircleSegments = 16;
	Color _marker = new Color( 1f, 1f, 1f, 0.8f );
	Color _faint = new Color( 1f, 1f, 1f, 0.35f );
	Color _axisX = new Color( 0.93f, 0.27f, 0.3f, 1f );
	Color _axisY = new Color( 0.45f, 0.82f, 0.25f, 1f );
	Color _axisZ = new Color( 0.25f, 0.55f, 0.95f, 1f );
	Color _hit = new Color( 1f, 0.75f, 0.2f, 1f );

	PicassoFxJoints _joints = new PicassoFxJoints();
	string _panel = "";
	float _panelAt = -100f;

	/// <summary>Draws the overlay for <paramref name="effect"/> on <paramref name="body"/> in <paramref name="scene"/>.</summary>
	public void Draw( Scene scene, PicassoFxBody body, PicassoFxEffect effect, PicassoFxDebug debug, List<PicassoFxChain> chains )
	{
		var overlay = scene.DebugOverlay;
		var scale = body.Scale;
		var tick = 1.5f * scale;

		// Joints, each a small cross with its name
		var names = _joints.Names;
		for ( int j = 0; j < names.Count; j++ )
		{
			body.Locate( j );
			var at = body.At;
			overlay.Line( at - new Vector3( tick, 0f, 0f ), at + new Vector3( tick, 0f, 0f ), _faint, overlay: true );
			overlay.Line( at - new Vector3( 0f, tick, 0f ), at + new Vector3( 0f, tick, 0f ), _faint, overlay: true );
			overlay.Line( at - new Vector3( 0f, 0f, tick ), at + new Vector3( 0f, 0f, tick ), _faint, overlay: true );
			overlay.Text( at, names[j], 11f, color: _faint, overlay: true );
		}

		// Each layer: its place and axes, its emit shape, its path, and where its sprites last hit
		for ( int i = 0; i < effect.Layers.Count; i++ )
		{
			var layer = effect.Layers[i];
			var place = layer.Extras.DrawnAt;
			var facing = layer.Extras.DrawnFacing;
			var axis = 4f * scale;
			overlay.Line( place, place + facing * new Vector3( 0f, -axis, 0f ), _axisX, overlay: true );
			overlay.Line( place, place + facing * new Vector3( 0f, 0f, axis ), _axisY, overlay: true );
			overlay.Line( place, place + facing * new Vector3( axis, 0f, 0f ), _axisZ, overlay: true );
			if ( layer.Kind != PicassoFxLayer.KindSprite ) continue;

			var spread = layer.Spread * scale;
			if ( spread > 0.01f ) Circle( overlay, place, facing, spread );
			var path = layer.Extras.Path;
			if ( path is not null && path.Count >= 2 )
			{
				var unit = path.InShapeUnits ? spread : scale;
				var last = path.Count - 1;
				var from = PathPoint( path, path.Loops ? last : 0, place, facing, unit );
				for ( int k = path.Loops ? 0 : 1; k < path.Count; k++ )
				{
					var to = PathPoint( path, k, place, facing, unit );
					overlay.Line( from, to, _marker, overlay: true );
					from = to;
				}
			}

			var s = layer.Swarm;
			var e = s.Extras;
			for ( int k = 0; k < s.Count; k++ )
			{
				if ( !e.HasPlane[k] ) continue;
				var at = e.WorldOf( s, k );
				var normal = new Vector3( e.PlaneX[k], e.PlaneY[k], e.PlaneZ[k] );
				overlay.Line( at, at + normal * (3f * scale), _hit, overlay: true );
			}
		}

		// Chains, point to point
		for ( int c = 0; c < chains.Count; c++ )
		{
			var chain = chains[c];
			for ( int k = 1; k <= chain.Segments; k++ ) overlay.Line( chain.Point( k - 1 ), chain.Point( k ), _marker, overlay: true );
		}

		// The effect's panel, over its head
		var now = RealTime.Now;
		if ( now - _panelAt >= PicassoFxCaps.DebugTextSeconds || now < _panelAt )
		{
			_panelAt = now;
			_panel = (effect.Name == "" ? "Effect" : effect.Name)
				+ "\nSprites " + debug.Sprites + " of " + debug.SpriteCap
				+ "\nInstructions " + debug.Instructions + " of " + debug.Budget
				+ "\nTraces " + debug.Traces + ", lights " + debug.Lights + ", decals " + debug.Decals
				+ "\n" + PicassoFxParams.WriteNumber( debug.Milliseconds ) + " ms a frame";
		}
		body.Locate( PicassoFxJoints.Crown );
		overlay.Text( body.At + new Vector3( 0f, 0f, 10f * scale ), _panel, 13f, color: _marker, overlay: true );
	}

	static Vector3 PathPoint( PicassoFxPath path, int k, Vector3 place, Rotation facing, float unit )
		=> place + facing * new Vector3( path.Z[k] * unit, -path.X[k] * unit, path.Y[k] * unit );

	// A circle of radius r in the layer's plane (x right, y up)
	void Circle( DebugOverlaySystem overlay, Vector3 place, Rotation facing, float r )
	{
		var from = place + facing * new Vector3( 0f, -r, 0f );
		for ( int k = 1; k <= CircleSegments; k++ )
		{
			var a = k * MathF.PI * 2f / CircleSegments;
			var to = place + facing * new Vector3( 0f, -MathF.Cos( a ) * r, MathF.Sin( a ) * r );
			overlay.Line( from, to, _faint, overlay: true );
			from = to;
		}
	}
}
