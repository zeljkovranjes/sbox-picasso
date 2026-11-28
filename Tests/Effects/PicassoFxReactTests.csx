/// <summary>
/// Engine-free checks of batch 4 of the effect-code additions: wearer params (the overrides' text read, cleaned, held
/// to the caps and round-tripped; each kind held to what the script declared), the signal caps (8 a frame, one step
/// deep, heard the next frame once), the outfit palette (order, near colours once, the cap, wrapping, bad numbers), the
/// distance fades and easing, and old effects unchanged (no fades, nothing occluded, every new name has a default).
/// <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxReactTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		ParamTexts( failures );
		ParamKinds( failures );
		ParamScripts( failures );
		Signals( failures );
		Palettes( failures );
		Fades( failures );
		OldEffects( failures );
		return failures;
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	// The overrides' text: cleaned, capped, set and taken out, numbers and colours written and read back
	static void ParamTexts( List<string> failures )
	{
		if ( PicassoFxParams.Clean( null ) != "" ) failures.Add( "params: null doesn't clean to nothing" );
		var text = PicassoFxParams.With( "", "Size", "3" );
		text = PicassoFxParams.With( text, "Colour", "#ff8000" );
		if ( PicassoFxParams.Clean( text ) != text ) failures.Add( $"params: a clean text cleans to something else ({text})" );
		if ( !PicassoEffectsNetLimits.ParamsFit( text ) ) failures.Add( "params: a clean text doesn't fit the network" );
		var read = new PicassoFxParams();
		read.Overrides = text;
		if ( read.ValueOf( "Size" ) != "3" || read.ValueOf( "Colour" ) != "#ff8000" ) failures.Add( $"params: read back {read.ValueOf( "Size" )} and {read.ValueOf( "Colour" )}" );
		if ( read.ValueOf( "Speed" ) != "" ) failures.Add( "params: a knob not set reads a value" );
		var again = PicassoFxParams.With( text, "Size", "" );
		if ( again.Contains( "Size" ) ) failures.Add( "params: setting \"\" didn't take the override out" );
		if ( PicassoFxParams.With( text, "Size", "4" ) != PicassoFxParams.With( PicassoFxParams.With( text, "Size", "2" ), "Size", "4" ) ) failures.Add( "params: setting a knob twice keeps the first" );

		// Names and values held to their caps; a text past the caps keeps no more than the most
		if ( PicassoFxParams.NameFits( "" ) || PicassoFxParams.NameFits( new string( 'a', PicassoFxCaps.ParamNameMostLength + 1 ) ) ) failures.Add( "params: an empty or long name fits" );
		if ( PicassoFxParams.NameFits( "a=b" ) || PicassoFxParams.NameFits( "a;b" ) ) failures.Add( "params: a name with = or ; fits" );
		if ( !PicassoFxParams.NameFits( "Glow size" ) ) failures.Add( "params: a name with a space doesn't fit" );
		if ( PicassoFxParams.ValueFits( "a;b" ) || PicassoFxParams.ValueFits( new string( 'x', PicassoFxCaps.ParamValueMostLength + 1 ) ) ) failures.Add( "params: a value with ; or too long fits" );
		var many = "";
		for ( int i = 0; i < PicassoFxCaps.ParamsPerEffect + 4; i++ ) many = many + (many == "" ? "" : ";") + "k" + i + "=" + i;
		var kept = new PicassoFxParams();
		kept.Overrides = many;
		if ( kept.ValueOf( "k" + PicassoFxCaps.ParamsPerEffect ) != "" ) failures.Add( $"params: more than {PicassoFxCaps.ParamsPerEffect} overrides kept" );
		if ( kept.ValueOf( "k0" ) != "0" ) failures.Add( "params: the first override lost while capping" );
		if ( kept.Overrides.Length > PicassoFxCaps.ParamsMostText ) failures.Add( "params: overrides past their most characters" );
		if ( PicassoEffectsNetLimits.ParamsFit( many + ";" + new string( 'z', PicassoFxCaps.ParamsMostText ) ) ) failures.Add( "params: an oversized text fits the network" );
		if ( PicassoEffectsNetLimits.ParamsFit( "Size=1;;=2" ) ) failures.Add( "params: an unclean text fits the network" );

		// Numbers and colours round trip
		foreach ( var n in new[] { 0f, 2.5f, -1.25f, 1000f, 0.001f } )
		{
			var back = PicassoFxParams.ReadNumber( PicassoFxParams.WriteNumber( n ) );
			if ( !Near( back, n, 0.0005f ) ) failures.Add( $"params: {n} wrote and read back as {back}" );
		}
		if ( float.IsFinite( PicassoFxParams.ReadNumber( "abc" ) ) ) failures.Add( "params: a word read as a number" );
		var colour = new PicassoFxParam();
		colour.Kind = PicassoFxParam.KindColour;
		if ( !PicassoFxParams.ReadColour( PicassoFxParams.WriteColour( 1f, 0.5f, 0f, 0.25f ), colour ) ) failures.Add( "params: a written colour doesn't read" );
		else if ( !Near( colour.X, 1f, 0.01f ) || !Near( colour.Y, 0.5f, 0.01f ) || !Near( colour.Z, 0f, 0.01f ) || !Near( colour.W, 0.25f, 0.01f ) ) failures.Add( "params: a colour didn't round trip" );
		if ( PicassoFxParams.ReadColour( "#12", colour ) || PicassoFxParams.ReadColour( "red", colour ) ) failures.Add( "params: a broken colour read" );
	}

	// Each kind takes only what it declares: numbers clamped to their range, toggles 0 or 1, a choice one of its words
	static void ParamKinds( List<string> failures )
	{
		var number = new PicassoFxParam();
		number.Kind = PicassoFxParam.KindNumber;
		number.DefaultX = 2f;
		number.Least = 0.5f;
		number.Most = 4f;
		number.Reset();
		if ( !number.Take( "9" ) || number.X != 4f || !number.Overridden ) failures.Add( $"params: 9 over a 0.5 to 4 range gives {number.X}" );
		if ( !number.Take( "-3" ) || number.X != 0.5f ) failures.Add( $"params: -3 under a 0.5 to 4 range gives {number.X}" );
		if ( number.Take( "NaN" ) || number.X != 2f || number.Overridden ) failures.Add( "params: NaN taken, or the default not kept" );
		if ( number.Take( "" ) || number.X != 2f ) failures.Add( "params: no override didn't give the default" );

		var toggle = new PicassoFxParam();
		toggle.Kind = PicassoFxParam.KindBool;
		toggle.DefaultX = 1f;
		toggle.Reset();
		if ( toggle.Take( "yes" ) || toggle.X != 1f ) failures.Add( "params: a toggle took a word" );
		if ( !toggle.Take( "0" ) || toggle.X != 0f ) failures.Add( "params: a toggle didn't take 0" );

		var choice = new PicassoFxParam();
		choice.Kind = PicassoFxParam.KindChoice;
		choice.Choices = new List<string> { "Ring", "Ball" };
		choice.Reset();
		if ( choice.Take( "Cube" ) || choice.X != 0f ) failures.Add( "params: a choice took a word it doesn't have" );
		if ( !choice.Take( "Ball" ) || choice.X != 1f ) failures.Add( "params: a choice didn't take one of its words" );
		if ( choice.Text() != "Ball" ) failures.Add( $"params: a choice writes {choice.Text()}" );

		var colour = new PicassoFxParam();
		colour.Kind = PicassoFxParam.KindColour;
		colour.Reset();
		if ( colour.Take( "#zzzzzz" ) || colour.Overridden ) failures.Add( "params: a colour took a broken text" );
	}

	// Scripts declare knobs and read the wearer's picks, held to the range; old scripts read their defaults
	static void ParamScripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var size = Param( \"Size\", 2, 0.5, 4 );\nvar tint = Param( \"Colour\", Color.Cyan );\nvar on = Param( \"Glow\", true );\nvar shape = Param( \"Shape\", \"Ring\", \"Ring\", \"Ball\" );\nvar g = Sprite();\ng.Size = size;\ng.Color = tint;\ng.Off = !on;\nif ( shape == \"Ball\" ) g.Speed = 77;\n";
		var plain = Machine( failures, library, source, "", "params defaults" );
		if ( plain is not null )
		{
			var l = plain.Effect.Layers[0];
			if ( !Near( l.Size, 2f, 0.001f ) || l.Off || l.Speed == 77f ) failures.Add( "params: the defaults didn't reach the script" );
			if ( plain.Extras.Reacts.Params.Declared.Count != 4 ) failures.Add( $"params: {plain.Extras.Reacts.Params.Declared.Count} knobs declared, not 4" );
		}
		var picked = Machine( failures, library, source, "Size=9;Colour=#ff0000;Glow=0;Shape=Ball", "params picked" );
		if ( picked is not null )
		{
			var l = picked.Effect.Layers[0];
			if ( !Near( l.Size, 4f, 0.001f ) ) failures.Add( $"params: Size 9 reached the script as {l.Size}, not held to 4" );
			if ( !l.Off ) failures.Add( "params: Glow=0 didn't reach the script" );
			if ( l.Speed != 77f ) failures.Add( "params: the choice didn't reach the script" );
		}
		var wrongKind = Machine( failures, library, source, "Size=red;Glow=maybe;Shape=Cube", "params wrong kinds" );
		if ( wrongKind is not null && (!Near( wrongKind.Effect.Layers[0].Size, 2f, 0.001f ) || wrongKind.Effect.Layers[0].Off) ) failures.Add( "params: overrides of the wrong kind weren't ignored" );
		Faults( failures, library, "var x = Param( \"\", 2 );\n", "a param without a name" );
		Faults( failures, library, "var x = Param( \"Size\", 2, 5, 1 );\nvar y = Param( \"Size\", true );\n", "one name declared two ways" );
	}

	// 8 a frame for the wearer, heard the next frame once each, a handler's own signal one step deep and no more
	static void Signals( List<string> failures )
	{
		var s = new PicassoFxSignals();
		var a = s.Join();
		var b = s.Join();
		if ( a == b ) failures.Add( "signals: two effects joined with the same id" );
		s.Begin( 1 );
		for ( int i = 0; i < PicassoFxCaps.SignalsPerFrame; i++ )
			if ( !s.Send( "s" + i, a, 0 ) ) failures.Add( $"signals: signal {i} of the frame refused" );
		if ( s.Send( "over", a, 0 ) ) failures.Add( $"signals: more than {PicassoFxCaps.SignalsPerFrame} a frame sent" );
		if ( s.HeardCount != 0 ) failures.Add( "signals: heard in the frame they were sent" );
		s.Begin( 1 );
		if ( s.HeardCount != 0 ) failures.Add( "signals: a second Begin in the same frame turned them over" );
		s.Begin( 2 );
		if ( s.HeardCount != PicassoFxCaps.SignalsPerFrame || s.HeardName( 0 ) != "s0" || s.HeardFrom( 0 ) != a ) failures.Add( "signals: last frame's weren't heard, in order, from their sender" );
		if ( s.SentCount != 0 ) failures.Add( "signals: the new frame starts with signals sent" );
		// A handler answering one heard at depth 0 sends at 1; one heard at 1 can't send again
		if ( !s.Send( "answer", b, 1 ) ) failures.Add( "signals: a handler's signal, one step deep, refused" );
		if ( s.Send( "echo", b, PicassoFxCaps.SignalMostDepth + 1 ) ) failures.Add( "signals: a signal deeper than allowed sent" );
		s.Begin( 3 );
		if ( s.HeardCount != 1 || s.HeardDepth( 0 ) != 1 ) failures.Add( "signals: the one-deep answer wasn't heard once, at depth 1" );
		s.Begin( 4 );
		if ( s.HeardCount != 0 ) failures.Add( "signals: a signal was heard twice" );
		if ( s.Send( "", a, 0 ) ) failures.Add( "signals: an empty name sent" );
		s.Send( new string( 'n', 500 ), a, 0 );
		s.Begin( 5 );
		if ( s.HeardCount != 1 || s.HeardName( 0 ).Length > PicassoFxCaps.SignalNameMostLength ) failures.Add( "signals: a long name not cut to its most" );
	}

	// The outfit's colours in order, each once, at most 8, wrapping, bad numbers held
	static void Palettes( List<string> failures )
	{
		var p = new PicassoFxPalette();
		if ( p.Count != 0 || p.R( 3 ) != 0f ) failures.Add( "palette: an empty palette reads something" );
		p.Add( 1f, 0f, 0f );
		p.Add( 0f, 1f, 0f );
		if ( p.Add( 0.99f, 0.02f, 0.01f ) ) failures.Add( "palette: a colour near one kept was added" );
		if ( !p.Add( 0f, 0f, 1f ) ) failures.Add( "palette: a new colour refused" );
		if ( p.Count != 3 || p.R( 0 ) != 1f || p.G( 1 ) != 1f || p.B( 2 ) != 1f ) failures.Add( "palette: not kept in the order added" );
		if ( p.R( 3 ) != p.R( 0 ) || p.B( -1 ) != p.B( 2 ) ) failures.Add( "palette: past the end doesn't wrap round" );
		// (0, 1, 0.5) once cleaned: not the green kept already
		p.Add( float.NaN, 2f, 0.5f );
		if ( p.Count != 4 || p.R( 3 ) != 0f || p.G( 3 ) != 1f || p.B( 3 ) != 0.5f ) failures.Add( "palette: bad channels not held to 0 to 1" );
		for ( int i = 0; i < 20; i++ ) p.Add( i / 20f, 0.5f, 1f - i / 20f );
		if ( p.Count != PicassoFxCaps.PaletteMost ) failures.Add( $"palette: {p.Count} colours kept, not {PicassoFxCaps.PaletteMost}" );
		var copy = new PicassoFxPalette();
		copy.CopyFrom( p );
		if ( copy.Count != p.Count || copy.G( 5 ) != p.G( 5 ) ) failures.Add( "palette: a copy differs" );
		p.Clear();
		if ( p.Count != 0 ) failures.Add( "palette: Clear kept colours" );
	}

	// Smooth fades with their ends where the docs say; easing moves the right way and never overshoots
	static void Fades( List<string> failures )
	{
		if ( PicassoFxFade.Near( 0f, 0f ) != 1f || PicassoFxFade.Far( 99999f, 0f ) != 1f ) failures.Add( "fade: 0 fades something" );
		if ( PicassoFxFade.Near( 10f, 40f ) != 0f || PicassoFxFade.Near( 40f, 40f ) != 1f || PicassoFxFade.Near( 400f, 40f ) != 1f ) failures.Add( "fade: near's ends aren't half of it and it" );
		if ( PicassoFxFade.Far( 600f, 600f ) != 1f || PicassoFxFade.Far( 750f, 600f ) != 0f ) failures.Add( "fade: far's ends aren't it and a quarter more" );
		var last = -1f;
		for ( float d = 0f; d <= 60f; d += 1f )
		{
			var v = PicassoFxFade.Near( d, 40f );
			if ( v < last ) failures.Add( "fade: near isn't rising with distance" );
			last = v;
		}
		last = 2f;
		for ( float d = 550f; d <= 800f; d += 5f )
		{
			var v = PicassoFxFade.Far( d, 600f );
			if ( v > last ) failures.Add( "fade: far isn't falling with distance" );
			last = v;
		}
		if ( !Near( PicassoFxFade.ByDistance( 30f, 40f, 600f ), PicassoFxFade.Near( 30f, 40f ), 0.0001f ) ) failures.Add( "fade: both together aren't near times far" );
		var e = PicassoFxFade.Ease( 0f, 1f, 0.05f, 0.2f );
		if ( !(e > 0f && e < 1f) ) failures.Add( $"fade: easing a frame went to {e}" );
		if ( PicassoFxFade.Ease( 0f, 1f, 100f, 0.2f ) > 1f ) failures.Add( "fade: easing overshot" );
		if ( PicassoFxFade.Ease( float.NaN, 0.5f, 0.1f, 0.2f ) != 0.5f ) failures.Add( "fade: a NaN start didn't take the target" );
		if ( PicassoFxFade.Ease( 0.3f, 1f, 0f, 0.2f ) != 0.3f ) failures.Add( "fade: no time moved it" );
	}

	// An old script: no fades, nothing occluded, seen whole, no velocity inherited; the new names set and clamp
	static void OldEffects( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var old = Machine( failures, library, "var s = Sprite();\ns.Amount = 10;\nvar d = Draw( Shapes.Circle );\n", "", "old effect" );
		if ( old is not null )
		{
			foreach ( var l in old.Effect.Layers )
			{
				var x = l.Extras;
				if ( x.Fades || x.Occlude || x.Seen != 1f || x.InheritVelocity != 0f ) failures.Add( "old effects: a layer fades, occludes or inherits without being asked" );
				if ( x.Shows( 5f ) != 1f || x.Shows( 99999f ) != 1f ) failures.Add( "old effects: a layer shows less than whole" );
			}
			if ( old.Extras.Reacts.Params.Declared.Count != 0 ) failures.Add( "old effects: knobs declared without Param" );
		}
		var set = Machine( failures, library, "var s = Sprite();\ns.FadeNear = -5;\ns.FadeFar = 600;\ns.Occlude = true;\ns.InheritVelocity = 7;\n", "", "new names" );
		if ( set is not null )
		{
			var x = set.Effect.Layers[0].Extras;
			if ( x.FadeNear != 0f || x.FadeFar != 600f || !x.Occlude || x.InheritVelocity != 1f ) failures.Add( $"new names: read {x.FadeNear}, {x.FadeFar}, {x.Occlude}, {x.InheritVelocity}" );
		}
	}

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood && new PicassoFxMachine( library, program, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( $"{what}: built, but should have faulted" );
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxLibrary library, string source, string overrides, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		m.Extras.Reacts.Params.Overrides = overrides;
		if ( !m.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults at line {m.FaultLine}: {m.Fault}" );
			return null;
		}
		return m;
	}
}
