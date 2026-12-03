/// <summary>
/// Engine-free checks of the paint tools and the brush: every tool in the dock is there once, with its keys' tools
/// found by name; the airbrush is wide and feathered, the glow glows, the eraser erases; the brush keeps an exact
/// colour, clamps it, and its glow core is lighter. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintToolsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var tools = new PicassoPaintTools();

		var names = new List<string> { "brush", "airbrush", "spray", "marker", "glow", "fill", "eraser", "pencil", "calligraphy", "crayon", "watercolour", "outline", "shape" };
		if ( tools.All.Count != names.Count ) failures.Add( "Expected " + names.Count + " tools, found " + tools.All.Count );
		foreach ( var name in names )
			if ( tools.Find( name ).Name != name ) failures.Add( "No tool called " + name );
		if ( tools.Find( "nothing" ).Name != "brush" ) failures.Add( "An unknown tool didn't fall back to the brush" );

		var airbrush = tools.Find( "airbrush" );
		if ( airbrush.SizeScale <= 1f || airbrush.Feather < 0.9f || airbrush.Flow > 0.2f ) failures.Add( "The airbrush isn't a wide, feathered mist" );
		if ( !tools.Find( "glow" ).Glows ) failures.Add( "The glow doesn't glow" );
		if ( !tools.Find( "eraser" ).Erases ) failures.Add( "The eraser doesn't erase" );
		if ( !tools.Find( "fill" ).Fills ) failures.Add( "Fill doesn't fill" );
		if ( tools.Find( "crayon" ).Grain <= tools.Find( "pencil" ).Grain ) failures.Add( "The crayon isn't grainier than the pencil" );
		if ( tools.Find( "calligraphy" ).Flat >= 1f ) failures.Add( "The calligraphy pen's nib isn't flat" );
		if ( !tools.Find( "outline" ).Outlines || !tools.Find( "shape" ).Solid ) failures.Add( "The shape tools don't draw outlines and solid shapes" );
		foreach ( var tool in tools.All )
			if ( tool.Name != "outline" && tool.Name != "shape" && (tool.Outlines || tool.Solid) ) failures.Add( tool.Name + " draws shapes" );

		var brush = new PicassoPaintBrush();
		brush.SetColour( new Color( 0.2f, 0.4f, 1.5f ) );
		var colour = brush.Colour();
		if ( MathF.Abs( colour.r - 0.2f ) > 0.001f || MathF.Abs( colour.g - 0.4f ) > 0.001f || colour.b != 1f ) failures.Add( "The brush didn't keep its exact colour, clamped" );
		var core = brush.GlowCore();
		if ( core.r <= colour.r || core.g <= colour.g ) failures.Add( "The glow's core isn't lighter than its colour" );
		var kept = brush.Colour();
		brush.Swap();
		if ( MathF.Abs( brush.Second().r - kept.r ) > 0.001f || brush.Colour().r != 0f ) failures.Add( "Swapping colours didn't swap them" );
		brush.Swap();

		brush.Tool = airbrush;
		brush.Size = 1f;
		if ( MathF.Abs( brush.Radius() - 2f ) > 0.001f ) failures.Add( "The airbrush radius isn't twice the size" );
		if ( brush.Core( 10f ) > 0.5f ) failures.Add( "The airbrush has a hard core" );
		brush.Tool = tools.Find( "marker" );
		if ( brush.Core( 10f ) < 9f ) failures.Add( "The marker lost its hard edge" );
		return failures;
	}
}
