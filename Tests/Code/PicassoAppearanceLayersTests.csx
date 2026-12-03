/// <summary>
/// Engine-free checks that appearance code carries your paint's layers (<c>Paint.Layer</c>, a stroke's <c>layer:</c>):
/// two layers with their names, opacity, hidden and locked and strokes on both read back the same; code without layers
/// reads as before (one layer, every stroke on it); an id no layer has goes to the bottom layer; strokes come back in
/// layer order; malformed lines are mistakes. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoAppearanceLayersTests
{
	const string Points = "AAAAAgBBBBBg";

	public static List<string> Run()
	{
		var failures = new List<string>();
		TwoLayers( failures );
		WithoutLayers( failures );
		UnknownLayer( failures );
		LayerOrder( failures );
		Original( failures );
		Mistakes( failures );
		return failures;
	}

	static void TwoLayers( List<string> failures )
	{
		var appearance = Painted();
		var sheets = new List<PicassoPaintSheet>();
		sheets.Add( Sheet( 3, "Base coat", 0.75f, true, true ) );
		sheets.Add( Sheet( 1, "Shading \"soft\"", 0.4f, false, false ) );
		appearance.PaintSheets = sheets;
		var strokes = appearance.Pictures[0].Strokes;
		strokes.Add( Spray( PicassoPaintParts.Chest, 3 ) );
		strokes.Add( Fill( PicassoPaintParts.Legs, 3 ) );
		strokes.Add( Spray( PicassoPaintParts.Face, 1 ) );
		strokes.Add( Fill( PicassoPaintParts.Arms, 1 ) );

		var back = Again( failures, "two layers", appearance );
		if ( back is null ) return;
		var wanted = Describe( appearance );
		var got = Describe( back );
		if ( wanted != got ) failures.Add( $"Two layers read back as:\n{got}\nwanted:\n{wanted}" );
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		if ( code != new PicassoAppearanceWriter().Write( back, null ) ) failures.Add( "Two layers: writing what was read back gave other code" );
	}

	static void WithoutLayers( List<string> failures )
	{
		var appearance = Painted();
		appearance.Pictures[0].Strokes.Add( Spray( PicassoPaintParts.Chest, 0 ) );
		appearance.Pictures[0].Strokes.Add( Fill( PicassoPaintParts.Legs, 0 ) );
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		if ( code.Contains( "Paint.Layer(" ) || code.Contains( ", layer: " ) ) failures.Add( $"Paint without layers was written with layers:\n{code}" );
		var back = Again( failures, "without layers", appearance );
		if ( back is null ) return;
		if ( back.PaintSheets is not null ) failures.Add( "Paint without layers read back with layers" );
		if ( Describe( back ) != Describe( appearance ) ) failures.Add( $"Paint without layers read back as:\n{Describe( back )}" );

		// Code written before layers (a stroke with its finish, opacity and size) reads as it did
		var old = Read( failures, "old code", "Paint.Model( \"m\" );\nPaint.Stroke( \"skin\", \"chest\", Brush.Spray, Color.Parse( \"#e11103\" ), 0.5, 1907, \"" + Points + "\", \"Glow\", 1, 1 );\nPaint.Stroke( \"skin\", \"legs\", Brush.Fill, Color.Parse( \"#295fc4\" ) );\n" );
		if ( old is null ) return;
		if ( old.PaintSheets is not null || old.Pictures.Count != 1 || old.Pictures[0].Strokes.Count != 2 || old.Pictures[0].Strokes[0].Layer != 0 || old.Pictures[0].Strokes[1].Layer != 0 )
			failures.Add( $"Old code read as {old.Pictures.Count} skins, layers {(old.PaintSheets is null ? "none" : old.PaintSheets.Count.ToString())}" );
	}

	static void UnknownLayer( List<string> failures )
	{
		var back = Read( failures, "unknown layer", "Paint.Model( \"m\" );\nPaint.Layer( 2, \"A\", 1, false, false );\nPaint.Layer( 4, \"B\", 1, false, false );\nPaint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#ff0000\" ), layer: 9 );\nPaint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#00ff00\" ) );\nPaint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#0000ff\" ), layer: 4 );\n" );
		if ( back is null ) return;
		var strokes = back.Pictures[0].Strokes;
		if ( strokes.Count != 3 || strokes[0].Layer != 2 || strokes[1].Layer != 2 || strokes[2].Layer != 4 )
			failures.Add( $"An unknown layer or none didn't go to the bottom layer: {Layers( strokes )}" );
		// An empty name is the layer's own
		var unnamed = Read( failures, "unnamed layer", "Paint.Layer( 7, \"  \", 1, false, false );" );
		if ( unnamed is not null && (unnamed.PaintSheets.Count != 1 || unnamed.PaintSheets[0].Name != "Layer 7") ) failures.Add( "An unnamed layer wasn't called Layer 7" );
	}

	static void LayerOrder( List<string> failures )
	{
		var back = Read( failures, "layer order", "Paint.Model( \"m\" );\nPaint.Layer( 1, \"Under\", 1, false, false );\nPaint.Layer( 2, \"Over\", 1, false, false );\nPaint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#ff0000\" ), layer: 2 );\nPaint.Stroke( \"skin\", \"face\", Brush.Fill, Color.Parse( \"#00ff00\" ), layer: 1 );\n" );
		if ( back is null ) return;
		var strokes = back.Pictures[0].Strokes;
		if ( strokes.Count != 2 || strokes[0].Layer != 1 || strokes[0].Part != PicassoPaintParts.Face || strokes[1].Layer != 2 )
			failures.Add( $"Strokes didn't come back in layer order: {Layers( strokes )}" );
	}

	static void Original( List<string> failures )
	{
		var back = Read( failures, "original", "Paint.Model( \"m\" );\nPaint.Layer( 1, \"A\", 1, false, false );\nCharacter.Original();\n" );
		if ( back is not null && back.PaintSheets is not null ) failures.Add( "Character.Original() left the layers" );
	}

	static void Mistakes( List<string> failures )
	{
		Mistake( failures, "Paint.Layer( 0, \"A\", 1, false, false );", "id is a whole number" );
		Mistake( failures, "Paint.Layer( 1, \"A\", 1, false, false );\nPaint.Layer( 1, \"B\", 1, false, false );", "listed twice" );
		Mistake( failures, "Paint.Layer( 1, \"A\", 1, 0, false );", "true or false" );
		Mistake( failures, "Paint.Layer( 1, \"A\", 1.5, false, false );", "opacity goes from 0 to 1" );
		Mistake( failures, "Paint.Layer( 1, \"A\", 1, false );", "Takes 5 values" );
		Mistake( failures, "Paint.Layer( 1, \"" + new string( 'x', PicassoPaintSheets.MostName + 1 ) + "\", 1, false, false );", "at most " + PicassoPaintSheets.MostName );
		var many = new System.Text.StringBuilder();
		for ( int i = 1; i <= PicassoPaintSheets.MostSheets + 1; i++ ) many.Append( "Paint.Layer( " + i + ", \"L\", 1, false, false );\n" );
		Mistake( failures, many.ToString(), "at most " + PicassoPaintSheets.MostSheets + " layers" );
		Mistake( failures, "Paint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#ff0000\" ), layer: 0 );", "whole number from 1" );
		Mistake( failures, "Paint.Stroke( \"skin\", \"chest\", Brush.Fill, layer: 1, Color.Parse( \"#ff0000\" ) );", "comes last" );
		Mistake( failures, "Look.Skin( \"a\", layer: 1 );", "Only Paint.Stroke" );
		Mistake( failures, "Paint.Stroke( \"skin\", \"chest\", Brush.Fill, Color.Parse( \"#ff0000\" ), side: 1 );", "Only a stroke's layer" );
	}

	// ---- Helpers

	static PicassoAppearance Painted()
	{
		var appearance = new PicassoAppearance();
		appearance.PaintModel = "models/citizen/citizen.vmdl";
		var picture = new PicassoAppearancePicture();
		picture.Key = "citizen_skin";
		picture.Png = "iVBORw0KGgo=";
		picture.Strokes = new List<PicassoItemPaintStroke>();
		appearance.Pictures.Add( picture );
		return appearance;
	}

	static PicassoPaintSheet Sheet( int id, string name, float opacity, bool visible, bool locked )
	{
		var sheet = new PicassoPaintSheet();
		sheet.Id = id;
		sheet.Name = name;
		sheet.Opacity = opacity;
		sheet.Visible = visible;
		sheet.Locked = locked;
		return sheet;
	}

	static PicassoItemPaintStroke Spray( int part, int layer )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "spray";
		stroke.Colour = "#e11103";
		stroke.Softness = 0.25f;
		stroke.Seed = 1907 + part;
		stroke.Points = Points;
		stroke.Part = part;
		stroke.Layer = layer;
		return stroke;
	}

	static PicassoItemPaintStroke Fill( int part, int layer )
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "fill";
		stroke.Colour = "#295fc4";
		stroke.Part = part;
		stroke.Layer = layer;
		return stroke;
	}

	static PicassoAppearance Again( List<string> failures, string name, PicassoAppearance appearance )
	{
		return Read( failures, name, new PicassoAppearanceWriter().Write( appearance, null ) );
	}

	static PicassoAppearance Read( List<string> failures, string name, string code )
	{
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( result.IsGood ) return result.Appearance;
		failures.Add( $"{name}: doesn't read: {result.FirstError()}\n{code}" );
		return null;
	}

	static void Mistake( List<string> failures, string code, string says )
	{
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( result.IsGood ) failures.Add( $"No mistake found in: {code}" );
		else if ( result.FirstError().Message.IndexOf( says ) < 0 ) failures.Add( $"Mistake in `{code}` says \"{result.FirstError().Message}\", wanted \"{says}\"" );
	}

	static string Describe( PicassoAppearance appearance )
	{
		var text = new System.Text.StringBuilder();
		if ( appearance.PaintSheets is null ) text.Append( "no layers\n" );
		else
			foreach ( var sheet in appearance.PaintSheets )
				text.Append( $"layer {sheet.Id} [{sheet.Name}] {sheet.Opacity.ToString( "R" )} visible {sheet.Visible} locked {sheet.Locked}\n" );
		foreach ( var picture in appearance.Pictures )
		{
			text.Append( $"skin [{picture.Key}] [{picture.Png}]\n" );
			if ( picture.Strokes is null ) continue;
			foreach ( var stroke in picture.Strokes )
				text.Append( $"  {stroke.Tool} {stroke.Colour} part {stroke.Part} seed {stroke.Seed} [{stroke.Points}] layer {stroke.Layer}\n" );
		}
		return text.ToString();
	}

	static string Layers( List<PicassoItemPaintStroke> strokes )
	{
		var ids = new List<string>();
		foreach ( var stroke in strokes ) ids.Add( stroke.Part + "@" + stroke.Layer );
		return string.Join( " ", ids );
	}
}
