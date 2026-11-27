/// <summary>
/// Turns a model's face morph names into the sliders the Customize page shows: grouped by face region, named in
/// plain words, and with left/right pairs moved by one slider. Knows the 52 standard face-tracking shapes the
/// citizen has; any other morph gets a name made from its own and goes under "Other". Also knows where each
/// region sits on the head, and which shapes mirror each other (jaw and mouth moved left or right).
/// </summary>
public sealed class PicassoFaceSliders
{
	const string LeftSuffix = "_L";
	const string RightSuffix = "_R";
	const string OtherRegion = "Other";

	// The order the regions are listed in
	string[] _regions = new string[] { "Brows", "Eyes", "Cheeks & Nose", "Jaw", "Mouth", OtherRegion };

	// Shapes the animation moves every frame (where the eyes look) aren't part of a face's look
	string[] _skipped = new string[] { "eyeLookUp", "eyeLookDown", "eyeLookIn", "eyeLookOut" };

	Dictionary<string, string> _regionOf = new Dictionary<string, string>();
	Dictionary<string, string> _labelOf = new Dictionary<string, string>();
	Dictionary<string, string> _mirrorOf = new Dictionary<string, string>();
	Dictionary<string, PicassoFaceRegion> _marks = new Dictionary<string, PicassoFaceRegion>();

	public PicassoFaceSliders()
	{
		Name( "Brows", "browInnerUp", "Inner brows up" );
		Name( "Brows", "browDown", "Brows down" );
		Name( "Brows", "browOuterUp", "Outer brows up" );
		Name( "Eyes", "eyeBlink", "Eyes closed" );
		Name( "Eyes", "eyeSquint", "Squint" );
		Name( "Eyes", "eyeWide", "Eyes wide" );
		Name( "Cheeks & Nose", "cheekPuff", "Puffed cheeks" );
		Name( "Cheeks & Nose", "cheekSquint", "Cheeks raised" );
		Name( "Cheeks & Nose", "noseSneer", "Sneer" );
		Name( "Jaw", "jawOpen", "Jaw open" );
		Name( "Jaw", "jawForward", "Jaw forward" );
		Name( "Jaw", "jawLeft", "Jaw left" );
		Name( "Jaw", "jawRight", "Jaw right" );
		Name( "Mouth", "mouthSmile", "Smile" );
		Name( "Mouth", "mouthFrown", "Frown" );
		Name( "Mouth", "mouthDimple", "Dimples" );
		Name( "Mouth", "mouthPucker", "Pucker" );
		Name( "Mouth", "mouthFunnel", "Funnel" );
		Name( "Mouth", "mouthLeft", "Mouth left" );
		Name( "Mouth", "mouthRight", "Mouth right" );
		Name( "Mouth", "mouthClose", "Lips closed" );
		Name( "Mouth", "mouthPress", "Lips pressed" );
		Name( "Mouth", "mouthStretch", "Lips stretched" );
		Name( "Mouth", "mouthRollUpper", "Upper lip rolled in" );
		Name( "Mouth", "mouthRollLower", "Lower lip rolled in" );
		Name( "Mouth", "mouthShrugUpper", "Upper lip shrugged" );
		Name( "Mouth", "mouthShrugLower", "Lower lip shrugged" );
		Name( "Mouth", "mouthUpperUp", "Upper lip up" );
		Name( "Mouth", "mouthLowerDown", "Lower lip down" );
		Name( "Mouth", "tongueOut", "Tongue out" );

		Mirror( "jawLeft", "jawRight" );
		Mirror( "mouthLeft", "mouthRight" );

		// Measured on the citizen, from its "eyes" attachment (which turns with the head)
		Mark( "Head", -1.5f, -1f, 4.2f, 5.6f );
		Mark( "Brows", 1.3f, 0.2f, 2.6f, 0.8f );
		Mark( "Eyes", 0f, 0f, 2.6f, 0.9f );
		Mark( "Cheeks & Nose", -1.4f, 0.3f, 2.6f, 1.1f );
		Mark( "Jaw", -4f, -0.6f, 2.8f, 1.4f );
		Mark( "Mouth", -2.6f, 0.3f, 1.6f, 0.8f );
		Mark( OtherRegion, -1.5f, 0f, 3f, 4.4f );
	}

	void Mirror( string left, string right )
	{
		_mirrorOf[left] = right;
		_mirrorOf[right] = left;
	}

	void Mark( string region, float up, float forward, float halfWidth, float halfHeight )
	{
		var mark = new PicassoFaceRegion();
		mark.Name = region;
		mark.Up = up;
		mark.Forward = forward;
		mark.HalfWidth = halfWidth;
		mark.HalfHeight = halfHeight;
		_marks[region] = mark;
	}

	/// <summary>Where a region ("Mouth", or "Head" for the whole head) sits; null for one it doesn't know.</summary>
	public PicassoFaceRegion Region( string name ) => _marks.ContainsKey( name ) ? _marks[name] : null;

	void Name( string region, string shape, string label )
	{
		_regionOf[shape] = region;
		_labelOf[shape] = label;
	}

	/// <summary>The regions in the order they are listed.</summary>
	public string[] Regions => _regions;

	/// <summary>
	/// The sliders for these morph names, in region order and then in the order the model lists them.
	/// </summary>
	public List<PicassoFaceSlider> For( IEnumerable<string> morphs )
	{
		var byShape = new Dictionary<string, PicassoFaceSlider>();
		var found = new List<PicassoFaceSlider>();

		foreach ( var morph in morphs )
		{
			var shape = ShapeOf( morph );
			if ( _skipped.Contains( shape ) ) continue;

			if ( byShape.ContainsKey( shape ) )
			{
				byShape[shape].Morphs.Add( morph );
				continue;
			}

			var slider = new PicassoFaceSlider();
			slider.Shape = shape;
			slider.Mirror = _mirrorOf.ContainsKey( shape ) ? _mirrorOf[shape] : "";
			slider.Region = _regionOf.ContainsKey( shape ) ? _regionOf[shape] : OtherRegion;
			slider.Label = _labelOf.ContainsKey( shape ) ? _labelOf[shape] : PicassoLabel.Words( shape );
			slider.Morphs.Add( morph );
			byShape[shape] = slider;
			found.Add( slider );
		}

		var ordered = new List<PicassoFaceSlider>();
		foreach ( var region in _regions )
			foreach ( var slider in found )
				if ( slider.Region == region ) ordered.Add( slider );
		return ordered;
	}

	// "mouthSmile_L" and "mouthSmile_R" are one shape, "mouthSmile"
	string ShapeOf( string morph )
	{
		if ( morph.EndsWith( LeftSuffix ) || morph.EndsWith( RightSuffix ) ) return morph.Substring( 0, morph.Length - 2 );
		return morph;
	}
}
