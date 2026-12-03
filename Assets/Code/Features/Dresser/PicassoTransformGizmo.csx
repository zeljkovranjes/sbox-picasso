/// <summary>
/// The Dresser's gizmo, the Player Model Selector's (after Blender's), drawn in the world over everything, one mode at a
/// time (<see cref="Mode"/>, as Blender's move, rotate and scale tools): arrows to move the picked item along an axis
/// and a small white circle to move it in the view; rings to turn it and a white ring to turn it round the view; lines
/// ending in boxes to size it and a white ring to size it from its middle. The handle under the mouse lights white. An
/// operation makes the item's pose from where the mouse is against where it began (or from a typed number), so it
/// never drifts. Axes are the item's joint's forward (X, red), left (Y, green) and up (Z, blue). An item is only ever
/// sized as a whole.
/// </summary>
public sealed class PicassoTransformGizmo
{
	// What an operation changes, and the gizmo's modes
	public const int Move = 0;
	public const int Rotate = 1;
	public const int Scale = 2;

	// The handles: none, the three move arrows, moving in the view, the three rings, turning round the view, the boxes,
	// sizing from the middle
	public const int None = 0;
	public const int MoveX = 1;
	public const int MoveView = 4;
	public const int RotateX = 5;
	public const int RotateView = 8;
	public const int ScaleX = 9;
	public const int ScaleView = 12;

	/// <summary>Which handles show and take the mouse: <see cref="Move"/>, <see cref="Rotate"/> or <see cref="Scale"/>.</summary>
	public int Mode { get; set; } = Move;

	// How big the gizmo is for how far away it is, and how near the mouse has to be to a handle, in pixels
	const float SizeForDistance = 0.16f;
	const float GrabPixels = 12f;
	const int RingSegments = 48;
	const float ViewRing = 1.18f;
	// Where the boxes sit along the size lines
	const float ScaleAlong = 0.9f;
	// How wide its lines are, as a share of its size (about 2px on screen)
	const float LineWidth = 0.012f;

	// Ctrl snaps to these; Shift makes the mouse this much finer
	const float SnapUnits = 1f;
	const float SnapDegrees = 5f;
	const float SnapScale = 0.1f;
	const float Precise = 0.1f;

	// The usual axis colours (X red, Y green, Z blue, as Blender draws them), the free rings white at 70%, and a hovered
	// handle full white
	Color _hover = new Color( 1f, 1f, 1f );
	Color _free = new Color( 1f, 1f, 1f, 0.7f );
	Color[] _axisColours = new Color[] { new Color( 1f, 0.2f, 0.32f ), new Color( 0.55f, 0.86f, 0f ), new Color( 0.16f, 0.56f, 1f ) };
	string[] _axisNames = new string[] { "X", "Y", "Z" };

	/// <summary>Which axis direction <paramref name="axis"/> (0 to 2) is in the world, for <paramref name="frame"/>.</summary>
	public Vector3 AxisOf( PicassoGizmoFrame frame, int axis )
	{
		if ( axis == 0 ) return frame.Axes.Forward;
		if ( axis == 1 ) return frame.Axes.Left;
		return frame.Axes.Up;
	}

	/// <summary>How long the gizmo's arrows are, so it stays the same size on screen.</summary>
	public float SizeAt( PicassoGizmoFrame frame, CameraComponent camera ) => (frame.Pivot - camera.WorldPosition).Length * SizeForDistance;

	/// <summary>The handle of the <see cref="Mode"/> under <paramref name="mouse"/> (screen pixels), or <see cref="None"/>.</summary>
	public int HandleAt( PicassoGizmoFrame frame, CameraComponent camera, Vector2 mouse )
	{
		var length = SizeAt( frame, camera );
		var centre = camera.PointToScreenPixels( frame.Pivot );
		var best = None;
		var nearest = GrabPixels;
		var viewRadius = (camera.PointToScreenPixels( frame.Pivot + camera.WorldRotation.Up * length * ViewRing ) - centre).Length;

		for ( int axis = 0; axis < 3; axis++ )
		{
			var direction = AxisOf( frame, axis );
			var distance = float.MaxValue;
			if ( Mode == Move ) distance = ToSegment( mouse, centre, camera.PointToScreenPixels( frame.Pivot + direction * length ) );
			else if ( Mode == Scale ) distance = ToSegment( mouse, centre, camera.PointToScreenPixels( frame.Pivot + direction * length * ScaleAlong ) );
			else distance = ToRing( mouse, frame.Pivot, direction, length, camera );
			if ( distance >= nearest ) continue;
			nearest = distance;
			best = (Mode == Move ? MoveX : Mode == Scale ? ScaleX : RotateX) + axis;
		}

		if ( Mode == Move )
		{
			// Inside the centre circle it is the free move, even over an arrow's start (as in Blender)
			var inside = MathF.Max( 0f, (mouse - centre).Length - viewRadius * 0.15f );
			if ( inside <= nearest ) best = MoveView;
			return best;
		}

		var around = MathF.Abs( (mouse - centre).Length - viewRadius );
		if ( around < nearest ) best = Mode == Scale ? ScaleView : RotateView;
		return best;
	}

