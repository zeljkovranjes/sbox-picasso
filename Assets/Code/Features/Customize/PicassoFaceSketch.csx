/// <summary>
/// The Face's panel: a head drawn in thin lines, not your character's, in a hairline frame. Each feature the face can move
/// is a piece of the drawing (<see cref="PicassoFaceGrip"/>) where it sits on a face seen straight on, moved by the
/// same pull as on your character, so shaping either shows on both; the eyes also open and close. Its header holds
/// a type line and the part's name, a mark that hides your clothing and accessories while you work, and a mark that puts
/// the whole face back to rest.
/// </summary>
public sealed class PicassoFaceSketch : Sandbox.UI.Panel
{
	// The drawing's scale and where the eyes sit on it: the face's inches as the drawing's pixels
	const float Inch = 22f;
	const float EyesX = 120f;
	const float EyesY = 112f;
	// How far an eye opens or closes with its pull: 0 keeps it as drawn
	const float EyeOpening = 0.8f;
	const string EyeArt = "eye";

	PicassoFaceSculpt _sculpt;
	List<PicassoFaceGrip> _pieces = new List<PicassoFaceGrip>();
	// Each piece's drawn size, by its art
	float[] _widths;
	float[] _heights;

	public PicassoFaceSketch( PicassoFaceSculpt sculpt, PicassoCalloutPart part )
	{
		_sculpt = sculpt;
		AddClass( "face-sketch" );

		var header = AddChild<Sandbox.UI.Panel>( "header" );
		var titles = header.AddChild<Sandbox.UI.Panel>( "titles" );
		// The type line says what to do; the name under it already says "Face"
		titles.AddChild( new Sandbox.UI.Label( "Drag a feature" ) ).AddClass( "type" );
		titles.AddChild( new Sandbox.UI.Label( part.Name ) ).AddClass( "title" );

		PicassoIconButton cosmetics = null;
		System.Action toggle = () => cosmetics.Active = _sculpt.ToggleCosmetics();
		cosmetics = header.AddChild( new PicassoIconButton( "cosmetic", "Hide clothing and accessories while you work", "", toggle ) );

		System.Action rest = _sculpt.RestAll;
		header.AddChild( new PicassoIconButton( "reset", "Put the whole face back to rest", "", rest ) );
		System.Action code = () => Game.ActiveScene.GetSystem<PicassoAppearanceCodeSystem>().Open( "look" );
		header.AddChild( new PicassoIconButton( "code", "Edit your look as code", "", code ) );

		var drawing = AddChild<Sandbox.UI.Panel>( "drawing" );
		drawing.AddChild<Sandbox.UI.Panel>( "head" );

		var count = sculpt.Count;
		_widths = new float[count];
		_heights = new float[count];
		for ( int i = 0; i < count; i++ )
		{
			var handle = sculpt.Handle( i );
			_pieces.Add( drawing.AddChild( new PicassoFaceGrip( sculpt, i, handle, Inch ) ) );
			Size( handle.Art, i );
		}

		Refresh();
	}

	// Each piece's drawn size, in the drawing's pixels
	void Size( string art, int i )
	{
		var width = 20f;
		var height = 20f;
		if ( art == "brow" ) { width = 40f; height = 12f; }
		else if ( art == "inner-brow" ) { width = 16f; height = 10f; }
		else if ( art == EyeArt ) { width = 36f; height = 18f; }
		else if ( art == "cheek" ) { width = 30f; height = 22f; }
		else if ( art == "nose" ) { width = 22f; height = 36f; }
		else if ( art == "corner" ) { width = 12f; height = 12f; }
		else if ( art == "upper-lip" ) { width = 40f; height = 11f; }
		else if ( art == "lower-lip" ) { width = 40f; height = 13f; }
		else if ( art == "chin" ) { width = 56f; height = 18f; }
		_widths[i] = width;
		_heights[i] = height;
	}

	/// <summary>Puts every piece where its feature sits now: at rest, moved by its pull.</summary>
	public void Refresh()
	{
		for ( int i = 0; i < _pieces.Count; i++ )
		{
			var handle = _sculpt.Handle( i );
			// Seen straight on, the character's left is the drawing's right
			var outward = handle.Side == "R" ? -1f : 1f;
			var x = EyesX + (handle.Across * outward + _sculpt.X( i ) * _sculpt.Reach * outward) * Inch;
			var y = EyesY - (handle.Up + _sculpt.Y( i ) * _sculpt.Reach) * Inch;

			var width = _widths[i];
			var height = _heights[i];
			if ( handle.Art == EyeArt ) height = MathF.Max( 2f, height * (1f + _sculpt.Y( i ) * EyeOpening) );

			var piece = _pieces[i];
			piece.Style.Left = Sandbox.UI.Length.Pixels( x - width * 0.5f );
			piece.Style.Top = Sandbox.UI.Length.Pixels( y - height * 0.5f );
			piece.Style.Width = Sandbox.UI.Length.Pixels( width );
			piece.Style.Height = Sandbox.UI.Length.Pixels( height );
		}
	}
}
