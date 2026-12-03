/// <summary>
/// Photo mode's frame over the whole screen: dark bars outside the photo's aspect (<see cref="PicassoPhotoLook.FrameOf"/>)
/// and, when on, thirds lines inside it. Takes no mouse. Restyles only when the screen, the aspect or the grid changes.
/// </summary>
public sealed class PicassoPhotoFrame : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _top;
	Sandbox.UI.Panel _bottom;
	Sandbox.UI.Panel _left;
	Sandbox.UI.Panel _right;
	Sandbox.UI.Panel[] _lines = new Sandbox.UI.Panel[4];
	string _shownAspect = "";
	bool _shownGrid;
	float _shownWidth;
	float _shownHeight;

	public PicassoPhotoFrame()
	{
		AddClass( "photo-frame" );
		_top = AddChild<Sandbox.UI.Panel>( "photo-bar-edge" );
		_bottom = AddChild<Sandbox.UI.Panel>( "photo-bar-edge" );
		_left = AddChild<Sandbox.UI.Panel>( "photo-bar-edge" );
		_right = AddChild<Sandbox.UI.Panel>( "photo-bar-edge" );
		for ( int i = 0; i < 4; i++ ) _lines[i] = AddChild<Sandbox.UI.Panel>( i < 2 ? "photo-third across" : "photo-third down" );
	}

	/// <summary>Shows the frame for <paramref name="aspect"/>, with thirds lines when <paramref name="grid"/>.</summary>
	public void Show( string aspect, bool grid )
	{
		var width = Screen.Width;
		var height = Screen.Height;
		if ( aspect == _shownAspect && grid == _shownGrid && width == _shownWidth && height == _shownHeight ) return;
		_shownAspect = aspect;
		_shownGrid = grid;
		_shownWidth = width;
		_shownHeight = height;
		var frame = PicassoPhotoLook.FrameOf( aspect, (int)width, (int)height );
		// Screen pixels into the UI's units
		var k = ScaleFromScreen;
		var x = frame[0] * k;
		var y = frame[1] * k;
		var w = frame[2] * k;
		var h = frame[3] * k;
		var right = (width - frame[0] - frame[2]) * k;
		var bottom = (height - frame[1] - frame[3]) * k;
		Place( _top, 0f, 0f, width * k, y );
		Place( _bottom, 0f, y + h, width * k, bottom );
		Place( _left, 0f, y, x, h );
		Place( _right, x + w, y, right, h );
		for ( int i = 0; i < 4; i++ )
		{
			var line = _lines[i];
			line.SetClass( "hidden", !grid );
			var third = (i % 2 + 1) / 3f;
			if ( i < 2 ) Place( line, x, y + h * third, w, 1f );
			else Place( line, x + w * third, y, 1f, h );
		}
	}

	static void Place( Sandbox.UI.Panel panel, float left, float top, float width, float height )
	{
		panel.Style.Left = Sandbox.UI.Length.Pixels( left );
		panel.Style.Top = Sandbox.UI.Length.Pixels( top );
		panel.Style.Width = Sandbox.UI.Length.Pixels( MathF.Max( 0f, width ) );
		panel.Style.Height = Sandbox.UI.Length.Pixels( MathF.Max( 0f, height ) );
	}
}
