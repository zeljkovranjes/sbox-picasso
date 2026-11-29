/// <summary>
/// The sticker editor (in a large modal): the design as sticker code on the left, with buttons that add shapes and
/// text, the material chips, border and tint; its picture on the right, drawn again a moment after each change, and
/// any mistake with its line. <see cref="Save"/> keeps it as yours (a stock sticker is kept as a copy).
/// </summary>
public sealed class PicassoStickerEditor : Sandbox.UI.Panel
{
	// The picture is drawn again this long after the last keystroke
	const float RedrawDelay = 0.3f;

	PicassoStickerSystem _stickers;
	PicassoStickerCode _reader = new PicassoStickerCode();
	Sandbox.UI.TextEntry _code;
	Sandbox.UI.Panel _preview;
	Sandbox.UI.Label _errors;
	Sandbox.UI.Panel _chips;
	List<Sandbox.UI.Panel> _chipPanels = new List<Sandbox.UI.Panel>();
	PicassoSlider _border;
	PicassoStickerDesign _design;
	PicassoStickerTexture _picture;
	// The pictures the preview shows (kept, like _picture, until let go: see PicassoStickerTextures.Use)
	PicassoStickerTexture _previewPicture;
	string _replacing;
	string _read = "";
	float _changedAt = -1f;
	bool _shown;

	public PicassoStickerEditor( Scene scene, string name )
	{
		_stickers = scene.GetSystem<PicassoStickerSystem>();
		StyleSheet.Load( "/Code/Features/Stickers/PicassoStickers.scss" );
		AddClass( "sticker-editor" );
		_replacing = "";
		var code = "Sticker.Name( \"My sticker\" );\nSticker.Border( 0.06, \"#ffffff\" );\nSticker.Layer( Shape.Star( 5, 0.95, 0.42 ), \"#fab103\" );\n";
		if ( name != "" && _stickers is not null )
		{
			var design = _stickers.Designs.Named( name );
			if ( design is not null )
			{
				code = _reader.Write( design, "Sticker" );
				// Yours is replaced; a stock one is copied under a new name
				if ( _stickers.Store.Library.IndexOf( name ) >= 0 ) _replacing = name;
			}
		}

		var left = AddChild<Sandbox.UI.Panel>( "sticker-editor-left" );
		var adds = left.AddChild<Sandbox.UI.Panel>( "sticker-editor-adds" );
		AddButton( adds, "Circle", "Sticker.Layer( Shape.Circle( 0.6 ), \"#295fc4\" );" );
		AddButton( adds, "Star", "Sticker.Layer( Shape.Star( 5, 0.8, 0.35 ), \"#fab103\" );" );
		AddButton( adds, "Heart", "Sticker.Layer( Shape.Stock( \"Heart\" ), \"#e11103\" );" );
		AddButton( adds, "Rectangle", "Sticker.Layer( Shape.RoundRect( 1.6, 0.9, 0.15 ), \"#f8ebd4\" );" );
		AddButton( adds, "Text", "Sticker.Layer( Text( \"PICASSO\", Font.Bold ).Scale( 0.45 ), \"#0a0706\" );" );
		AddButton( adds, "Shine", "Sticker.Layer( Shape.Circle( 0.5 ), \"#ffffff\" ).Foil();" );
		AddButton( adds, "Flash on shoot", "Sticker.On( Event.Shoot, React.Flash, 0.4 );" );

		_chips = left.AddChild<Sandbox.UI.Panel>( "sticker-chips" );
		for ( int m = 0; m < PicassoStickerMaterials.Count; m++ )
		{
			int material = m;
			var chip = _chips.AddChild<Sandbox.UI.Panel>( "sticker-chip" );
			chip.AddChild( new Sandbox.UI.Label( PicassoStickerMaterials.TitleOf( m ).ToUpperInvariant() ) );
			System.Action pick = () => SetMaterial( material );
			chip.AddEventListener( "onclick", pick );
			_chipPanels.Add( chip );
		}

		var borderRow = left.AddChild<Sandbox.UI.Panel>( "sticker-slider" );
		borderRow.AddChild( new Sandbox.UI.Label( "BORDER" ) ).AddClass( "dock-type" );
		_border = borderRow.AddChild( new PicassoSlider() );
		_border.Min = 0f;
		_border.Max = PicassoStickerDesign.MostBorder;
		_border.Decimals = 2;
		System.Action<float> border = SetBorder;
		_border.Changed = border;

		_code = left.AddChild( new Sandbox.UI.TextEntry() );
		_code.AddClass( "sticker-code picasso-scroll" );
		_code.Multiline = true;
		_code.Text = code;
		System.Action<string> typed = text => { _changedAt = RealTime.Now; };
		_code.OnTextEdited = typed;

		_errors = left.AddChild( new Sandbox.UI.Label( "" ) );
		_errors.AddClass( "sticker-errors" );

		var right = AddChild<Sandbox.UI.Panel>( "sticker-editor-right" );
		_preview = right.AddChild<Sandbox.UI.Panel>( "sticker-preview" );
		right.AddChild( new Sandbox.UI.Label( "Shapes: Circle, Ellipse, Rect, RoundRect, Polygon, Star, Path(\"M L Q C Z\"), Line, Stock(name), Text; then Union, Subtract, Intersect, Outline, Stroke, Move, Turn, Scale, Mirror" ) ).AddClass( "sticker-help" );
		_changedAt = 0f;
	}

