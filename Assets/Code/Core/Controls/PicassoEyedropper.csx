/// <summary>
/// The colour picker's eyedropper: a clear full-screen layer over the menu that picks the colour under the cursor in
/// the 3D view. On opening, the scene camera's view is drawn once into a picture the size of the screen (the UI is
/// not in it) and read back; a loupe beside the cursor shows the colour there and its hex. A click takes it
/// (<see cref="Picked"/>, "#RRGGBB"); Escape or a right click goes back without one.
/// </summary>
public sealed class PicassoEyedropper : Sandbox.UI.Panel
{
	PicassoLayer _layer;
	Sandbox.UI.Panel _loupe;
	Sandbox.UI.Panel _loupeFill;
	Sandbox.UI.Label _loupeHex;
	Bitmap _view;
	bool _captured;
	string _hex = "";

	/// <summary>Told the colour picked.</summary>
	public System.Action<string> Picked { get; set; }

	/// <summary>Opens the eyedropper over the menu that holds <paramref name="anyPanel"/>.</summary>
	public static PicassoEyedropper Open( Sandbox.UI.Panel anyPanel, System.Action<string> picked )
	{
		var layer = PicassoLayer.Open( anyPanel, false );
		layer.ScrimCloses = false;
		layer.AddClass( "eyedropper-layer" );
		var dropper = layer.AddChild( new PicassoEyedropper() );
		dropper._layer = layer;
		System.Action gone = () => dropper.Close();
		layer.Escaped = gone;
		dropper.Picked = picked;
		return dropper;
	}

	public PicassoEyedropper()
	{
		AddClass( "picasso-eyedropper" );
		_loupe = AddChild<Sandbox.UI.Panel>( "eyedropper-loupe" );
		_loupeFill = _loupe.AddChild<Sandbox.UI.Panel>( "loupe-fill" );
		_loupeHex = _loupe.AddChild( new Sandbox.UI.Label( "" ) );
		_loupeHex.AddClass( "loupe-hex" );
		AddChild( new Sandbox.UI.Label( "Click to pick a colour. Esc to go back" ) ).AddClass( "eyedropper-hint" );
	}

	/// <summary>Whether the view has been read (the frame after opening, once the layer has its size).</summary>
	public bool Ready => _view is not null;

	// The camera's view as a bitmap of the screen's size (this panel's, in screen pixels), or null without a camera;
	// the render target it is drawn into is freed once read
	static Bitmap Capture( Vector2 size )
	{
		var scene = Game.ActiveScene;
		var camera = scene is null ? null : scene.Camera;
		if ( camera is null ) return null;

		var width = Math.Max( 16, (int)size.x );
		var height = Math.Max( 16, (int)size.y );
		var texture = Texture.CreateRenderTarget( "picasso-eyedropper", ImageFormat.RGBA8888, new Vector2( width, height ) );
		if ( texture is null ) return null;
		var view = camera.RenderToTexture( texture ) ? texture.GetBitmap( 0 ) : null;
		texture.Dispose();
		return view;
	}

	/// <summary>The colour at a screen point (pixels), or "" outside the view or before it is read.</summary>
	public string ColourAt( Vector2 screen )
	{
		if ( _view is null ) return "";
		var rect = Box.Rect;
		if ( rect.Width <= 0f || rect.Height <= 0f ) return "";
		var x = (int)((screen.x - rect.Left) / rect.Width * _view.Width);
		var y = (int)((screen.y - rect.Top) / rect.Height * _view.Height);
		if ( x < 0 || y < 0 || x >= _view.Width || y >= _view.Height ) return "";
		return PicassoColours.Hex( _view.GetPixel( x, y ) );
	}

	public override void Tick()
	{
		base.Tick();
		// Read once, as soon as the layer is laid out over the screen
		if ( !_captured && Box.Rect.Width > 0f )
		{
			_captured = true;
			_view = Capture( Box.Rect.Size );
		}

		var mouse = Mouse.Position;
		_hex = ColourAt( mouse );
		_loupe.SetClass( "hidden", _hex == "" );
		if ( _hex == "" ) return;

		var colour = PicassoColours.Parse( _hex );
		if ( colour.HasValue ) _loupeFill.Style.BackgroundColor = colour.Value;
		_loupeHex.Text = _hex;
		var scale = ScaleFromScreen;
		_loupe.Style.Left = Sandbox.UI.Length.Pixels( (mouse.x - Box.Rect.Left) * scale + 24f );
		_loupe.Style.Top = Sandbox.UI.Length.Pixels( (mouse.y - Box.Rect.Top) * scale + 24f );
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		e.StopPropagation();
		if ( e.MouseButton == MouseButtons.Left && _hex != "" )
		{
			var picked = Picked;
			if ( picked is not null ) picked( _hex );
		}
		Close();
	}

	/// <summary>Goes back without a colour.</summary>
	public void Close()
	{
		_view?.Dispose();
		_view = null;
		if ( _layer is not null && _layer.IsValid() ) _layer.Close();
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		_view?.Dispose();
		_view = null;
	}
}