	/// <summary>The operation dragging <paramref name="handle"/> starts.</summary>
	public PicassoGizmoOperation Grab( int handle, Vector2 mouse, PicassoGizmoPose start )
	{
		var operation = new PicassoGizmoOperation();
		operation.StartMouse = mouse;
		operation.Start = start;
		operation.FromHandle = true;
		if ( handle >= MoveX && handle < MoveView )
		{
			operation.Kind = Move;
			operation.Axis = handle - MoveX;
		}
		else if ( handle == MoveView ) operation.Kind = Move;
		else if ( handle >= RotateX && handle < RotateView )
		{
			operation.Kind = Rotate;
			operation.Axis = handle - RotateX;
		}
		else if ( handle == RotateView ) operation.Kind = Rotate;
		else if ( handle == ScaleView ) operation.Kind = Scale;
		else
		{
			operation.Kind = Scale;
			operation.Axis = handle - ScaleX;
		}
		return operation;
	}

	/// <summary>
	/// The pose <paramref name="operation"/> makes with the mouse at <paramref name="mouse"/>: a typed number, when there
	/// is one, in place of the mouse. <paramref name="snap"/> (Ctrl) rounds it; <paramref name="precise"/> (Shift) slows the mouse.
	/// </summary>
	public PicassoGizmoPose Apply( PicassoGizmoOperation operation, PicassoGizmoFrame frame, CameraComponent camera, Vector2 mouse, bool snap, bool precise )
	{
		var start = operation.Start;
		var pose = start.Copy();
		var centre = camera.PointToScreenPixels( frame.Pivot );
		var drag = (mouse - operation.StartMouse) * (precise ? Precise : 1f);
		var typed = TypedNumber( operation );
		var hasTyped = !float.IsNaN( typed );

		if ( operation.Kind == Move )
		{
			var world = Vector3.Zero;
			if ( hasTyped ) world = AxisOf( frame, Math.Max( operation.Axis, 0 ) ) * typed * frame.Scale;
			else if ( operation.Axis >= 0 && !operation.Plane )
			{
				var axis = AxisOf( frame, operation.Axis );
				var length = SizeAt( frame, camera );
				var along = camera.PointToScreenPixels( frame.Pivot + axis * length ) - centre;
				world = along.LengthSquared < 1f ? Vector3.Zero : axis * (Vector2.Dot( drag, along ) / along.LengthSquared * length);
			}
			else
			{
				// In the view's plane: a pixel is as many units as one unit across the view takes pixels, inverted
				var across = (camera.PointToScreenPixels( frame.Pivot + camera.WorldRotation.Right ) - centre).Length;
				var units = across > 0.001f ? 1f / across : 0f;
				world = (camera.WorldRotation.Right * drag.x - camera.WorldRotation.Up * drag.y) * units;
				if ( operation.Axis >= 0 )
				{
					var excluded = AxisOf( frame, operation.Axis );
					world -= excluded * Vector3.Dot( world, excluded );
				}
			}

			var offset = start.Offset + frame.Axes.Inverse * world / MathF.Max( frame.Scale, 0.01f );
			if ( snap && !hasTyped ) offset = new Vector3( Round( offset.x, SnapUnits ), Round( offset.y, SnapUnits ), Round( offset.z, SnapUnits ) );
			pose.Offset = offset;
			return pose;
		}

		if ( operation.Kind == Rotate )
		{
			var axis = operation.Axis >= 0 ? AxisOf( frame, operation.Axis ) : camera.WorldRotation.Forward;
			var degrees = 0f;
			if ( hasTyped ) degrees = typed;
			else
			{
				var from = operation.StartMouse - centre;
				var to = mouse - centre;
				var angle = MathF.Atan2( from.x * to.y - from.y * to.x, Vector2.Dot( from, to ) ) * 180f / MathF.PI;
				angle *= precise ? Precise : 1f;

				// Clockwise on screen is a turn about an axis pointing away from the viewer; about one pointing at
				// them, the other way
				degrees = Vector3.Dot( axis, camera.WorldRotation.Forward ) < 0f ? -angle : angle;
				if ( snap ) degrees = Round( degrees, SnapDegrees );
			}

			var local = frame.Axes.Inverse * axis;
			pose.Turn = Rotation.FromAxis( local, degrees ) * start.Turn;
			return pose;
		}

		var factor = 1f;
		if ( hasTyped ) factor = typed;
		else if ( operation.FromHandle && operation.Axis >= 0 )
		{
			var axis = AxisOf( frame, operation.Axis );
			var length = SizeAt( frame, camera );
			var along = camera.PointToScreenPixels( frame.Pivot + axis * length ) - centre;
			factor = along.LengthSquared < 1f ? 1f : 1f + Vector2.Dot( drag, along ) / along.LengthSquared;
		}
		else
		{
			var reach = (operation.StartMouse - centre).Length;
			factor = reach < 1f ? 1f : (mouse - centre).Length / reach;
			factor = precise ? 1f + (factor - 1f) * Precise : factor;
		}

		var size = start.Size * MathF.Max( factor, 0.01f );
		pose.Size = snap && !hasTyped ? Round( size, SnapScale ) : size;
		return pose;
	}

