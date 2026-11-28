/// <summary>
/// Engine-free checks of batch 5 of the effect-code additions: names matched to weapon parts and worn cosmetics, gear
/// anchors given slots (the same name once, the caps, the muzzle and head past them) and found through the run's
/// anchors, what a shot hit (from its event, or one look at the world for a shot heard from its player), blends of two
/// saved effects (numbers between, colours mixed, the rest switching at half, unpartnered layers fading, only the
/// amount changing later, every refusal said and nothing faulting), the scripts a blend carries to other players, the
/// completion of Weapon.Part and Wear.Anchor texts, and old effects unchanged. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxGearTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Matching( failures );
		AnchorSlots( failures );
		AnchorPlaces( failures );
		Shots( failures );
		BlendTexts( failures );
		Blends( failures );
		BlendRefusals( failures );
		Completion( failures );
		OldEffects( failures );
		return failures;
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	static bool Said( PicassoFxMachine m, string words )
	{
		foreach ( var line in m.Printed ) if ( line.Contains( words ) ) return true;
		return false;
	}

	// Names as the Weapons page and the Dresser give them, case and spaces aside
	static void Matching( List<string> failures )
	{
		if ( PicassoFxGearMatch.Clean( "  Front_Top  " ) != "front top" ) failures.Add( $"match: cleaned to \"{PicassoFxGearMatch.Clean( "  Front_Top  " )}\"" );
		if ( PicassoFxGearMatch.Clean( new string( 'a', 100 ) ).Length != PicassoFxCaps.GearNameMostLength ) failures.Add( "match: a long name not cut to its most" );
		var parts = new List<string> { "Body", "Magazine", "Gasblock high", "Gasblock low", "Front 2", "Front" };
		if ( PicassoFxGearMatch.Part( "magazine", parts ) != 1 ) failures.Add( "match: a part's name in other case not found" );
		if ( PicassoFxGearMatch.Part( "Gasblock", parts ) != 2 ) failures.Add( "match: a name's start didn't find the first part starting with it" );
		if ( PicassoFxGearMatch.Part( "Front", parts ) != 5 ) failures.Add( "match: the same name didn't win over one starting with it" );
		if ( PicassoFxGearMatch.Part( "Scope", parts ) != -1 || PicassoFxGearMatch.Part( "", parts ) != -1 || PicassoFxGearMatch.Part( "Body", null ) != -1 ) failures.Add( "match: a missing part found" );

		var beanie = "models/citizen_clothes/hat/beanie/beanie_red.clothing";
		if ( PicassoFxGearMatch.Cosmetic( "Beanie Red", beanie, "Beanie Red", "Head" ) != 4 ) failures.Add( "match: a title isn't the best match" );
		if ( PicassoFxGearMatch.Cosmetic( "beanie red", beanie, "", "Head" ) != 3 ) failures.Add( "match: the file isn't matched" );
		if ( PicassoFxGearMatch.Cosmetic( "beanie", beanie, "Beanie Red", "Head" ) != 2 || PicassoFxGearMatch.Cosmetic( "hat", beanie, "Beanie Red", "Head" ) != 2 ) failures.Add( "match: a folder isn't matched" );
		if ( PicassoFxGearMatch.Cosmetic( "head", beanie, "Beanie Red", "Head" ) != 1 ) failures.Add( "match: the shelf isn't matched" );
		if ( PicassoFxGearMatch.Cosmetic( "shoes", beanie, "Beanie Red", "Head" ) != 0 || PicassoFxGearMatch.Cosmetic( "", beanie, "", "" ) != 0 ) failures.Add( "match: a beanie matched shoes or nothing" );
		if ( PicassoFxGearMatch.Cosmetic( "baseball cap", "models/citizen_clothes/hat/baseball_cap/baseball_cap.clothing", null, null ) != 3 ) failures.Add( "match: a file with _ didn't match its spaced name" );
	}

	// Each name one slot, joint values in their ranges, the caps said, the muzzle and head past them
	static void AnchorSlots( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var a = Sprite();\na.Joint = Weapon.Part( \"Front\" );\nvar b = Sprite();\nb.Joint = Weapon.Part( \" front \" );\nvar c = Sprite();\nc.Joint = Wear.Anchor( \"beanie\" );\nvar d = Sprite();\nd.Joint = Wear.Anchor( 0 );\nvar e = Sprite();\ne.Joint = Wear.Anchor( \"BEANIE\" );\nvar f = Sprite();\nf.Joint = Wear.Anchor( 0.7 );\n";
		var m = Machine( failures, library, source, null, "gear anchors" );
		if ( m is not null )
		{
			var l = m.Effect.Layers;
			var g = m.Extras.Gears;
			if ( l[0].JointId != PicassoFxGearCalls.FirstPart || l[1].JointId != l[0].JointId ) failures.Add( $"anchors: one part's name gave joints {l[0].JointId} and {l[1].JointId}" );
			if ( g.PartCount != 1 || g.PartNames[0] != "front" ) failures.Add( "anchors: the part's slot not kept by its cleaned name" );
			if ( l[2].JointId != PicassoFxGearCalls.FirstWorn || l[4].JointId != l[2].JointId ) failures.Add( "anchors: one cosmetic's name gave two slots" );
			if ( l[3].JointId != PicassoFxGearCalls.FirstWorn + 1 || l[5].JointId != l[3].JointId ) failures.Add( "anchors: an index didn't get one slot (0.7 is the first)" );
			if ( g.WornCount != 2 || g.WornNames[1] is not null || g.WornIndex[1] != 0 ) failures.Add( "anchors: the index slot isn't kept as an index" );
			if ( !PicassoFxAnchors.Is( l[0].JointId ) || !PicassoFxAnchors.Is( l[2].JointId ) ) failures.Add( "anchors: gear joints aren't anchor values" );
		}

		var many = "var s = Sprite();\n";
		for ( int i = 0; i <= PicassoFxCaps.GearPartsPerEffect; i++ ) many += $"s.Joint = Weapon.Part( \"p{i}\" );\n";
		for ( int i = 0; i <= PicassoFxCaps.GearWornPerEffect; i++ ) many += $"var w{i} = Wear.Anchor( \"c{i}\" );\n";
		var full = Machine( failures, library, many, null, "gear caps" );
		if ( full is not null )
		{
			if ( full.Effect.Layers[0].JointId != PicassoFxJoints.Muzzle || !Said( full, "weapon parts at most" ) ) failures.Add( "anchors: a ninth part wasn't put at the muzzle and said" );
			if ( full.Extras.Gears.PartCount != PicassoFxCaps.GearPartsPerEffect || full.Extras.Gears.WornCount != PicassoFxCaps.GearWornPerEffect ) failures.Add( "anchors: more slots than the caps" );
			var last = full.Program.GlobalOf( "w" + PicassoFxCaps.GearWornPerEffect );
			if ( last < 0 || (int)full.X[last] != PicassoFxJoints.Head || !Said( full, "cosmetic anchors at most" ) ) failures.Add( "anchors: a ninth cosmetic wasn't put at the head and said" );
		}

		var counted = Machine( failures, library, "var n = Wear.Count();\nvar s = Sprite();\nvoid OnUpdate( float dt )\n{\n\tn = Wear.Count();\n}\n", null, "wear count" );
		if ( counted is not null )
		{
			counted.Extras.Gears.Worn = 3;
			counted.ArgumentNumber( 0, 0.016 );
			counted.Call( counted.FunctionOf( "OnUpdate" ), 1, 10000 );
			var n = counted.Program.GlobalOf( "n" );
			if ( counted.X[n] != 3 ) failures.Add( $"anchors: Wear.Count() read {counted.X[n]}, not 3" );
		}

		Faults( failures, library, "var a = Wear.Anchor( -1 );\n", "a negative place in what is worn" );
		Faults( failures, library, "var a = Wear.Anchor( \"  \" );\n", "an empty cosmetic name" );
		Faults( failures, library, "var a = Weapon.Part( \"\" );\n", "an empty part name" );
		Faults( failures, library, "var s = Sprite();\nvar a = s.Part( \"Front\" );\n", "a part of a layer" );
		Faults( failures, library, "var b = Sprite().Blend( \"a\", \"b\", 1 );\n", "a layer's blend" );
	}

	// Gear anchors go through the run's anchors only for their own values, after the chains
	static void AnchorPlaces( List<string> failures )
	{
		var anchors = new PicassoFxRunAnchors();
		if ( anchors.Locate( PicassoFxGearCalls.FirstPart ) ) failures.Add( "places: a part found without gear" );
		var gear = new PicassoFxGearTestAnchors();
		anchors.Gear = gear;
		if ( !anchors.Locate( PicassoFxGearCalls.FirstPart + 2 ) || anchors.At != gear.PartAt + new Vector3( 2f, 0f, 0f ) ) failures.Add( "places: a part's place not taken from the gear" );
		if ( !anchors.Locate( PicassoFxGearCalls.FirstWorn + 1 ) || anchors.At != gear.WornAt + new Vector3( 1f, 0f, 0f ) ) failures.Add( "places: a cosmetic's place not taken from the gear" );
		if ( anchors.Locate( PicassoFxAnchors.ChainTip ) ) failures.Add( "places: a chain's tip went to the gear" );
		if ( anchors.Locate( PicassoFxGearCalls.FirstWorn + PicassoFxCaps.GearWornPerEffect ) ) failures.Add( "places: a value past the cosmetics went to the gear" );
		gear.Found = false;
		if ( anchors.Locate( PicassoFxGearCalls.FirstPart ) ) failures.Add( "places: a missing part found" );
	}

	// What a shot hit: from its event; heard shots look at the world once; nothing hit is nothing
	static void Shots( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var kind = HitKind.None;\nvar normal = new Vector3( 0, 0, 0 );\nvar world = false;\nvoid OnShoot( Shot shot )\n{\n\tkind = shot.HitKind;\n\tnormal = shot.Normal;\n\tworld = shot.HitKind == HitKind.World;\n}\n";
		var m = Machine( failures, library, source, null, "shot hits" );
		if ( m is null ) return;
		var world = new PicassoFxGearTestWorld();
		world.NewFrame( 48, 16 );
		world.ForOwner( "" );
		m.Extras.World = world;

		var shot = new PicassoFxShot();
		shot.From = new Vector3( 0f, 0f, 0f );
		shot.To = new Vector3( 100f, 0f, 0f );
		shot.Hit = true;
		shot.HitKind = PicassoFxShot.HitProp;
		shot.Normal = new Vector3( -2f, 0f, 0f );
		Shoot( m, shot );
		if ( Kind( m ) != PicassoFxShot.HitProp || !Near( Normal( m ).x, -1f, 0.001f ) ) failures.Add( $"shots: a traced prop hit read kind {Kind( m )}, normal {Normal( m )}" );
		if ( world.Probes != 0 ) failures.Add( "shots: a traced shot looked at the world again" );

		shot.To = new Vector3( 200f, 0f, 0f );
		shot.HitKind = PicassoFxShot.HitWorld;
		Shoot( m, shot );
		var flag = m.Program.GlobalOf( "world" );
		if ( Kind( m ) != PicassoFxShot.HitWorld || m.X[flag] == 0 ) failures.Add( "shots: HitKind.World didn't compare equal" );

		// Heard from its player: one look at the world at its end
		shot.To = new Vector3( 300f, 0f, 0f );
		shot.HitKind = PicassoFxShot.HitNone;
		shot.Normal = Vector3.Zero;
		Shoot( m, shot );
		if ( Kind( m ) != PicassoFxShot.HitWorld || !Near( Normal( m ).z, 1f, 0.001f ) || world.Probes != 1 ) failures.Add( $"shots: a heard shot onto the floor read kind {Kind( m )}, normal {Normal( m )}, {world.Probes} looks" );
		Shoot( m, shot );
		if ( world.Probes != 1 ) failures.Add( "shots: the same shot looked at the world twice" );
		world.Floor = false;
		shot.To = new Vector3( 400f, 0f, 0f );
		Shoot( m, shot );
		if ( Kind( m ) != PicassoFxShot.HitProp || !Near( Normal( m ).x, -1f, 0.001f ) ) failures.Add( $"shots: a heard shot with no world there read kind {Kind( m )}, normal {Normal( m )}" );

		shot.Hit = false;
		shot.To = new Vector3( 500f, 0f, 0f );
		Shoot( m, shot );
		if ( Kind( m ) != PicassoFxShot.HitNone || Normal( m ) != Vector3.Zero ) failures.Add( "shots: a miss read something hit" );

		// The event carries it to the shot
		var e = new PicassoFxEvent();
		e.Normal = new Vector3( 0f, 1f, 0f );
		e.HitKind = PicassoFxShot.HitPlayer;
		var taken = new PicassoFxShot();
		taken.Take( e );
		if ( taken.HitKind != PicassoFxShot.HitPlayer || taken.Normal != e.Normal ) failures.Add( "shots: Take didn't carry the hit" );
	}

	static void Shoot( PicassoFxMachine m, PicassoFxShot shot )
	{
		m.ArgumentObject( 0, shot );
		m.Call( m.FunctionOf( "OnShoot" ), 1, 10000 );
	}

	static int Kind( PicassoFxMachine m ) => (int)m.X[m.Program.GlobalOf( "kind" )];

	static Vector3 Normal( PicassoFxMachine m )
	{
		var at = m.Program.GlobalOf( "normal" );
		return new Vector3( (float)m.X[at], (float)m.Y[at], (float)m.Z[at] );
	}

	// The names a blend carries, the carried scripts read back the same, your library's scripts found by name
	static void BlendTexts( List<string> failures )
	{
		var names = PicassoFxGearBlendText.Names( "// Effect.Blend( \"no\", \"not this\", 1 );\nvar x = Effect.Blend( name, \"b\", 0 );\nvar mood = Effect.Blend ( \"calm\" , \"rage\", 0 );\nvar y = Effect.Blend( \"other\", \"pair\", 1 );\n" );
		if ( names.Count != 2 || names[0] != "calm" || names[1] != "rage" ) failures.Add( $"blend texts: found {string.Join( "|", names )}, not the first written pair" );
		if ( PicassoFxGearBlendText.Names( "var s = Sprite();" ).Count != 0 ) failures.Add( "blend texts: names found where there is no blend" );

		var calm = "// Calm\nvar s = Sprite();\ns.Size = 2;\n\nvoid OnUpdate( float dt ) { }";
		var rage = "var s = Sprite();\r\ns.Color = Color.Red;";
		var host = "var mood = Effect.Blend( \"Calm\", \"Rage\", 0 );";
		var text = PicassoFxGearBlendText.Expand( host, "Calm", calm, "Rage", rage );
		if ( PicassoFxGearBlendText.Strip( text ) != host ) failures.Add( "blend texts: stripping doesn't give the effect's own script back" );
		var carried = PicassoFxGearBlendText.Embedded( text );
		if ( carried.Count != 2 || carried.Of( "calm" ) != calm || carried.Of( "RAGE" ) != rage.Replace( "\r", "" ) ) failures.Add( "blend texts: the carried scripts don't read back as written" );
		if ( !new PicassoFxCompiler( new PicassoFxLibrary() ).Compile( text ).IsGood ) failures.Add( "blend texts: a script carrying others doesn't compile" );
		if ( PicassoFxGearBlendText.Embedded( host ).Count != 0 ) failures.Add( "blend texts: scripts read from one carrying none" );
		if ( PicassoFxGearBlendText.Expand( text, "Calm", calm, "Rage", rage ) != text ) failures.Add( "blend texts: expanding twice carries the scripts twice" );

		var library = new PicassoEffectLibrary();
		library.Add( "Calm", calm, "c1" );
		library.Add( "Rage", rage, "r1" );
		var mine = PicassoFxGearBlendText.SourcesFor( host, library );
		if ( mine.Of( "calm" ) != calm || mine.Of( "rage" ) != rage || mine.TooLong ) failures.Add( "blend texts: your saved effects not found by name" );
		if ( PicassoFxGearBlendText.Share( host, library ) != text ) failures.Add( "blend texts: a shared blend doesn't carry its two scripts" );
		if ( PicassoFxGearBlendText.Share( text + "\n", library ).Length > PicassoFxCompiler.MaxSourceLength ) failures.Add( "blend texts: a shared blend past the most characters" );
		var lone = new PicassoEffectLibrary();
		lone.Add( "Calm", calm, "c1" );
		if ( PicassoFxGearBlendText.Share( text, lone ) != host ) failures.Add( "blend texts: a blend missing one of its effects still carries scripts" );
		if ( PicassoFxGearBlendText.SourcesFor( host, lone ).Of( "rage" ) is not null ) failures.Add( "blend texts: an effect you haven't saved found" );

		var big = new PicassoEffectLibrary();
		big.Add( "Calm", "var s = Sprite();\n// " + new string( 'x', 9000 ), "c2" );
		big.Add( "Rage", "var s = Sprite();\n// " + new string( 'y', 9000 ), "r2" );
		var long2 = PicassoFxGearBlendText.SourcesFor( host, big );
		if ( !long2.TooLong || long2.Length <= PicassoFxCompiler.MaxSourceLength ) failures.Add( "blend texts: three scripts past the most characters not refused" );
		if ( PicassoFxGearBlendText.Share( host, big ) != host ) failures.Add( "blend texts: a blend too long to carry was carried" );
	}

	static PicassoFxGearSources Sources( string calm, string rage )
	{
		var s = new PicassoFxGearSources();
		s.Put( "Calm", calm );
		s.Put( "Rage", rage );
		return s;
	}

	const string CalmSource = "Effect.Offset = new Vector3( 0, 0, 2 );\nvar s = Sprite();\ns.Size = 2;\ns.Amount = 10;\ns.Color = new Color( 1, 0, 0 );\ns.Picture = Picture.Glow;\ns.Joint = Weapon.Part( \"Front\" );\ns.OnSpawn = p => s.Emit( 1 );\nvoid OnUpdate( float dt ) { s.Size = 40; }\n";
	const string RageSource = "var s = Sprite();\ns.Size = 6;\ns.Amount = 50;\ns.Color = new Color( 0, 0, 1 );\ns.Picture = Picture.Ember;\ns.Joint = Wear.Anchor( \"hat\" );\ns.Collide = true;\nvar l = Light();\nl.Amount = 2;\n";

	// Numbers between, colours mixed, the rest switching at half, an unpartnered layer fading in; only the amount after
	static void Blends( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var own = Sprite();\nvar mood = Effect.Blend( \"calm\", \"rage\", 0.25 );\nvoid OnUpdate( float step )\n{\n\tmood.Amount = step;\n}\nvoid OnJump()\n{\n\tEffect.Blend( \"Calm\", \"Rage\", 0.5 );\n}\n";
		var m = Machine( failures, library, source, Sources( CalmSource, RageSource ), "blend" );
		if ( m is null ) return;
		var layers = m.Effect.Layers;
		if ( layers.Count != 3 )
		{
			failures.Add( $"blend: {layers.Count} layers, not the own one and two blended" );
			return;
		}
		var s = layers[1];
		var light = layers[2];
		if ( !Near( s.Size, 3f, 0.001f ) || !Near( s.Amount, 20f, 0.001f ) ) failures.Add( $"blend: at 0.25 size {s.Size} and amount {s.Amount}, not 3 and 20" );
		if ( !Near( s.Colour.r, 0.75f, 0.001f ) || !Near( s.Colour.b, 0.25f, 0.001f ) ) failures.Add( $"blend: at 0.25 the colour is {s.Colour}" );
		if ( s.Picture != 0 || s.JointId != PicassoFxGearCalls.FirstPart ) failures.Add( $"blend: below half the first's picture and joint aren't shown ({s.Picture}, {s.JointId})" );
		if ( !Near( s.Offset.z, 1.5f, 0.001f ) ) failures.Add( $"blend: the first's effect offset didn't come along ({s.Offset})" );
		if ( s.ParticleFunction >= 0 || s.Extras.OnSpawn >= 0 ) failures.Add( "blend: a function of a blended script kept" );
		if ( light.Kind != PicassoFxLayer.KindLight || !Near( light.Amount, 0.5f, 0.001f ) ) failures.Add( $"blend: the second's light without a partner shows {light.Amount}, not a quarter of 2" );
		if ( m.Extras.Gears.PartCount != 1 || m.Extras.Gears.WornCount != 1 || m.Extras.Gears.WornNames[0] != "hat" ) failures.Add( "blend: the blended scripts' anchors weren't named again in the effect" );

		var blend = m.Extras.Gears.Blend;
		m.ArgumentNumber( 0, 1 );
		m.Call( m.FunctionOf( "OnUpdate" ), 1, 10000 );
		if ( !Near( s.Size, 6f, 0.001f ) || s.Picture != 1 || s.JointId != PicassoFxGearCalls.FirstWorn || !s.Extras.Collide ) failures.Add( $"blend: at 1 the second isn't shown (size {s.Size}, picture {s.Picture}, joint {s.JointId})" );
		if ( !Near( light.Amount, 2f, 0.001f ) || light.Off ) failures.Add( "blend: the second's light isn't whole at 1" );
		m.Call( m.FunctionOf( "OnJump" ), 0, 10000 );
		if ( m.Extras.Gears.Blend != blend || !Near( s.Size, 4f, 0.001f ) || layers.Count != 3 ) failures.Add( "blend: calling it again made another or didn't set the amount" );
		m.ArgumentNumber( 0, 0 );
		m.Call( m.FunctionOf( "OnUpdate" ), 1, 10000 );
		if ( !light.Off ) failures.Add( "blend: the second's light shows at 0" );
		blend.Mix( float.NaN );
		if ( blend.Amount != 0f ) failures.Add( "blend: not a number didn't read as 0" );
		blend.Mix( 7f );
		if ( blend.Amount != 1f ) failures.Add( "blend: the amount isn't held to 1" );
		if ( m.Printed.Count != 0 ) failures.Add( $"blend: a good blend said \"{m.Printed[0]}\"" );
	}

	// Each refusal said once, nothing faulting, no layers made
	static void BlendRefusals( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var blend = "var mood = Effect.Blend( \"calm\", \"rage\", 0 );\nvar again = Effect.Blend( \"one\", \"two\", 1 );\n";
		Refused( failures, library, blend, null, "No saved effect of yours called \"calm\"", "no saved effects" );
		Refused( failures, library, blend, Sources( CalmSource, "var s = Sprite(" ), "\"rage\" has a mistake", "a broken second" );
		Refused( failures, library, blend, Sources( "var i = 0;\nwhile ( true ) { i = i + 1; }\n", RageSource ), "instructions", "an endless first" );
		Refused( failures, library, blend, Sources( "var inner = Effect.Blend( \"calm\", \"rage\", 1 );\nvar s = Sprite();\n", RageSource ), "", "a blend inside a blend" );
		var crowded = "var a = Sprite();\nvar b = Sprite();\nvar c = Sprite();\nvar d = Sprite();\nvar e = Sprite();\nvar f = Sprite();\nvar g = Sprite();\n" + blend;
		Refused( failures, library, crowded, Sources( CalmSource, RageSource ), "takes 2 layers", "a full effect" );
		var tooLong = Sources( CalmSource, RageSource );
		tooLong.TooLong = true;
		tooLong.Length = 20000;
		Refused( failures, library, blend, tooLong, "20000 characters together", "too long together" );
		var other = Machine( failures, library, blend, Sources( CalmSource, RageSource ), "a second pair" );
		if ( other is not null && (!Said( other, "\"one\" and \"two\" are left out" ) || other.Effect.Layers.Count != 2) ) failures.Add( "blend: a second pair wasn't refused and said" );

		// Made after the build (the run seals it): said, nothing added
		var late = Machine( failures, library, "var s = Sprite();\nvoid OnUpdate( float dt )\n{\n\tEffect.Blend( \"calm\", \"rage\", 1 );\n}\n", Sources( CalmSource, RageSource ), "a late blend" );
		if ( late is not null )
		{
			late.Extras.Gears.Sealed = true;
			late.ArgumentNumber( 0, 0.016 );
			late.Call( late.FunctionOf( "OnUpdate" ), 1, 10000 );
			late.Call( late.FunctionOf( "OnUpdate" ), 1, 10000 );
			if ( late.Effect.Layers.Count != 1 || !Said( late, "call it at the top" ) || late.Printed.Count != 1 ) failures.Add( "blend: a blend made after the build added layers or wasn't said once" );
		}
	}

	static void Refused( List<string> failures, PicassoFxLibrary library, string source, PicassoFxGearSources sources, string said, string what )
	{
		var m = Machine( failures, library, source, sources, what );
		if ( m is null ) return;
		var own = 0;
		foreach ( var l in m.Effect.Layers ) if ( l.Kind == PicassoFxLayer.KindSprite ) own++;
		if ( said != "" && !Said( m, said ) ) failures.Add( $"blend refusals: {what} didn't say \"{said}\" ({string.Join( " | ", m.Printed )})" );
		if ( what == "a blend inside a blend" )
		{
			if ( m.Effect.Layers.Count != 2 ) failures.Add( $"blend refusals: {what} made {m.Effect.Layers.Count} layers, not the outer two" );
			return;
		}
		if ( m.Extras.Gears.Blend is null || m.Extras.Gears.Blend.LayerCount != 0 ) failures.Add( $"blend refusals: {what} made blended layers" );
	}

	// The texts inside Weapon.Part( " and Wear.Anchor( " complete from their sets
	static void Completion( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var docs = new PicassoFxDocs( library );
		var completer = new PicassoFxCompleter( library, docs );
		var part = "var s = Sprite();\ns.Joint = Weapon.Part( \"";
		if ( completer.SetAt( part, part.Length - 1 ) != "weaponparts" ) failures.Add( $"completion: Weapon.Part's text offers {completer.SetAt( part, part.Length - 1 )}" );
		var worn = "var s = Sprite();\ns.Joint = Wear.Anchor( \"";
		if ( completer.SetAt( worn, worn.Length - 1 ) != "cosmetics" ) failures.Add( $"completion: Wear.Anchor's text offers {completer.SetAt( worn, worn.Length - 1 )}" );
		if ( !docs.Values.Values( "weaponparts" ).Contains( "Magazine" ) || !docs.Values.Values( "cosmetics" ).Contains( "hat" ) ) failures.Add( "completion: the sets lack their values" );
		var decal = "Decal( \"";
		if ( completer.SetAt( decal, decal.Length - 1 ) != "decals" ) failures.Add( "completion: a library function's text no longer completes" );
		if ( docs.Find( "Effect.Blend" ) is null || docs.Find( ".HitKind" ) is null || docs.Find( "HitKind.Prop" ) is null || docs.Find( "Wear.Count" ) is null ) failures.Add( "completion: an entry is missing" );
	}

	// An old script: no gear slots, no blend, its shot members as before
	static void OldEffects( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var old = Machine( failures, library, "var s = Sprite();\ns.Joint = Joint.RightHand;\nvar d = Draw( Shapes.Circle );\nvoid OnShoot( Shot shot ) { s.EmitAt( shot.To, 4 ); }\n", null, "old effect" );
		if ( old is null ) return;
		var g = old.Extras.Gears;
		if ( g.PartCount != 0 || g.WornCount != 0 || g.Blend is not null || g.Worn != 0 ) failures.Add( "old effects: gear slots or a blend without asking" );
		if ( old.Effect.Layers.Count != 2 || old.Effect.Layers[0].JointId != PicassoFxJoints.RightHand ) failures.Add( "old effects: layers changed" );
		var anchors = new PicassoFxRunAnchors();
		if ( anchors.Gear is not null ) failures.Add( "old effects: a run's anchors have gear before any is named" );
		var e = new PicassoFxEvent();
		if ( e.HitKind != PicassoFxShot.HitNone || e.Normal != Vector3.Zero ) failures.Add( "old effects: a new event says something was hit" );
		if ( PicassoFxGearBlendText.Share( "var s = Sprite();", new PicassoEffectLibrary() ) != "var s = Sprite();" ) failures.Add( "old effects: a shared script without a blend changed" );
	}

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood && new PicassoFxMachine( library, program, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( $"{what}: built, but should have faulted" );
	}

	static PicassoFxMachine Machine( List<string> failures, PicassoFxLibrary library, string source, PicassoFxGearSources sources, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"{what}: doesn't compile: {program.Errors[0]}" );
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		m.Extras.Gears.Sources = sources;
		if ( !m.Build( 30000 ) )
		{
			failures.Add( $"{what}: faults at line {m.FaultLine}: {m.Fault}" );
			return null;
		}
		return m;
	}
}
