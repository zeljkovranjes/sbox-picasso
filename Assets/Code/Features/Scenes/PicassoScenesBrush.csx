/// <summary>
/// The right dock in Paint and Sticker modes: the brush's colour and size, or the sticker to stamp and its size. Kept
/// between visits (<see cref="PicassoUiMemory"/>).
/// </summary>
public sealed class PicassoScenesBrush : Sandbox.UI.Panel
{
	const string Memory = "scenes/brush/";

	PicassoScenesEditor _editor;
	string _mode = "";

	public PicassoScenesBrush( PicassoScenesEditor editor )
	{
		_editor = editor;
		AddClass( "scenes-brush" );
		var colour = PicassoUiMemory.Get( Memory + "colour", _editor.BrushColour );
		if ( PicassoSceneRules.SafeColour( colour ) ) _editor.BrushColour = colour;
		_editor.BrushSize = PicassoUiMemory.GetNumber( Memory + "size", (int)_editor.BrushSize );
		var sticker = PicassoUiMemory.Get( Memory + "sticker", _editor.Sticker );
		if ( PicassoSceneCatalog.IsSticker( sticker ) ) _editor.Sticker = sticker;
		_editor.StickerSize = PicassoUiMemory.GetNumber( Memory + "stickersize", (int)_editor.StickerSize );
	}

	public void Show( string mode )
	{
		if ( mode == _mode ) return;
		_mode = mode;
		DeleteChildren( true );
		if ( mode == PicassoScenesEditor.PaintMode ) BuildPaint();
		else BuildSticker();
	}

	void BuildPaint()
	{
		var section = AddChild( new PicassoPropertySection( "Brush", true ) );
		var row = section.Add( new PicassoPropertyRow( "Colour", "colour" ) );
		var swatch = row.AddControl( new PicassoColourSwatch() ) as PicassoColourSwatch;
		swatch.Show( _editor.BrushColour );
		System.Action<string> changed = hex =>
		{
			if ( !PicassoSceneRules.SafeColour( hex ) ) return;
			_editor.BrushColour = hex;
			swatch.Show( hex );
			PicassoUiMemory.Set( Memory + "colour", hex );
		};
		System.Action open = () => { PicassoColourPanel.OpenBelow( swatch, _editor.BrushColour, changed, changed ); };
		swatch.Clicked = open;

		var size = section.Add( new PicassoPropertyRow( "Size", "slider" ) ).AddSlider();
		size.Min = 1f;
		size.Max = 64f;
		size.Step = 1f;
		size.Decimals = 0;
		size.Unit = " in";
		size.Default = 6f;
		size.Set( _editor.BrushSize, false );
		System.Action<float> sized = value =>
		{
			_editor.BrushSize = value;
			PicassoUiMemory.SetNumber( Memory + "size", (int)value );
		};
		size.Changed = sized;
		AddChild( new Sandbox.UI.Label( "Paint stays on what you painted, the map or a prop, and moves with it." ) ).AddClass( "scenes-help" );
	}

	void BuildSticker()
	{
		var section = AddChild( new PicassoPropertySection( "Sticker", true ) );
		var grid = section.Content.AddChild<Sandbox.UI.Panel>( "scenes-stickers" );
		var names = PicassoSceneCatalog.Stickers();
		for ( int i = 0; i < names.Length; i++ )
		{
			string name = names[i];
			var tile = grid.AddChild<Sandbox.UI.Panel>( "scenes-sticker" );
			var label = tile.AddChild( new Sandbox.UI.Label( PicassoSceneCatalog.StickerName( name ) ) );
			PicassoText.Clip( label );
			tile.SetClass( "picked", name == _editor.Sticker );
			System.Action pick = () =>
			{
				_editor.Sticker = name;
				PicassoUiMemory.Set( Memory + "sticker", name );
				foreach ( var child in grid.Children ) child.SetClass( "picked", false );
				tile.SetClass( "picked", true );
			};
			tile.AddEventListener( "onclick", pick );
		}
		var size = section.Add( new PicassoPropertyRow( "Size", "slider" ) ).AddSlider();
		size.Min = 4f;
		size.Max = 128f;
		size.Step = 1f;
		size.Decimals = 0;
		size.Default = 16f;
		size.Set( _editor.StickerSize, false );
		System.Action<float> sized = value =>
		{
			_editor.StickerSize = value;
			PicassoUiMemory.SetNumber( Memory + "stickersize", (int)value );
		};
		size.Changed = sized;
	}
}