	/// <summary>What the operation is doing, for the Dresser to say.</summary>
	public string Describe( PicassoGizmoOperation operation, PicassoGizmoPose now )
	{
		var start = operation.Start;
		var axis = operation.Axis < 0 ? "" : operation.Plane ? " not along " + _axisNames[operation.Axis] : " along " + _axisNames[operation.Axis];
		var typed = operation.Typed.Length > 0 ? "  [" + operation.Typed + "]" : "";
		if ( operation.Kind == Move ) return "Move" + axis + ": " + (now.Offset - start.Offset).Length.ToString( "0.0" ) + typed;
		if ( operation.Kind == Rotate ) return "Rotate" + (operation.Axis < 0 ? " around the view" : " around " + _axisNames[operation.Axis]) + typed;
		return "Scale: " + (now.Size / MathF.Max( start.Size, 0.01f )).ToString( "0.00" ) + "x" + typed;
	}

	/// <summary>
	/// Draws the gizmo into <paramref name="lines"/> (one frame's drawing: Begin to End), the hovered handle lit;
	/// during an operation, its axis instead. Lines keep one width on screen: a share of the gizmo's size.
	/// </summary>
	public void Draw( PicassoLines lines, PicassoGizmoFrame frame, CameraComponent camera, int hovered, PicassoGizmoOperation operation )
	{
		var length = SizeAt( frame, camera );
		var width = length * LineWidth;
		lines.Begin();
		if ( operation is not null )
		{
			if ( operation.Axis >= 0 )
			{
				var axis = AxisOf( frame, operation.Axis );
				lines.Line( frame.Pivot - axis * length * 40f, frame.Pivot + axis * length * 40f, _axisColours[operation.Axis], width );
			}
			lines.End();
			return;
		}

		var colour = _free;
		if ( Mode == Move )
		{
			for ( int axis = 0; axis < 3; axis++ )
			{
				var direction = AxisOf( frame, axis );
				colour = hovered == MoveX + axis ? _hover : _axisColours[axis];
				lines.Line( frame.Pivot, frame.Pivot + direction * length * 0.86f, colour, width );
				lines.Cone( frame.Pivot + direction * length * 0.86f, frame.Pivot + direction * length * 1.08f, colour, length * 0.1f );
			}
			lines.Ring( frame.Pivot, camera.WorldRotation.Forward, length * ViewRing * 0.15f, hovered == MoveView ? _hover : _free, width, RingSegments / 2 );
		}
		else if ( Mode == Rotate )
		{
			for ( int axis = 0; axis < 3; axis++ )
				lines.Ring( frame.Pivot, AxisOf( frame, axis ), length, hovered == RotateX + axis ? _hover : _axisColours[axis], width, RingSegments );
			lines.Ring( frame.Pivot, camera.WorldRotation.Forward, length * ViewRing, hovered == RotateView ? _hover : _free, width, RingSegments );
		}
		else
		{
			for ( int axis = 0; axis < 3; axis++ )
			{
				// A line ending in a box: a short, thick piece of line, as wide as it is long
				var direction = AxisOf( frame, axis );
				colour = hovered == ScaleX + axis ? _hover : _axisColours[axis];
				var box = frame.Pivot + direction * length * ScaleAlong;
				lines.Line( frame.Pivot, box, colour, width );
				lines.Line( box - direction * length * 0.04f, box + direction * length * 0.04f, colour, length * 0.08f );
			}
			lines.Ring( frame.Pivot, camera.WorldRotation.Forward, length * ViewRing, hovered == ScaleView ? _hover : _free, width, RingSegments );
		}
		lines.End();
	}