	void AddButton( Sandbox.UI.Panel parent, string label, string line )
	{
		System.Action add = () =>
		{
			_code.Text = _code.Text.TrimEnd() + "\n" + line + "\n";
			_changedAt = RealTime.Now;
		};
		parent.AddChild( new PicassoButton( label, "ghost", add ) );
	}

	// Material and border edit the code's own line, so the code stays the one truth
	void SetMaterial( int material )
	{
		ReplaceCall( "Sticker.Material(", "Sticker.Material( Material." + PicassoStickerMaterials.NameOf( material ) + " );" );
	}

	void SetBorder( float width )
	{
		var colour = _design is null ? "#ffffff" : _design.BorderColour;
		ReplaceCall( "Sticker.Border(", $"Sticker.Border( {PicassoStickerEditor.Decimal( width )}, \"{colour}\" );" );
	}

	// A width as code writes it: invariant, at most 3 decimals
	public static string Decimal( float value )
	{
		var thousandths = (int)Math.Round( value * 1000f );
		var whole = thousandths / 1000;
		var rest = Math.Abs( thousandths % 1000 );
		return rest == 0 ? whole.ToString() : whole + "." + rest.ToString( "000" ).TrimEnd( '0' );
	}

	void ReplaceCall( string start, string line )
	{
		var lines = _code.Text.Split( '\n' ).ToList();
		var at = lines.FindIndex( l => l.TrimStart().StartsWith( start ) );
		if ( at >= 0 ) lines[at] = line;
		else lines.Insert( Math.Min( 1, lines.Count ), line );
		_code.Text = string.Join( "\n", lines );
		_changedAt = RealTime.Now;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _stickers is null ) return;
		if ( _changedAt >= 0f && RealTime.Now - _changedAt >= RedrawDelay )
		{
			_changedAt = -1f;
			Reread();
		}

		if ( !_shown && _picture is not null && _picture.Ready && _picture.Colour is not null )
		{
			_shown = true;
			_stickers.Textures.Use( _picture );
			_stickers.Textures.Release( _previewPicture );
			_previewPicture = _picture;
			_preview.Style.BackgroundImage = _picture.Colour;
			_preview.SetClass( "loading", false );
		}
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _stickers is null ) return;
		_stickers.Textures.Release( _picture );
		_stickers.Textures.Release( _previewPicture );
		_picture = null;
		_previewPicture = null;
	}

	void Reread()
	{
		var text = _code.Text ?? "";
		if ( text == _read && _design is not null ) return;
		_read = text;
		var design = _reader.Read( text );
		if ( _reader.Errors.Count > 0 )
		{
			var e = _reader.Errors[0];
			_errors.Text = $"Line {e.Line}, column {e.Column}: {e.Message}";
			_errors.SetClass( "hidden", false );
			return;
		}

		_errors.SetClass( "hidden", true );
		_design = design.Sanitized();
		for ( int i = 0; i < _chipPanels.Count; i++ ) _chipPanels[i].SetClass( "active", i == _design.Material );
		_border.Set( _design.Border, false );
		var picture = _stickers.Textures.Of( _design );
		_stickers.Textures.Use( picture );
		_stickers.Textures.Release( _picture );
		_picture = picture;
		_shown = false;
		_preview.SetClass( "loading", true );
	}

	/// <summary>Keeps the design as yours; returns its name, "" when its code has a mistake (shown).</summary>
	public string Save()
	{
		Reread();
		if ( _design is null || _reader.Errors.Count > 0 ) return "";
		if ( _design.Layers.Count == 0 )
		{
			_errors.Text = "Add a shape or text first";
			_errors.SetClass( "hidden", false );
			return "";
		}

		return _stickers.SaveDesign( _design, _replacing );
	}
}
