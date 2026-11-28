/// <summary>
/// Engine-free checks of batch 7 of the effect-code additions: flipbook frame timing on the shared clock and the
/// flipbook caps (frames, pixels, the same flipbook made again), projected patterns (one cache slot per different
/// pattern, reused, the pace of making them, the least used given up, at most three changes a second, the light-only
/// fields held to their ranges), the weapon skin palette (order, near colours once, finishes and motions, the cap, bad
/// colours left out, what scripts read) and old effects unchanged. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxCraftTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		FrameTiming( failures );
		Flipbooks( failures );
		PatternKeys( failures );
		PatternCache( failures );
		PatternFlashes( failures );
		PatternFields( failures );
		SkinColours( failures );
		SkinScripts( failures );
		OldEffects( failures );
		return failures;
	}

	// The frame shown is the clock times the pace, round the frames, the same for the same clock; held to the caps
	static void FrameTiming( List<string> failures )
	{
		if ( PicassoFxCraftLayer.FrameAt( 0, 8f, 4 ) != 0 ) failures.Add( "frames: the clock's start isn't frame 0" );
		if ( PicassoFxCraftLayer.FrameAt( 0.13, 8f, 4 ) != 1 ) failures.Add( "frames: an eighth of a second at 8 a second isn't frame 1" );
		if ( PicassoFxCraftLayer.FrameAt( 0.51, 8f, 4 ) != 0 ) failures.Add( "frames: four frames on isn't round to frame 0" );
		if ( PicassoFxCraftLayer.FrameAt( 1000.39, 8f, 4 ) != PicassoFxCraftLayer.FrameAt( 1000.39, 8f, 4 ) ) failures.Add( "frames: the same clock gave two frames" );
		if ( PicassoFxCraftLayer.FrameAt( 12345.6, 5f, 1 ) != 0 ) failures.Add( "frames: one picture shows a frame past 0" );
		if ( PicassoFxCraftLayer.FrameAt( double.NaN, 8f, 4 ) != 0 || PicassoFxCraftLayer.FrameAt( double.PositiveInfinity, 8f, 4 ) != 0 ) failures.Add( "frames: a clock that isn't a number isn't frame 0" );
		var back = PicassoFxCraftLayer.FrameAt( -0.3, 8f, 4 );
		if ( back < 0 || back > 3 ) failures.Add( $"frames: a clock before 0 gave frame {back}" );
		// 100 a second is held to the most: one second on is that many frames
		if ( PicassoFxCraftLayer.FrameAt( 1.01, 100f, 50 ) != (int)PicassoFxCaps.FramesMostFps ) failures.Add( "frames: the pace isn't held to its most" );
		if ( PicassoFxCraftLayer.CleanFps( double.NaN ) != PicassoFxCaps.FramesDefaultFps || PicassoFxCraftLayer.CleanFps( 0 ) != PicassoFxCaps.FramesLeastFps ) failures.Add( "frames: a bad pace isn't the default or the least" );
		// A whole run of frames: each frame shows 1/fps seconds, in order
		var changes = 0;
		var last = 0;
		for ( int step = 0; step <= 100; step++ )
		{
			var frame = PicassoFxCraftLayer.FrameAt( step * 0.01, 4f, 8 );
			if ( frame != last && frame != (last + 1) % 8 ) failures.Add( $"frames: jumped from {last} to {frame}" );
			if ( frame != last ) changes++;
			last = frame;
		}
		if ( changes != 4 ) failures.Add( $"frames: {changes} pages turned in a second at 4 a second" );
	}

	// Pixels.Frames: frames in order (repeats allowed), the pace on the layer, the caps, the same flipbook made again
	static void Flipbooks( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var a = Pixels( \"8\" );\nvar b = Pixels( \"9.\", \".9\" );\nvar s = Sprite();\ns.Picture = Pixels.Frames( a, a, b );\ns.Fps = 30;\nvar again = Sprite();\nagain.Picture = Pixels.Frames( a, a, b );\nvar other = Sprite();\nother.Picture = Pixels.Frames( b, a );\n", "flipbook" );
		if ( m is not null )
		{
			var s = m.Effect.Layers[0].Extras;
			var book = s.Pixels;
			if ( book is null || book.FrameCount != 3 ) failures.Add( "flipbook: not three frames" );
			else
			{
				if ( book.Frame( 0 ) != book.Frame( 1 ) || book.Frame( 2 ).Width != 2 ) failures.Add( "flipbook: frames not in order" );
				if ( book.Frame( 3 ) != book.Frame( 0 ) || book.Frame( -1 ) != book.Frame( 2 ) ) failures.Add( "flipbook: frames don't go round" );
				if ( book.Key != book.Frame( 0 ).Key || book.Width != 1 ) failures.Add( "flipbook: it doesn't read as its first frame" );
			}
			if ( s.Craft is null || s.Craft.Fps != PicassoFxCaps.FramesMostFps ) failures.Add( "flipbook: Fps 30 not held to the most" );
			if ( m.Effect.Layers[1].Extras.Pixels != book ) failures.Add( "flipbook: the same frames made a second flipbook" );
			if ( m.Effect.Layers[2].Extras.Pixels == book ) failures.Add( "flipbook: other frames gave the same flipbook" );
		}

		// Too many frames don't compile; frames past the pixels cap are left out (said), not faulted
		if ( new PicassoFxCompiler( library ).Compile( "var a = Pixels( \"8\" );\nvar f = Pixels.Frames( a, a, a, a, a, a, a, a, a );\n" ).IsGood ) failures.Add( "flipbook: nine frames compiled" );
		var row = new string( '8', PicassoFxCaps.PixelsMostSide );
		var big = "var big = Pixels( " + string.Join( ", ", Rows( row, PicassoFxCaps.PixelsMostSide ) ) + " );\nvar dot = Pixels( \"9\" );\nvar s = Sprite();\ns.Picture = Pixels.Frames( big, big, dot );\n";
		var capped = Machine( failures, library, big, "flipbook pixels cap" );
		if ( capped is not null )
		{
			var book = capped.Effect.Layers[0].Extras.Pixels;
			if ( book is null || book.FrameCount != 2 ) failures.Add( $"flipbook: past the pixels cap kept {(book is null ? 0 : book.FrameCount)} frames, not 2" );
			if ( capped.Printed.Count == 0 ) failures.Add( "flipbook: the frames left out weren't said" );
		}
		Faults( failures, library, "var s = Sprite();\ns.Picture = Pixels.Frames( Shapes.Star5 );\n", "a flipbook of a shape" );
		Faults( failures, library, "var a = Pixels( \"8\" );\nvar f = Pixels.Frames( a );\nvar g = Pixels.Frames( f, a );\n", "a flipbook of a flipbook" );
		Faults( failures, library, "var d = Draw( Shapes.Circle );\nd.Fps = 4;\n", "Fps on a drawn shape" );
	}

	static List<string> Rows( string row, int count )
	{
		var rows = new List<string>();
		for ( int i = 0; i < count; i++ ) rows.Add( "\"" + row + "\"" );
		return rows;
	}

	// A pattern's key is its strokes: the same for the same lines in another shape, another when they change
	static void PatternKeys( List<string> failures )
	{
		var a = new PicassoFxShape();
		a.Star( 5, 1f, 0.42f );
		var b = new PicassoFxShape();
		b.Star( 5, 1f, 0.42f );
		if ( PicassoFxCraftPatternBook.KeyOf( a ) != PicassoFxCraftPatternBook.KeyOf( b ) ) failures.Add( "pattern: the same star in two shapes gave two keys" );
		var c = new PicassoFxShape();
		c.Star( 6, 1f, 0.42f );
		if ( PicassoFxCraftPatternBook.KeyOf( a ) == PicassoFxCraftPatternBook.KeyOf( c ) ) failures.Add( "pattern: two stars gave one key" );
		var before = PicassoFxCraftPatternBook.KeyOf( b );
		b.Circle( 0.3f, 12 );
		if ( PicassoFxCraftPatternBook.KeyOf( b ) == before ) failures.Add( "pattern: a shape drawn into kept its key" );
		if ( PicassoFxCraftPatternBook.KeyOf( null ) != "" ) failures.Add( "pattern: no shape has a key" );
	}

	// One slot per different pattern, found again (no new texture), made at the scene's and the player's pace, the least used given up
	static void PatternCache( List<string> failures )
	{
		var book = new PicassoFxCraftPatternBook();
		var slot = book.Add( "S1", "p1", 0f );
		if ( slot < 0 ) failures.Add( "pattern cache: the first pattern wasn't made" );
		if ( book.Find( "S1", 5f ) != slot ) failures.Add( "pattern cache: a made pattern isn't found again" );
		for ( int i = 0; i < 10; i++ ) book.Find( "S1", 6f + i );
		if ( book.Made != 1 ) failures.Add( $"pattern cache: one pattern used again was made {book.Made} times" );
		if ( book.Add( "S2", "p2", 0f ) >= 0 ) failures.Add( "pattern cache: two made in one frame for the scene" );
		book.NewFrame();
		if ( book.Add( "S2", "p1", 0.1f ) >= 0 ) failures.Add( "pattern cache: a player made two within half a second" );
		if ( book.Add( "S2", "p1", 0.6f ) < 0 ) failures.Add( "pattern cache: a player's second pattern after half a second refused" );
		if ( book.Find( "", 1f ) >= 0 || book.Add( "", "p3", 9f ) >= 0 ) failures.Add( "pattern cache: an empty key has a slot" );

		// Fill it, keep using S1: the next new pattern takes the least used slot, never S1's
		var kept = book.Find( "S1", 1f );
		for ( int i = 0; i < PicassoFxCraftPatternBook.Most; i++ )
		{
			book.NewFrame();
			var now = 10f + i;
			book.Find( "S1", now );
			book.Add( "F" + i, "filler" + i, now );
		}
		if ( book.Find( "S1", 100f ) != kept ) failures.Add( "pattern cache: the pattern in use was given up" );
		if ( book.Find( "S2", 100f ) >= 0 ) failures.Add( "pattern cache: the least used pattern wasn't given up" );
		if ( book.Find( "F" + (PicassoFxCraftPatternBook.Most - 1), 100f ) < 0 ) failures.Add( "pattern cache: the newest pattern isn't kept" );
	}

	// Whatever the script does, the pattern shown changes at most three times a second
	static void PatternFlashes( List<string> failures )
	{
		var a = new PicassoFxShape();
		a.Circle( 1f, 24 );
		var b = new PicassoFxShape();
		b.Star( 5, 1f, 0.5f );
		b.Id = 1;
		var craft = new PicassoFxCraftLayer();
		craft.SetPattern( a, null );
		if ( !craft.StepPattern( 0f ) || craft.ShownKey != PicassoFxCraftPatternBook.KeyOf( a ) ) failures.Add( "pattern flashes: the first pattern didn't show at once" );
		if ( !craft.ShownIsCurrent ) failures.Add( "pattern flashes: the shown pattern isn't current" );
		var changes = 0;
		for ( int frame = 1; frame <= 120; frame++ )
		{
			craft.SetPattern( frame % 2 == 0 ? a : b, null );
			if ( craft.StepPattern( frame / 60f ) ) changes++;
		}
		if ( changes > 2 * (int)PicassoFxCaps.MostFlashesPerSecond ) failures.Add( $"pattern flashes: {changes} changes in two seconds" );
		if ( changes < 2 ) failures.Add( "pattern flashes: the pattern never changed" );

		// A shape drawn into after its key: not current until its next key
		craft.SetPattern( a, null );
		craft.StepPattern( 100f );
		a.Circle( 0.5f, 12 );
		if ( craft.ShownIsCurrent ) failures.Add( "pattern flashes: a changed shape still reads as shown" );
		craft.StepPattern( 101f );
		if ( !craft.ShownIsCurrent ) failures.Add( "pattern flashes: the changed shape never showed" );

		// A flipbook as a pattern turns pages no faster either
		var p1 = new PicassoFxPixels();
		p1.Read( new List<string> { "8" } );
		var p2 = new PicassoFxPixels();
		p2.Read( new List<string> { "9" } );
		var flip = new PicassoFxPixels();
		flip.TakeFrames( new List<PicassoFxPixels> { p1, p2 } );
		var lamp = new PicassoFxCraftLayer();
		lamp.SetPattern( null, flip );
		var pages = 0;
		for ( int frame = 0; frame < 60; frame++ )
		{
			lamp.Frame = frame;
			if ( lamp.StepPattern( 200f + frame / 60f ) ) pages++;
		}
		if ( pages > 1 + (int)PicassoFxCaps.MostFlashesPerSecond ) failures.Add( $"pattern flashes: a flipbook pattern changed {pages} times in a second" );
		lamp.SetPattern( null, null );
		lamp.StepPattern( 300f );
		if ( lamp.HasPattern || lamp.ShownKey != "" ) failures.Add( "pattern flashes: no pattern still shows one" );
	}

	// light.Pattern and its fields: light layers only, held to their ranges, "" for none
	static void PatternFields( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var l = Light();\nl.Pattern = Shapes.Star5;\nl.PatternAngle = 500;\nl.PatternSpin = -1000;\nl.PatternAim = new Vector3( 0, 0, 0 );\nvar p = Light();\np.Pattern = Pixels( \"8.8\" );\np.Pattern = \"\";\nvar side = Light();\nside.PatternAim = new Vector3( 2, 0, 0 );\n", "pattern fields" );
		if ( m is not null )
		{
			var c = m.Effect.Layers[0].Extras.Craft;
			if ( c is null || !c.HasPattern || c.PatternShape is null ) failures.Add( "pattern fields: the shape wasn't set" );
			else
			{
				if ( c.PatternAngle != PicassoFxCaps.PatternMostAngle || c.PatternSpin != -PicassoFxCaps.PatternMostSpin ) failures.Add( $"pattern fields: angle {c.PatternAngle} and spin {c.PatternSpin} not held" );
				if ( c.PatternAim.z != -1f ) failures.Add( "pattern fields: no aim isn't straight down" );
			}
			var cleared = m.Effect.Layers[1].Extras.Craft;
			if ( cleared is null || cleared.HasPattern ) failures.Add( "pattern fields: \"\" didn't take the pattern off" );
			var side = m.Effect.Layers[2].Extras.Craft;
			if ( side is null || side.PatternAim.x != 1f ) failures.Add( "pattern fields: the aim isn't made 1 long" );
		}
		Faults( failures, library, "var s = Sprite();\ns.Pattern = Shapes.Star5;\n", "a sprite layer's pattern" );
		Faults( failures, library, "var l = Light();\nl.Pattern = 5;\n", "a number as a pattern" );
		Faults( failures, library, "var l = Light();\nl.Pattern = Shape();\n", "an empty shape as a pattern" );
	}

	// The skin's colours: whole then parts, colour, pattern colour, finish, motion; near ones once, at most 8, bad ones out
	static void SkinColours( List<string> failures )
	{
		var finishes = new PicassoFxCraftTestFinishes();
		finishes.Put( "Gold", "#ffd700" );
		var look = new PicassoItemLook();
		look.Whole.Colour = "#ff0000";
		look.Whole.Finish = "Gold";
		var grip = new PicassoItemPaint();
		grip.Name = "Grip";
		grip.Colour = "#fe0101";
		grip.PatternColour = "#00ff00";
		look.Parts.Add( grip );
		var bad = new PicassoItemPaint();
		bad.Name = "Stock";
		bad.Colour = "not a colour";
		bad.Finish = "Nobody's";
		look.Parts.Add( bad );
		var barrel = new PicassoItemPaint();
		barrel.Name = "Barrel";
		barrel.Motion = "Palette";
		barrel.Palette = "#0000ff #ffffff";
		look.Parts.Add( barrel );

		var colours = new PicassoFxCraftSkinColours();
		var p = new PicassoFxPalette();
		colours.Gather( look, finishes, p );
		if ( p.Count != 5 ) failures.Add( $"skin palette: {p.Count} colours, not 5 (red, gold, green, blue, white)" );
		else
		{
			if ( p.R( 0 ) != 1f || p.G( 0 ) != 0f ) failures.Add( "skin palette: the whole colour isn't first" );
			if ( !Near( p.G( 1 ), 0.843f, 0.01f ) || p.B( 1 ) != 0f ) failures.Add( "skin palette: the finish's tint isn't second" );
			if ( p.G( 2 ) != 1f || p.R( 2 ) != 0f ) failures.Add( "skin palette: the pattern colour isn't third (the near red kept once)" );
			if ( p.B( 3 ) != 1f || p.R( 3 ) != 0f || p.R( 4 ) != 1f || p.B( 4 ) != 1f ) failures.Add( "skin palette: the motion's palette isn't last, in order" );
		}

		// A motion without its own palette brings the motion's own colours; never past the cap
		var busy = new PicassoItemLook();
		busy.Whole.Motion = "Rainbow";
		var more = new PicassoItemPaint();
		more.Name = "Front";
		more.Colour = "#123456";
		more.Motion = "Palette";
		more.Palette = "#654321 #abcdef #fedcba #0f0f0f";
		busy.Parts.Add( more );
		colours.Gather( busy, finishes, p );
		if ( p.Count != PicassoFxCaps.SkinPaletteMost ) failures.Add( $"skin palette: {p.Count} colours kept, not {PicassoFxCaps.SkinPaletteMost}" );
		colours.Gather( null, finishes, p );
		if ( p.Count != 0 ) failures.Add( "skin palette: no skin has colours" );
		colours.Gather( look, null, p );
		if ( p.Count != 4 ) failures.Add( $"skin palette: without finishes {p.Count} colours, not 4" );
		var plain = new PicassoItemLook();
		colours.Gather( plain, finishes, p );
		if ( p.Count != 0 ) failures.Add( "skin palette: an unpainted item has colours" );
	}

	// Scripts read the palette (white without one), its count, and only on Weapon
	static void SkinScripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var g = Sprite();\ng.Color = Weapon.SkinPalette( 3 );\ng.Size = Weapon.SkinPaletteCount + 1;\n";
		var none = Machine( failures, library, source, "skin palette none" );
		if ( none is not null )
		{
			var l = none.Effect.Layers[0];
			if ( l.Colour.r != 1f || l.Colour.g != 1f || l.Colour.b != 1f || l.Size != 1f ) failures.Add( "skin palette: without a skin it isn't white and 0" );
		}
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood )
		{
			var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
			m.Extras.Crafts.SkinPalette.Add( 1f, 0f, 0f );
			m.Extras.Crafts.SkinPalette.Add( 0f, 0f, 1f );
			if ( !m.Build( 30000 ) ) failures.Add( $"skin palette: faults at line {m.FaultLine}: {m.Fault}" );
			else
			{
				var l = m.Effect.Layers[0];
				// 3 goes round two colours to the second
				if ( l.Colour.b != 1f || l.Colour.r != 0f ) failures.Add( "skin palette: SkinPalette( 3 ) didn't go round to blue" );
				if ( l.Size != 3f ) failures.Add( $"skin palette: SkinPaletteCount read {l.Size - 1}" );
			}
		}
		Faults( failures, library, "var c = Player.SkinPalette( 0 );\n", "SkinPalette off Weapon" );
	}

	// Old scripts: no layer gets batch 7 settings, a picture stays one picture
	static void OldEffects( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var old = Machine( failures, library, "var s = Sprite();\ns.Picture = Pixels( \"8\" );\nvar l = Light();\nl.Size = 60;\nvar d = Draw( Shapes.Circle );\n", "old effect" );
		if ( old is null ) return;
		foreach ( var l in old.Effect.Layers )
			if ( l.Extras.Craft is not null ) failures.Add( "old effects: a layer has batch 7 settings without asking" );
		var still = old.Effect.Layers[0].Extras.Pixels;
		if ( still is null || still.Frames is not null || still.FrameCount != 1 || still.Frame( 5 ) != still ) failures.Add( "old effects: one picture reads as a flipbook" );
		if ( old.Extras.Crafts.SkinPalette.Count != 0 ) failures.Add( "old effects: a skin palette without asking" );
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood && new PicassoFxMachine( library, program, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( $"{what}: built, but should have faulted" );
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		if ( !m.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults at line {m.FaultLine}: {m.Fault}" );
			return null;
		}
		return m;
	}
}
