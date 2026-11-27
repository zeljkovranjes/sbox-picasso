/// <summary>
/// The features the Face shows (brows, eyes, cheeks, nose, mouth corners, lips, chin), placed as measured on the
/// citizen from its "eyes" attachment, each moving the standard face-tracking shapes that feature has, and drawn as
/// its own piece of the drawn head. Built for a model's own morphs: a way with no morph of its shape moves nothing,
/// and a feature with no way at all is still listed (the drawing shows it, faded) but can't be taken hold of
/// (<see cref="PicassoFaceHandle.Moves"/>). A model without these shapes has nothing to move.
/// </summary>
public sealed class PicassoFaceHandles
{
	const string LeftSide = "L";
	const string RightSide = "R";

	List<PicassoFaceHandle> _handles;
	HashSet<string> _morphs;

	/// <summary>The handles for a model with these morphs, each side's mirror pointing at the other.</summary>
	public List<PicassoFaceHandle> For( IEnumerable<string> morphs )
	{
		_handles = new List<PicassoFaceHandle>();
		_morphs = new HashSet<string>( morphs );

		Pair( "Brow", "brow", 1.3f, 0.2f, 1.2f, "browOuterUp", "browDown", "", "" );
		Middle( "Inner brows", "inner-brow", 1.2f, 0.5f, "browInnerUp", "", "", "" );
		Pair( "Eye", "eye", 0f, 0f, 1.15f, "eyeWide", "eyeBlink", "eyeSquint", "" );
		Pair( "Cheek", "cheek", -1.3f, -0.2f, 1.7f, "cheekSquint", "", "cheekPuff", "" );
		Middle( "Nose", "nose", -1.4f, 1f, "noseSneer", "", "", "" );
		Pair( "Mouth corner", "corner", -2.6f, 0f, 0.85f, "mouthSmile", "mouthFrown", "mouthStretch", "mouthPucker" );
		Middle( "Upper lip", "upper-lip", -2.25f, 0.5f, "mouthUpperUp", "mouthRollUpper", "mouthLeft", "mouthRight" );
		Middle( "Lower lip", "lower-lip", -2.95f, 0.4f, "mouthShrugLower", "mouthLowerDown", "", "" );
		Middle( "Chin", "chin", -4.2f, 0f, "jawForward", "jawOpen", "jawLeft", "jawRight" );

		var made = _handles;
		_handles = null;
		_morphs = null;
		return made;
	}

	/// <summary>Whether any of <paramref name="handles"/> moves something: none, and the face has nothing to shape.</summary>
	public bool AnyMoves( List<PicassoFaceHandle> handles )
	{
		foreach ( var handle in handles )
			if ( handle.Moves ) return true;
		return false;
	}

	// A handle on each side, mirrors of each other
	void Pair( string name, string art, float up, float forward, float across, string upShape, string downShape, string outShape, string inShape )
	{
		var left = Make( name, art, LeftSide, up, forward, across, upShape, downShape, outShape, inShape );
		var right = Make( name, art, RightSide, up, forward, across, upShape, downShape, outShape, inShape );
		_handles.Add( left );
		_handles.Add( right );
		left.Mirror = _handles.Count - 1;
		right.Mirror = _handles.Count - 2;
	}

	// One handle down the middle
	void Middle( string name, string art, float up, float forward, string upShape, string downShape, string outShape, string inShape )
	{
		_handles.Add( Make( name, art, "", up, forward, 0f, upShape, downShape, outShape, inShape ) );
	}

	PicassoFaceHandle Make( string name, string art, string side, float up, float forward, float across, string upShape, string downShape, string outShape, string inShape )
	{
		var handle = new PicassoFaceHandle();
		handle.Name = name;
		handle.Art = art;
		handle.Side = side;
		handle.Up = up;
		handle.Forward = forward;
		handle.Across = across;
		Find( upShape, side, handle.UpMorphs );
		Find( downShape, side, handle.DownMorphs );
		Find( outShape, side, handle.OutMorphs );
		Find( inShape, side, handle.InMorphs );
		return handle;
	}

	// A side's own morph of a shape ("mouthSmile_L"), else the shape's one morph both sides share ("cheekPuff"); down
	// the middle, every morph of the shape
	void Find( string shape, string side, List<string> into )
	{
		if ( shape == "" ) return;

		if ( side != "" )
		{
			if ( _morphs.Contains( shape + "_" + side ) ) into.Add( shape + "_" + side );
			else if ( _morphs.Contains( shape ) ) into.Add( shape );
			return;
		}

		if ( _morphs.Contains( shape ) ) into.Add( shape );
		if ( _morphs.Contains( shape + "_" + LeftSide ) ) into.Add( shape + "_" + LeftSide );
		if ( _morphs.Contains( shape + "_" + RightSide ) ) into.Add( shape + "_" + RightSide );
	}
}
