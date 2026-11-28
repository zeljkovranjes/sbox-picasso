/// <summary>
/// A layer's batch-7 settings, made the first time a script sets one or the layer shows a flipbook (null until then,
/// so older effects run as before): a pixel flipbook's pace (<c>layer.Fps</c>) and the frame it shows now (worked
/// out by whoever runs the effect from the shared clock), and a light's projected pattern (<c>light.Pattern</c>, a
/// shape or a pixel picture; <c>PatternAngle</c>, <c>PatternAim</c>, <c>PatternSpin</c>). The pattern shown changes at
/// most <see cref="PicassoFxCaps.MostFlashesPerSecond"/> times a second (<see cref="StepPattern"/>), whatever the
/// script does, and its key (<see cref="ShownKey"/>) names its texture in the scene's cache.
/// </summary>
public sealed class PicassoFxCraftLayer
{
	/// <summary>Flipbook frames a second (<see cref="PicassoFxCaps.FramesDefaultFps"/> unless set).</summary>
	public float Fps { get; private set; } = PicassoFxCaps.FramesDefaultFps;

	/// <summary>The flipbook frame shown now (set by whoever runs the effect).</summary>
	public int Frame { get; set; }

	/// <summary>The pattern a light projects: a shape or a pixel picture (a flipbook's frame <see cref="Frame"/>); both null for none.</summary>
	public PicassoFxShape PatternShape { get; private set; }
	public PicassoFxPixels PatternPixels { get; private set; }

	/// <summary>The cone's half angle, degrees.</summary>
	public float PatternAngle { get; private set; } = PicassoFxCaps.PatternDefaultAngle;

	/// <summary>The way the pattern is thrown, in the world (1 long; straight down unless set).</summary>
	public Vector3 PatternAim { get; private set; } = new Vector3( 0f, 0f, -1f );

	/// <summary>Degrees a second the pattern turns round its aim, and how far it has turned now (set by whoever runs the effect).</summary>
	public float PatternSpin { get; private set; }
	public float PatternTurn { get; set; }

	/// <summary>Whether a pattern is set.</summary>
	public bool HasPattern => PatternShape is not null || PatternPixels is not null;

	/// <summary>The key of the pattern shown ("" for none): a shape's content, or a picture's <see cref="PicassoFxPixels.Key"/>.</summary>
	public string ShownKey { get; private set; } = "";

	/// <summary>When the shown pattern last changed (seconds, the run's clock).</summary>
	public float ChangedAt { get; private set; } = -1000f;

	// The shape the shown key was worked out from (its id and version), so a key is made only when it changes
	int _shapeId = -1;
	int _shapeVersion = -1;
	string _shapeKey = "";

	/// <summary>Sets the flipbook's pace, held to <see cref="PicassoFxCaps.FramesLeastFps"/>..<see cref="PicassoFxCaps.FramesMostFps"/> (not a number: the default).</summary>
	public void SetFps( double value ) => Fps = CleanFps( value );

	/// <summary><paramref name="value"/> as a flipbook's pace.</summary>
	public static float CleanFps( double value ) => double.IsFinite( value ) ? (float)Math.Clamp( value, PicassoFxCaps.FramesLeastFps, PicassoFxCaps.FramesMostFps ) : PicassoFxCaps.FramesDefaultFps;

	/// <summary>The frame of <paramref name="count"/> shown at <paramref name="clock"/> seconds at <paramref name="fps"/>: the same on every machine sharing the clock; 0 for one frame or a clock that isn't a number.</summary>
	public static int FrameAt( double clock, float fps, int count )
	{
		if ( count <= 1 || !double.IsFinite( clock ) ) return 0;
		var steps = Math.Floor( clock * CleanFps( fps ) );
		if ( !double.IsFinite( steps ) ) return 0;
		var frame = (int)(steps % count);
		return frame < 0 ? frame + count : frame;
	}

	/// <summary>Sets the pattern (one of the two, or neither for none).</summary>
	public void SetPattern( PicassoFxShape shape, PicassoFxPixels pixels )
	{
		PatternShape = shape;
		PatternPixels = shape is null ? pixels : null;
	}

	public void SetPatternAngle( double degrees ) => PatternAngle = double.IsFinite( degrees ) ? (float)Math.Clamp( degrees, PicassoFxCaps.PatternLeastAngle, PicassoFxCaps.PatternMostAngle ) : PicassoFxCaps.PatternDefaultAngle;

	public void SetPatternSpin( double degrees ) => PatternSpin = double.IsFinite( degrees ) ? (float)Math.Clamp( degrees, -PicassoFxCaps.PatternMostSpin, PicassoFxCaps.PatternMostSpin ) : 0f;

	/// <summary>Sets the way the pattern is thrown (made 1 long; nothing, or not numbers, is straight down).</summary>
	public void SetPatternAim( double x, double y, double z )
	{
		if ( !double.IsFinite( x ) || !double.IsFinite( y ) || !double.IsFinite( z ) )
		{
			PatternAim = new Vector3( 0f, 0f, -1f );
			return;
		}
		var length = Math.Sqrt( x * x + y * y + z * z );
		PatternAim = length > 0.0001 ? new Vector3( (float)(x / length), (float)(y / length), (float)(z / length) ) : new Vector3( 0f, 0f, -1f );
	}

	/// <summary>
	/// Moves the shown pattern towards what is set at <paramref name="now"/> (seconds): a new pattern (another shape,
	/// a shape changed, the next flipbook frame, or none) shows only when the last change is at least a third of a
	/// second ago. True when <see cref="ShownKey"/> changed. A shape's key is worked out only when it may change.
	/// </summary>
	public bool StepPattern( float now )
	{
		var open = now - ChangedAt >= 1f / PicassoFxCaps.MostFlashesPerSecond || now < ChangedAt;
		string wanted;
		if ( PatternPixels is not null ) wanted = PatternPixels.Frame( Frame ).Key;
		else if ( PatternShape is not null )
		{
			if ( open && (PatternShape.Id != _shapeId || PatternShape.Version != _shapeVersion) )
			{
				_shapeId = PatternShape.Id;
				_shapeVersion = PatternShape.Version;
				_shapeKey = PicassoFxCraftPatternBook.KeyOf( PatternShape );
			}
			wanted = _shapeKey;
		}
		else wanted = "";
		if ( wanted == ShownKey || !open ) return false;
		ShownKey = wanted;
		ChangedAt = now;
		return true;
	}

	/// <summary>Whether the shown pattern is still what is set now (a shape not changed since its key was made), so its texture can be made from it.</summary>
	public bool ShownIsCurrent => PatternPixels is not null ? PatternPixels.Frame( Frame ).Key == ShownKey
		: PatternShape is not null && PatternShape.Id == _shapeId && PatternShape.Version == _shapeVersion && _shapeKey == ShownKey;
}
