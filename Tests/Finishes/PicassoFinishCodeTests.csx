/// <summary>
/// Engine-free checks of finishes with effects: every preset reads without mistakes, is active, round-trips through
/// its code and is recognised again; values are clamped and unknown words refused; <see cref="PicassoFinishCode.Safe"/>
/// keeps only known names and numbers (paths, scripts and long text dropped); a finish with no effects writes no
/// effect lines (old finishes keep their code). <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFinishCodeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Presets( failures );
		RoundTrip( failures );
		Clamping( failures );
		Refusals( failures );
		Plain( failures );
		return failures;
	}

	static void Presets( List<string> failures )
	{
		var seen = new List<string>();
		foreach ( var name in PicassoFinishPresets.Names() )
		{
			if ( seen.Contains( name ) ) failures.Add( "preset " + name + " twice" );
			seen.Add( name );
			var reader = new PicassoItemFinishSource();
			var finish = new PicassoItemFinish();
			reader.Read( finish, PicassoFinishPresets.Code( name ) );
			if ( reader.Errors.Count > 0 )
			{
				failures.Add( "preset " + name + ": " + reader.Errors[0] );
				continue;
			}
			if ( !finish.Extras.Active ) failures.Add( "preset " + name + " has no effect" );
			if ( PicassoFinishPresets.Summary( name ) == "" ) failures.Add( "preset " + name + " has no summary" );
			var matched = PicassoFinishPresets.NameOf( finish );
			if ( matched != name ) failures.Add( "preset " + name + " reads back as '" + matched + "'" );
		}
		if ( PicassoFinishPresets.Make( "Nothing like it" ) is not null ) failures.Add( "an unknown preset made a finish" );
	}

	static void RoundTrip( List<string> failures )
	{
		var finish = new PicassoItemFinish();
		finish.Base = PicassoItemFinish.Plain;
		finish.Colour = "#123456";
		finish.Metalness = 0.25f;
		finish.Roughness = 0.5f;
		finish.Extras.Iridescence = 0.75f;
		finish.Extras.Film = 0.25f;
		finish.Extras.Holographic = 0.5f;
		finish.Extras.Layer = PicassoFinishLayers.Hex;
		finish.Extras.LayerColour = "#ff8800";
		finish.Extras.LayerAmount = 0.5f;
		finish.Extras.LayerScale = 4f;
		finish.Extras.LayerMode = PicassoFinishNames.Inlay;
		finish.Extras.Motion = PicassoFinishNames.Scroll;
		finish.Extras.Speed = 2f;
		finish.Extras.Direction = 90f;
		var code = new PicassoItemFinishSource().Write( finish );
		var back = PicassoFinishCode.Parse( code );
		if ( back is null )
		{
			failures.Add( "a written finish doesn't read back:\n" + code );
			return;
		}
		if ( back.Key() != finish.Key() ) failures.Add( "round trip changed the finish: " + finish.Key() + " became " + back.Key() );
		if ( PicassoFinishCode.Safe( code ) != code ) failures.Add( "Safe changed a clean finish's code" );
	}

	static void Clamping( List<string> failures )
	{
		var finish = PicassoFinishCode.Parse( "Finish.Iridescence = 7;\nFinish.LayerScale = 900;\nFinish.Layer = \"dots\";\nFinish.Speed = -3;\nFinish.Direction = 450;\n" );
		if ( finish is null )
		{
			failures.Add( "big numbers were refused instead of clamped" );
			return;
		}
		Expect( failures, "iridescence", finish.Extras.Iridescence, 1f );
		Expect( failures, "scale", finish.Extras.LayerScale, PicassoFinishExtras.MaxScale );
		Expect( failures, "speed", finish.Extras.Speed, 0f );
		Expect( failures, "direction", finish.Extras.Direction, 90f );
		if ( finish.Extras.Layer != PicassoFinishLayers.Dots ) failures.Add( "a lower-case layer name wasn't found" );
	}

	static void Refusals( List<string> failures )
	{
		if ( PicassoFinishCode.Parse( "Finish.Layer = \"materials/dev/reflectivity_30.vmat\";" ) is not null ) failures.Add( "a path was taken as a layer" );
		if ( PicassoFinishCode.Parse( "Finish.Motion = \"Explode\";" ) is not null ) failures.Add( "an unknown motion was taken" );
		if ( PicassoFinishCode.Parse( "Finish.LayerMode = 3;" ) is not null ) failures.Add( "a number was taken as a layer mode" );
		if ( PicassoFinishCode.Safe( "Effect.Name = \"x\";" ) != "" ) failures.Add( "Safe kept effect code" );
		if ( PicassoFinishCode.Safe( "Finish.Glow = 1;".PadRight( PicassoFinishCode.MaxLength + 10 ) ) != "" ) failures.Add( "Safe kept code over the length cap" );
		if ( PicassoFinishCode.Safe( "" ) != "" ) failures.Add( "Safe made a finish out of nothing" );
		if ( PicassoFinishLayers.Find( "Nope" ) != -1 ) failures.Add( "an unknown layer name was found" );
	}

	static void Plain( List<string> failures )
	{
		var finish = new PicassoItemFinish();
		finish.Base = PicassoItemFinish.Shiny;
		finish.Colour = "#ff0000";
		var code = new PicassoItemFinishSource().Write( finish );
		if ( code.Contains( "Iridescence" ) || code.Contains( "Layer" ) || code.Contains( "Motion" ) ) failures.Add( "a finish without effects wrote effect lines" );
		if ( finish.Extras.Active ) failures.Add( "a new finish counts as having effects" );
		if ( finish.Extras.Key() != "" ) failures.Add( "a finish without effects has an effects key" );

		// A layer at amount 0 and still is no effect
		finish.Extras.Layer = PicassoFinishLayers.Carbon;
		finish.Extras.LayerAmount = 0f;
		if ( finish.Extras.Active ) failures.Add( "a layer at amount 0 counts as an effect" );
	}

	static void Expect( List<string> failures, string what, float got, float want )
	{
		if ( Math.Abs( got - want ) > 0.0001f ) failures.Add( what + ": " + got + ", expected " + want );
	}
}
