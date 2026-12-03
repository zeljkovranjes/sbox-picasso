/// <summary>
/// Engine-free checks of the player's look: every preset builds, is told apart from the others and is found by its
/// own name; values are clamped to their sliders' ranges (and NaN ignored); a repaired save loses an unknown style;
/// slider defaults are the neutral look. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoPostFxLookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Presets( failures );
		Clamping( failures );
		Repairing( failures );
		Defaults( failures );
		Names( failures );
		return failures;
	}

	static void Presets( List<string> failures )
	{
		foreach ( var name in PicassoPostFxPresets.Names() )
		{
			var look = PicassoPostFxPresets.Make( name );
			if ( look is null )
			{
				failures.Add( "preset " + name + " doesn't build" );
				continue;
			}
			var matched = PicassoPostFxPresets.NameOf( look );
			if ( matched != name ) failures.Add( "preset " + name + " reads back as '" + matched + "'" );
			if ( PicassoPostFxPresets.Find( name.ToUpperInvariant() ) != name ) failures.Add( "preset " + name + " isn't found by its name" );
			if ( PicassoPostFxPresets.Summary( name ) == "" ) failures.Add( "preset " + name + " has no summary" );
			var neutral = name == PicassoPostFxPresets.Natural;
			if ( look.IsNeutral != neutral ) failures.Add( "preset " + name + " neutral " + look.IsNeutral );
		}

		if ( !PicassoPostFxPresets.Make( "Noir" ).HasStyle ) failures.Add( "Noir has no style" );
		if ( PicassoPostFxPresets.Make( "Vivid" ).HasStyle ) failures.Add( "Vivid has a style" );
		if ( PicassoPostFxPresets.Make( "No such look" ) is not null ) failures.Add( "an unknown preset built a look" );

		// Editing a made preset never changes the next one made
		var edited = PicassoPostFxPresets.Make( "Vivid" );
		edited.Vibrance = -1f;
		if ( PicassoPostFxPresets.Make( "Vivid" ).Vibrance < 0f ) failures.Add( "editing a preset's look changed the preset" );
		if ( PicassoPostFxPresets.NameOf( edited ) != "" ) failures.Add( "an edited preset still matches a preset" );
	}

	static void Clamping( List<string> failures )
	{
		var look = new PicassoPostFxLook();
		look.Set( "Exposure", 9f );
		Expect( failures, "exposure clamped", look.Exposure, 2f );
		look.Set( "Vignette", -3f );
		Expect( failures, "vignette clamped", look.Vignette, 0f );
		look.Set( "Contrast", 0.4f );
		look.Set( "Contrast", float.NaN );
		Expect( failures, "NaN ignored", look.Contrast, 0.4f );
		look.Set( "Nonsense", 1f );
		Expect( failures, "unknown key read", look.Get( "Nonsense" ), 0f );
		foreach ( var slider in PicassoPostFxLook.Sliders() )
		{
			look.Set( slider.Key, 1000f );
			Expect( failures, slider.Key + " max", look.Get( slider.Key ), slider.Max );
			look.Set( slider.Key, -1000f );
			Expect( failures, slider.Key + " min", look.Get( slider.Key ), slider.Min );
		}
	}

	static void Repairing( List<string> failures )
	{
		var prefs = new PicassoPostFxPrefs();
		prefs.Look = null;
		prefs.Repair();
		if ( prefs.Look is null || !prefs.Look.IsNeutral ) failures.Add( "a missing look isn't repaired to a neutral one" );
		if ( prefs.Preset != PicassoPostFxPresets.Natural ) failures.Add( "a neutral look reads as preset '" + prefs.Preset + "'" );

		prefs.Look.Style = 99;
		prefs.Look.Grain = 7f;
		prefs.Preset = "Gone";
		prefs.Repair();
		if ( prefs.Look.Style != PicassoPostFxStyles.None ) failures.Add( "an unknown style survived repair" );
		Expect( failures, "grain repaired", prefs.Look.Grain, 1f );
		if ( prefs.Preset != "" ) failures.Add( "a custom look kept preset '" + prefs.Preset + "'" );

		// A style picked at no amount draws nothing
		var look = new PicassoPostFxLook();
		look.Style = PicassoPostFxStyles.Toon;
		look.StyleAmount = 0f;
		if ( !look.IsNeutral ) failures.Add( "a style at amount 0 isn't neutral" );
	}

	static void Defaults( List<string> failures )
	{
		var rest = new PicassoPostFxLook();
		foreach ( var slider in PicassoPostFxLook.Sliders() )
		{
			Expect( failures, slider.Key + " default", rest.Get( slider.Key ), slider.DefaultValue );
			if ( slider.DefaultValue < slider.Min || slider.DefaultValue > slider.Max ) failures.Add( slider.Key + " default out of range" );
		}
		foreach ( var slider in PicassoPostFxLook.StyleSliders( PicassoPostFxStyles.OilPaint ) )
			Expect( failures, slider.Key + " default", rest.Get( slider.Key ), slider.DefaultValue );
		var basic = 0;
		foreach ( var slider in PicassoPostFxLook.Sliders() ) if ( !slider.Advanced ) basic++;
		if ( basic > 6 ) failures.Add( basic + " sliders outside Advanced (6 at most)" );
	}

	static void Names( List<string> failures )
	{
		for ( int i = 0; i < PicassoPostFxStyles.Count; i++ )
		{
			if ( PicassoPostFxStyles.Find( PicassoPostFxStyles.Name( i ) ) != i ) failures.Add( "style " + i + " isn't found by its name" );
		}
		if ( PicassoPostFxStyles.Find( "crt" ) != PicassoPostFxStyles.RetroTv ) failures.Add( "crt isn't Retro TV" );
		if ( PicassoPostFxStyles.Find( "" ) != -1 ) failures.Add( "an empty style name found a style" );
		if ( PicassoPostFxPresets.Find( "off" ) != PicassoPostFxPresets.Natural ) failures.Add( "off isn't Natural" );
	}

	static void Expect( List<string> failures, string what, float got, float want )
	{
		if ( Math.Abs( got - want ) > 0.0001f ) failures.Add( what + ": " + got + ", expected " + want );
	}
}