	/// <summary>Adds a key to what is typed during an operation: digits, a point and a minus. True when it took the key.</summary>
	public bool Type( PicassoGizmoOperation operation, string key )
	{
		if ( key == "backspace" )
		{
			if ( operation.Typed.Length > 0 ) operation.Typed = operation.Typed.Substring( 0, operation.Typed.Length - 1 );
			return true;
		}

		var character = Character( key );
		if ( character == "" ) return false;

		// A minus flips the sign, as in Blender, wherever it is typed
		if ( character == "-" ) operation.Typed = operation.Typed.StartsWith( "-" ) ? operation.Typed.Substring( 1 ) : "-" + operation.Typed;
		else operation.Typed = operation.Typed + character;
		return true;
	}

	// The character a key types into a number, or ""
	static string Character( string key )
	{
		if ( key == "." || key == "kp_del" || key == "pad_decimal" || key == "kp_decimal" || key == "pad_period" ) return ".";
		if ( key == "-" || key == "kp_minus" || key == "pad_minus" ) return "-";
		if ( key.Length == 1 && char.IsDigit( key[0] ) ) return key;
		if ( key.StartsWith( "kp_" ) && key.Length == 4 && char.IsDigit( key[3] ) ) return key.Substring( 3 );
		if ( key.StartsWith( "pad_" ) && key.Length == 5 && char.IsDigit( key[4] ) ) return key.Substring( 4 );
		return "";
	}

	// The number typed, or NaN while there is none (empty, a lone minus, or not a number yet: "1.")
	static float TypedNumber( PicassoGizmoOperation operation )
	{
		var text = operation.Typed;
		if ( text.Length == 0 || text == "-" || text == "." || text == "-." ) return float.NaN;

		var points = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( text[i] == '.' ) points++;
			else if ( !(char.IsDigit( text[i] ) || (i == 0 && text[i] == '-')) ) return float.NaN;
		}
		if ( points > 1 ) return float.NaN;
		if ( text.EndsWith( "." ) ) text = text + "0";
		if ( text.StartsWith( "." ) ) text = "0" + text;
		if ( text.StartsWith( "-." ) ) text = "-0" + text.Substring( 1 );
		return float.Parse( text );
	}

	static float Round( float value, float step ) => MathF.Round( value / step ) * step;

	static float ToSegment( Vector2 point, Vector2 from, Vector2 to )
	{
		var along = to - from;
		var t = along.LengthSquared < 0.001f ? 0f : Math.Clamp( Vector2.Dot( point - from, along ) / along.LengthSquared, 0f, 1f );
		return (point - (from + along * t)).Length;
	}

	float ToRing( Vector2 mouse, Vector3 pivot, Vector3 axis, float radius, CameraComponent camera )
	{
		var u = AcrossU( axis );
		var v = Vector3.Cross( axis, u ).Normal;
		var nearest = float.MaxValue;
		var previous = camera.PointToScreenPixels( pivot + u * radius );
		for ( int i = 1; i <= RingSegments; i++ )
		{
			var angle = i * MathF.PI * 2f / RingSegments;
			var next = camera.PointToScreenPixels( pivot + (u * MathF.Cos( angle ) + v * MathF.Sin( angle )) * radius );
			nearest = MathF.Min( nearest, ToSegment( mouse, previous, next ) );
			previous = next;
		}
		return nearest;
	}

	// A direction square to the axis: with Cross( axis, it ), the plane its ring lies in
	static Vector3 AcrossU( Vector3 axis )
	{
		var other = MathF.Abs( axis.z ) < 0.9f ? Vector3.Up : Vector3.Forward;
		return Vector3.Cross( axis, other ).Normal;
	}
}
