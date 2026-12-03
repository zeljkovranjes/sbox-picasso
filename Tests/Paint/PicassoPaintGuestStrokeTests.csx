/// <summary>
/// Engine-free checks of the strokes a guest sends to the owner while painting together: a stroke as Paint records it
/// passes; a stroke with no layer, a brush Paint doesn't have, an unreadable colour, a part out of range, an opacity,
/// softness, width or finish out of range, a dab wider than the owner allows, unreadable or too many points is refused
/// with a reason. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPaintGuestStrokeTests
{
	const float MostRadius = 48f;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var tools = new PicassoPaintTools();

		var good = Sent();
		var problem = good.Problem( tools, MostRadius );
		if ( problem != "" ) failures.Add( "A stroke as Paint records it was refused: " + problem );

		var fill = Sent();
		fill.Stroke.Tool = "fill";
		fill.Stroke.Points = "";
		if ( fill.Problem( tools, MostRadius ) != "" ) failures.Add( "A fill (no points) was refused" );

		Refused( failures, tools, "no layer", s => s.Layer = "" );
		Refused( failures, tools, "no stroke", s => s.Stroke = null );
		Refused( failures, tools, "an unknown brush", s => s.Stroke.Tool = "laser" );
		Refused( failures, tools, "a colour that isn't #rrggbb", s => s.Stroke.Colour = "red" );
		Refused( failures, tools, "a colour with a letter past f", s => s.Stroke.Colour = "#ff00gg" );
		Refused( failures, tools, "part 0", s => s.Stroke.Part = 0 );
		Refused( failures, tools, "a part past the eyes", s => s.Stroke.Part = PicassoPaintParts.Count );
		Refused( failures, tools, "opacity 0", s => s.Stroke.Opacity = 0f );
		Refused( failures, tools, "opacity 2", s => s.Stroke.Opacity = 2f );
		Refused( failures, tools, "softness -1", s => s.Stroke.Softness = -1f );
		Refused( failures, tools, "width 10", s => s.Stroke.Scale = 10f );
		Refused( failures, tools, "an unknown finish", s => s.Stroke.Finish = "lava" );
		Refused( failures, tools, "a stroke with no points", s => s.Stroke.Points = "" );
		Refused( failures, tools, "a dab too wide", s => s.Stroke.Points = Points( 3, PicassoItemPaintPoints.Radius( 200f ) ) );
		Refused( failures, tools, "too many points", s => s.Stroke.Points = Points( PicassoPaintGuestStroke.MostPoints + 1, 300 ) );
		Refused( failures, tools, "unreadable points", s => s.Stroke.Points = "zz" );
		return failures;
	}

	static PicassoPaintGuestStroke Sent()
	{
		var stroke = new PicassoItemPaintStroke();
		stroke.Tool = "brush";
		stroke.Colour = "#3a7bff";
		stroke.Seed = 12;
		stroke.Part = PicassoPaintParts.Chest;
		stroke.Opacity = 0.8f;
		stroke.Points = Points( 8, 300 );
		var sent = new PicassoPaintGuestStroke();
		sent.Layer = "citizen_skin01";
		sent.Stroke = stroke;
		return sent;
	}

	static string Points( int count, int radius )
	{
		var packed = new System.Text.StringBuilder();
		for ( int i = 0; i < count; i++ ) PicassoItemPaintPoints.Add( packed, 1000 + (i % 100) * 40, 2000, radius );
		return packed.ToString();
	}

	static void Refused( List<string> failures, PicassoPaintTools tools, string what, System.Action<PicassoPaintGuestStroke> spoil )
	{
		var sent = Sent();
		spoil( sent );
		if ( sent.Problem( tools, MostRadius ) == "" ) failures.Add( "A stroke with " + what + " was kept" );
	}
}
