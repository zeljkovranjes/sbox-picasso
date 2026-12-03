/// <summary>
/// Engine-free checks of your paint layers (the Layers list): new strokes go after their layer's and under the ones
/// above; strokes sort into layer order keeping their own order; a hidden layer's strokes are skipped and a faint
/// layer's laid fainter when a canvas is played (stroke ids still their places, the same as leaving them out of the
/// list); saved layers read back checked; adding, duplicating, moving and removing keep the list sound.
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintSheetsTests
{
	const int Size = 64;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Order( failures );
		Playing( failures );
		Loading( failures );
		Changing( failures );
		return failures;
	}

	static PicassoItemPaintStroke Stroke( int layer, int v, string colour )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "marker";
		stroke.Colour = colour;
		stroke.Seed = v;
		stroke.Layer = layer;
		var packed = new System.Text.StringBuilder();
		for ( int i = 0; i < 10; i++ ) PicassoItemPaintPoints.Add( packed, 500 + i * 300, v, 300 );
		stroke.Points = packed.ToString();
		return stroke;
	}

	static void Order( List<string> failures )
	{
		var sheets = new PicassoPaintSheets();
		var second = sheets.Add();
		var strokes = new List<PicassoItemPaintStroke> { Stroke( 1, 1000, "#ff0000" ), Stroke( 2, 1100, "#00ff00" ), Stroke( 1, 1200, "#0000ff" ) };
		if ( sheets.InOrder( strokes ) ) failures.Add( "Strokes out of layer order read as in order" );
		var sorted = sheets.Sorted( strokes );
		if ( sorted[0].Colour != "#ff0000" || sorted[1].Colour != "#0000ff" || sorted[2].Colour != "#00ff00" ) failures.Add( "Sorting into layers lost the strokes' own order" );
		if ( sheets.InsertAt( sorted, 1 ) != 2 ) failures.Add( "A new stroke on the bottom layer doesn't go under the top layer's" );
		if ( sheets.InsertAt( sorted, second.Id ) != 3 ) failures.Add( "A new stroke on the top layer doesn't go last" );
		// A stroke painted before layers (layer 0) is the bottom layer's
		if ( sheets.Of( 0 ).Id != 1 || sheets.IndexOf( 0 ) != 0 ) failures.Add( "A stroke with no layer isn't on the bottom one" );
	}

	static PicassoPaintRaster Played( List<PicassoItemPaintStroke> strokes, PicassoPaintSheets sheets )
	{
		var raster = new PicassoPaintRaster( Size );
		var replay = new PicassoPaintReplay();
		replay.Sheets = sheets;
		replay.Whole( raster, strokes, 1 );
		replay.Finish();
		return raster;
	}

	static void Playing( List<string> failures )
	{
		var sheets = new PicassoPaintSheets();
		var top = sheets.Add();
		var strokes = new List<PicassoItemPaintStroke> { Stroke( 1, 1000, "#ff0000" ), Stroke( top.Id, 1000, "#00ff00" ) };

		// Hidden: as if the top layer's stroke weren't there, but the bottom stroke keeps its id
		top.Visible = false;
		var hidden = Played( strokes, sheets );
		var alone = Played( new List<PicassoItemPaintStroke> { strokes[0] }, null );
		var differ = 0;
		for ( int i = 0; i < Size * Size; i++ )
			if ( MathF.Abs( hidden.Pixels[i].a - alone.Pixels[i].a ) > 0.0001f || MathF.Abs( hidden.Pixels[i].g - alone.Pixels[i].g ) > 0.0001f || hidden.Ids[i] == 2 ) differ++;
		if ( differ > 0 ) failures.Add( differ + " texels of a hidden layer's paint show" );

		// Faint: laid as a stroke of that opacity would be
		top.Visible = true;
		top.Opacity = 0.4f;
		var faint = Played( strokes, sheets );
		var faded = new List<PicassoItemPaintStroke> { strokes[0], strokes[1].Copy() };
		faded[1].Opacity = 0.4f;
		var expected = Played( faded, null );
		differ = 0;
		for ( int i = 0; i < Size * Size; i++ )
			if ( MathF.Abs( faint.Pixels[i].g - expected.Pixels[i].g ) > 0.0001f || MathF.Abs( faint.Pixels[i].a - expected.Pixels[i].a ) > 0.0001f || faint.Ids[i] != expected.Ids[i] ) differ++;
		if ( differ > 0 ) failures.Add( differ + " texels of a 40% layer differ from its strokes laid at 40%" );
		if ( strokes[1].Opacity != 1f ) failures.Add( "Playing a faint layer changed its stroke" );
		if ( sheets.Played( strokes ) == strokes ) failures.Add( "A faint layer's strokes weren't laid fainter" );
		top.Opacity = 1f;
		if ( sheets.Played( strokes ) != strokes ) failures.Add( "Fully opaque layers copied the strokes" );
	}

	static void Loading( List<string> failures )
	{
		var sheets = new PicassoPaintSheets();
		sheets.Load( null, 0 );
		if ( sheets.All.Count != 1 || sheets.Active.Name != "Layer 1" ) failures.Add( "No saved layers didn't read as one layer" );
		var saved = new List<PicassoPaintSheet>();
		var a = new PicassoPaintSheet();
		a.Id = 4;
		a.Name = "  ";
		a.Opacity = 3f;
		saved.Add( a );
		var b = new PicassoPaintSheet();
		b.Id = 4;
		b.Name = "Twin";
		saved.Add( b );
		var c = new PicassoPaintSheet();
		c.Id = -2;
		saved.Add( c );
		sheets.Load( saved, 9 );
		if ( sheets.All.Count != 1 || sheets.All[0].Name != "Layer 4" || sheets.All[0].Opacity != 1f ) failures.Add( "Saved layers weren't checked: duplicate ids, empty names, opacity past 1" );
		if ( sheets.ActiveId != 4 ) failures.Add( "A missing active layer didn't fall back to the top one" );
		a.Name = "Changed";
		if ( sheets.All[0].Name == "Changed" ) failures.Add( "Loading kept the saved layers themselves, not copies" );
	}

	static void Changing( List<string> failures )
	{
		var sheets = new PicassoPaintSheets();
		var first = sheets.Active;
		var second = sheets.Add();
		var third = sheets.Add();
		if ( sheets.All.Count != 3 || sheets.ActiveId != third.Id || third.Name != "Layer 3" ) failures.Add( "Adding layers didn't stack them, named, the new one active" );
		sheets.ActiveId = first.Id;
		var copy = sheets.Duplicate( first.Id );
		if ( sheets.IndexOf( copy.Id ) != 1 || copy.Name != "Layer 1 copy" || sheets.ActiveId != copy.Id ) failures.Add( "A duplicate isn't right over its layer, named and active" );
		if ( !sheets.Move( first.Id, 3 ) || sheets.All[3].Id != first.Id ) failures.Add( "Moving a layer to the top didn't" );
		if ( sheets.Move( first.Id, 3 ) ) failures.Add( "Moving a layer where it is counted as a move" );
		if ( sheets.Below( first.Id ).Id != third.Id || sheets.Below( sheets.All[0].Id ) is not null ) failures.Add( "The layer below isn't found" );
		sheets.ActiveId = second.Id;
		sheets.Remove( second.Id );
		if ( sheets.Has( second.Id ) || !sheets.Has( sheets.ActiveId ) ) failures.Add( "Removing the active layer left it, or nothing active" );
		while ( sheets.All.Count > 1 ) sheets.Remove( sheets.All[0].Id );
		if ( sheets.Remove( sheets.All[0].Id ) ) failures.Add( "The last layer was removed" );
		for ( int i = 0; i < PicassoPaintSheets.MostSheets + 2; i++ ) sheets.Add();
		if ( sheets.All.Count != PicassoPaintSheets.MostSheets || sheets.Add() is not null ) failures.Add( "More layers than the most were added" );
	}
}
