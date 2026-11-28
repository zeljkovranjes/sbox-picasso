/// <summary>
/// Engine-free checks of batch 2 of the effect-code additions: timers fire once each frame at most and never catch up,
/// keep their cap and cancel; sequences run in order and loop; synced random numbers are the same for the same
/// wearer, effect and call; chains move alike at 30 and 240 frames a second, keep their segments and caps, and stay
/// finite; paths loop and keep their reach; nearby players count without the wearer; 3D texts are checked locally once
/// per distinct text (1,000 plays, one check), refuse words and links, keep their rate, cache and length caps; the
/// shares hold every player and the scene to their caps; counters persist between events; trails, paths and surface
/// emitting move sprites; and every new name compiles, builds and reads back. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxLivingTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Timers( failures );
		Sequences( failures );
		SyncedRandom( failures );
		Chains( failures );
		Paths( failures );
		Crowd( failures );
		TextChecks( failures );
		Texts( failures );
		Shares( failures );
		Names( failures );
		Counters( failures );
		Sprites( failures );
		return failures;
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	static void Timers( List<string> failures )
	{
		var t = new PicassoFxTimers();
		var after = t.Start( PicassoFxTimers.KindAfter, 0f, 1f, 5 );
		var every = t.Start( PicassoFxTimers.KindEvery, 0f, 0.5f, 6 );
		if ( t.Due( 0.4f ) != 0 ) failures.Add( "timers: fired early" );
		t.Due( 0.6f );
		if ( t.FiredCount != 1 || t.Fired[0] != 6 ) failures.Add( "timers: Every didn't fire at 0.5" );
		// A long frame: each timer once, no catching up
		t.Due( 10f );
		if ( t.FiredCount != 2 ) failures.Add( $"timers: a long frame fired {t.FiredCount} times, not once each" );
		if ( t.IsRunning( after ) ) failures.Add( "timers: After still runs after firing" );
		if ( !t.IsRunning( every ) ) failures.Add( "timers: Every stopped" );
		t.Due( 10.2f );
		if ( t.FiredCount != 0 ) failures.Add( "timers: Every caught up after a long frame" );
		t.Cancel( every );
		t.Due( 20f );
		if ( t.FiredCount != 0 || t.IsRunning( every ) ) failures.Add( "timers: a cancelled timer fired" );

		var fast = t.Start( PicassoFxTimers.KindEvery, 0f, 0.0001f, 1 );
		t.Due( 0.01f );
		if ( t.FiredCount != 0 ) failures.Add( "timers: Every faster than the least interval" );
		t.Cancel( fast );
		var far = t.Start( PicassoFxTimers.KindAfter, 0f, 1e9f, 1 );
		t.Due( PicassoFxCaps.TimerMostDelay + 1f );
		if ( t.FiredCount != 1 ) failures.Add( "timers: a wait past the most wasn't held to it" );
		var nan = t.Start( PicassoFxTimers.KindAfter, 0f, float.NaN, 1 );
		if ( nan is null ) failures.Add( "timers: a NaN wait refused" );

		var capped = new PicassoFxTimers();
		for ( int i = 0; i < PicassoFxCaps.TimersPerRun; i++ ) capped.Start( PicassoFxTimers.KindAfter, 0f, 1f, i );
		if ( capped.Start( PicassoFxTimers.KindAfter, 0f, 1f, 99 ) is not null ) failures.Add( "timers: more than the cap waiting" );
		if ( capped.Pending != PicassoFxCaps.TimersPerRun ) failures.Add( "timers: pending count wrong" );
		var stale = new PicassoFxTimer();
		capped.Cancel( stale );
		if ( capped.IsRunning( stale ) ) failures.Add( "timers: a timer of none runs" );
	}

	static void Sequences( List<string> failures )
	{
		var t = new PicassoFxTimers();
		var s = new PicassoFxSequence();
		s.Then( 0.2f, 1 );
		s.Then( 0.3f, 2 );
		if ( !t.StartSequence( s, 0f ) ) failures.Add( "sequence: didn't start" );
		t.Due( 0.1f );
		if ( t.FiredCount != 0 ) failures.Add( "sequence: fired early" );
		t.Due( 0.25f );
		if ( t.FiredCount != 1 || t.Fired[0] != 1 ) failures.Add( "sequence: first step wrong" );
		t.Due( 0.4f );
		if ( t.FiredCount != 0 ) failures.Add( "sequence: second step early" );
		t.Due( 0.6f );
		if ( t.FiredCount != 1 || t.Fired[0] != 2 ) failures.Add( "sequence: second step wrong" );
		if ( t.IsRunning( s.Timer ) ) failures.Add( "sequence: still runs after its last step" );
		s.Loop = true;
		t.StartSequence( s, 1f );
		t.Due( 1.25f );
		t.Due( 1.6f );
		t.Due( 1.85f );
		if ( t.FiredCount != 1 || t.Fired[0] != 1 || !t.IsRunning( s.Timer ) ) failures.Add( "sequence: didn't loop" );
		for ( int i = 0; i < 40; i++ ) s.Then( 0f, 3 );
		if ( s.Count != PicassoFxCaps.SequenceMostSteps ) failures.Add( "sequence: more steps than the cap" );
		var empty = new PicassoFxSequence();
		if ( t.StartSequence( empty, 0f ) ) failures.Add( "sequence: an empty one started" );
	}

	static void SyncedRandom( List<string> failures )
	{
		var a = new PicassoFxSyncedRandom();
		var b = new PicassoFxSyncedRandom();
		a.Wearer = PicassoFxSyncedRandom.Hash( "player-1" );
		b.Wearer = PicassoFxSyncedRandom.Hash( "player-1" );
		a.Effect = PicassoFxSyncedRandom.Hash( "var s = Sprite();" );
		b.Effect = PicassoFxSyncedRandom.Hash( "var s = Sprite();" );
		a.ForCall( 3, 2 );
		b.ForCall( 3, 2 );
		for ( int i = 0; i < 10; i++ ) if ( a.Next() != b.Next() ) failures.Add( "random: the same call drew differently" );
		a.ForCall( 3, 2 );
		var first = a.Next();
		a.ForCall( 3, 3 );
		if ( a.Next() == first ) failures.Add( "random: the next call drew the same" );
		b.Wearer = PicassoFxSyncedRandom.Hash( "player-2" );
		b.ForCall( 3, 2 );
		if ( b.Next() == first ) failures.Add( "random: another wearer drew the same" );
		a.Seed( 7 );
		var seeded = a.Next();
		a.Seed( 7 );
		if ( a.Next() != seeded ) failures.Add( "random: Seed doesn't repeat" );
		a.Seed( double.NaN );
		for ( int i = 0; i < 1000; i++ )
		{
			var n = a.Next();
			var r = a.Range( 2f, 5f );
			if ( n < 0f || n >= 1f || r < 2f || r > 5f ) failures.Add( "random: out of range" );
		}
		if ( PicassoFxSyncedRandom.Hash( "abc" ) != PicassoFxSyncedRandom.Hash( "abc" ) || PicassoFxSyncedRandom.Hash( "abc" ) == PicassoFxSyncedRandom.Hash( "abd" ) ) failures.Add( "random: the hash isn't stable" );
	}

	static PicassoFxChain RunChain( float fps, float seconds )
	{
		var c = new PicassoFxChain();
		c.SetSegments( 8 );
		c.SetLength( 3 );
		c.SetDirection( new Vector3( -1f, 0f, -0.5f ) );
		var frames = (int)(fps * seconds);
		for ( int f = 0; f < frames; f++ )
		{
			var time = f / fps;
			// Walking forward and bobbing
			var root = new Vector3( time * 100f, 0f, 40f + MathF.Sin( time * 6f ) * 4f );
			c.Step( root, Rotation.Identity, 1f, 1f / fps );
		}
		return c;
	}

	static void Chains( List<string> failures )
	{
		var slow = RunChain( 30f, 2f );
		var fast = RunChain( 240f, 2f );
		var gap = (slow.End - fast.End).Length;
		if ( gap > 3f ) failures.Add( $"chain: 30 and 240 frames a second end {gap} inches apart" );
		for ( int i = 1; i <= fast.Segments; i++ )
		{
			var d = (fast.Point( i ) - fast.Point( i - 1 )).Length;
			if ( !Near( d, fast.Length, 0.2f ) ) failures.Add( $"chain: segment {i} is {d} long, not {fast.Length}" );
		}

		var c = new PicassoFxChain();
		c.SetSegments( 99 );
		c.SetLength( 999 );
		c.SetStiffness( float.NaN );
		if ( c.Segments != PicassoFxCaps.ChainMostSegments || c.Length != PicassoFxCaps.ChainMostSegmentLength ) failures.Add( "chain: segments or length past their caps" );
		c.Step( new Vector3( 0f, 0f, 0f ), Rotation.Identity, 1f, 100f );
		c.Step( new Vector3( float.NaN, 0f, 0f ), Rotation.Identity, 1f, 0.016f );
		c.Step( new Vector3( 5000f, 0f, 0f ), Rotation.Identity, 1f, float.PositiveInfinity );
		if ( !PicassoFxCaps.Finite( c.End ) ) failures.Add( "chain: not finite after bad steps" );
		// A teleport puts it back at rest beside the new root
		if ( (c.Point( 0 ) - new Vector3( 5000f, 0f, 0f )).Length > 1f ) failures.Add( "chain: didn't follow a teleport" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var a = Chain( Joint.Hips, 4, 2 );\nvar b = Chain( Joint.Head, 4, 2 );\nvar c = Chain( Joint.LeftHand, 4, 2 );\nvar d = Chain( Joint.RightHand, 4, 2 );\nvar glow = Sprite();\nglow.Joint = a.Tip;\na.Color = Color.Red;\na.Stiffness = 0.9;\na.Direction = Vector3.Up;\nif ( a.Segments != 4 || a.Stiffness < 0.89 ) Print( \"read\" );\n", "chains" );
		if ( m is not null )
		{
			if ( m.Printed.Count > 0 ) failures.Add( "chains: " + m.Printed[0] );
			if ( m.Extras.Chains.Count != 4 || m.Effect.Layers[0].JointId != PicassoFxAnchors.ChainTip ) failures.Add( "chains: not made or the tip isn't an anchor" );
		}
		Faults( failures, library, "var a = Chain( Joint.Hips, 4, 2 );\nvar b = Chain( Joint.Hips, 4, 2 );\nvar c = Chain( Joint.Hips, 4, 2 );\nvar d = Chain( Joint.Hips, 4, 2 );\nvar e = Chain( Joint.Hips, 4, 2 );\n", "a fifth chain" );
		Faults( failures, library, "var a = Chain( Joint.Hips, 4, 2 );\nvar b = Chain( a.Tip, 4, 2 );\n", "a chain on an anchor" );

		var anchors = new PicassoFxRunAnchors();
		anchors.Chains = m is null ? new List<PicassoFxChain>() : m.Extras.Chains;
		if ( anchors.Locate( PicassoFxAnchors.ChainTip + 7 ) ) failures.Add( "anchors: a chain that isn't there was found" );
		if ( m is not null && !anchors.Locate( PicassoFxAnchors.ChainTip ) ) failures.Add( "anchors: a chain's tip wasn't found" );
	}

	static void Paths( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var s = Sprite();\ns.Path = Shapes.Heart;\ns.PathSpeed = 9;\ns.PathOffset = -2;\nvar l = Sprite();\nl.Path = new[] { new Vector3( 0, 0, 0 ), new Vector3( 900, 0, 0 ), new Vector3( 0, 10, 0 ) };\n", "paths" );
		if ( m is null ) return;
		var heart = m.Effect.Layers[0].Extras;
		if ( heart.Path is null || !heart.Path.Loops || heart.Path.Count != PicassoFxCaps.PathMostPoints || heart.PathSpeed != 4f || heart.PathOffset != 0f ) failures.Add( "paths: a shape's path wasn't taken or held" );
		var list = m.Effect.Layers[1].Extras.Path;
		if ( list is null || list.Loops || list.Count != 3 ) failures.Add( "paths: a list's path wrong" );
		else
		{
			list.At( 0.5f );
			if ( MathF.Sqrt( list.PX * list.PX + list.PY * list.PY + list.PZ * list.PZ ) > PicassoFxCaps.PathMostReach + 0.01f ) failures.Add( "paths: a point past the reach" );
			list.At( 7f );
			if ( !Near( list.PY, 10f, 0.01f ) ) failures.Add( "paths: an open path isn't held at its end" );
		}
		heart.Path.At( 0.25f );
		var a = heart.Path.PX;
		heart.Path.At( 1.25f );
		if ( !Near( a, heart.Path.PX, 0.001f ) ) failures.Add( "paths: a loop doesn't wrap" );
		Faults( failures, library, "var s = Sprite();\ns.Path = new[] { 1, 2 };\n", "a path of numbers" );
		Faults( failures, library, "var l = Light();\nl.Path = Shapes.Heart;\n", "a light's path" );
	}

	static void Crowd( List<string> failures )
	{
		var c = new PicassoFxCrowd();
		c.Wearer = new Vector3( 0f, 0f, 0f );
		c.Add( new Vector3( 0f, 0f, 0f ) );
		c.Add( new Vector3( 100f, 0f, 0f ) );
		c.Add( new Vector3( 0f, 500f, 0f ) );
		c.Add( new Vector3( 0f, 0f, 5000f ) );
		c.Add( new Vector3( float.NaN, 0f, 0f ) );
		if ( c.Near( 200f ) != 1 ) failures.Add( "players: Near counted the wearer or missed one" );
		if ( c.Near( 1e9f ) != 2 ) failures.Add( "players: Near's radius not held to the most" );
		if ( !Near( c.Nearest, 100f, 0.01f ) || !Near( c.NearestDirection.x, 1f, 0.01f ) ) failures.Add( "players: nearest wrong" );
		var empty = new PicassoFxCrowd();
		if ( empty.Nearest != -1f || empty.NearestDirection.Length != 0f ) failures.Add( "players: nobody near isn't -1" );
		for ( int i = 0; i < 200; i++ ) empty.Add( new Vector3( i, 0f, 0f ) );
		if ( empty.Count != PicassoFxCaps.NearMostPlayers ) failures.Add( "players: more places than the cap" );
	}

	static void TextChecks( List<string> failures )
	{
		var gate = new PicassoFxTextGate( new PicassoProfanity( new PicassoProfanityWords() ), new PicassoLinks( new PicassoLinkWords() ) );
		// 1,000 plays of one text: checked once, every one shown (no network: the check is these local lists)
		for ( int i = 0; i < 1000; i++ ) if ( gate.Ask( "p1", "x3", i * 0.01f ) != PicassoFxTextGate.Shown ) failures.Add( "texts: x3 refused" );
		if ( gate.Checks != 1 ) failures.Add( $"texts: 1,000 plays checked {gate.Checks} times, not once" );
		var before = gate.Checks;
		if ( gate.Ask( "p1", "123", 20f ) != PicassoFxTextGate.Shown || gate.Ask( "p1", "-4.5", 20f ) != PicassoFxTextGate.Shown || gate.Checks != before ) failures.Add( "texts: a number was checked or refused" );
		if ( gate.Ask( "p1", "fuck", 30f ) != PicassoFxTextGate.Refused ) failures.Add( "texts: a curse word shown" );
		if ( gate.Ask( "p1", "a.com", 31f ) != PicassoFxTextGate.Refused ) failures.Add( "texts: a link shown" );
		if ( gate.Ask( "p1", "", 32f ) != PicassoFxTextGate.Refused ) failures.Add( "texts: an empty text shown" );

		// 8 new texts a second a player: the ninth waits; another player has their own
		var rate = new PicassoFxTextGate( new PicassoProfanity( new PicassoProfanityWords() ), new PicassoLinks( new PicassoLinkWords() ) );
		var waited = 0;
		for ( int i = 0; i < 20; i++ ) if ( rate.Ask( "p1", "w" + i, 100f ) == PicassoFxTextGate.Waiting ) waited++;
		if ( waited != 20 - (int)PicassoFxCaps.TextNewPerSecond ) failures.Add( $"texts: {waited} waited, not {20 - (int)PicassoFxCaps.TextNewPerSecond}" );
		if ( rate.Ask( "p2", "w19", 100f ) != PicassoFxTextGate.Shown ) failures.Add( "texts: another player's text waited" );
		if ( rate.Ask( "p1", "w18", 101.5f ) != PicassoFxTextGate.Shown ) failures.Add( "texts: a waiting text never came" );

		// The cache keeps 128, forgetting the least recently used
		var cache = new PicassoFxTextGate( new PicassoProfanity( new PicassoProfanityWords() ), new PicassoLinks( new PicassoLinkWords() ) );
		for ( int i = 0; i < 300; i++ ) cache.Ask( "p1", "c" + i, i * 10f );
		if ( cache.Remembered != PicassoFxCaps.TextChecksCached ) failures.Add( "texts: the cache holds more than its cap" );
		var checks = cache.Checks;
		cache.Ask( "p1", "c299", 5000f );
		if ( cache.Checks != checks ) failures.Add( "texts: a recent text was checked again" );
		cache.Ask( "p1", "c0", 6000f );
		if ( cache.Checks != checks + 1 ) failures.Add( "texts: a forgotten text wasn't checked again" );

		if ( PicassoFxTextGate.Clean( "abcdefghijklmnop" ).Length != PicassoFxCaps.TextMostLength ) failures.Add( "texts: longer than the cap" );
		if ( PicassoFxTextGate.Clean( "  a\nb\tc  " ) != "abc" ) failures.Add( "texts: control characters kept" );
	}

	static void Texts( List<string> failures )
	{
		var t = new PicassoFxTexts();
		for ( int i = 0; i < 25; i++ ) t.Pop( "t" + i, new Vector3( i, 0f, 0f ), new Color( 1f, 1f, 1f, 1f ), 4f, 1f + i * 0.01f );
		if ( t.Count != PicassoFxCaps.TextMostAlive ) failures.Add( "texts: more alive than the cap" );
		if ( t.Pop( "bad", new Vector3( float.NaN, 0f, 0f ), new Color( 1f, 1f, 1f, 1f ), 4f, 1f ) ) failures.Add( "texts: a place that isn't finite" );
		t.Pop( "big", new Vector3( 0f, 0f, 0f ), new Color( 1f, 1f, 1f, 1f ), 999f, 999f );
		var found = false;
		for ( int i = 0; i < t.Count; i++ )
		{
			if ( t.Words[i] != "big" ) continue;
			found = true;
			if ( t.Sizes[i] != PicassoFxCaps.TextMostSize || t.Lives[i] != PicassoFxCaps.TextMostSeconds ) failures.Add( "texts: size or life past the caps" );
		}
		if ( !found ) failures.Add( "texts: the newest didn't replace the oldest" );
		t.Step( 2f );
		if ( t.Count != 1 ) failures.Add( $"texts: {t.Count} left after their lives, not the long one" );

		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "Text( \"hello world here\", new Vector3( 0, 0, 80 ), 6, Color.Red, 2 );\nText( 42, new Vector3( 0, 0, 80 ) );\nText( \"far\", new Vector3( 99999, 0, 0 ) );\nvar l = Sprite();\nl.Text = 3.5;\nif ( l.Text != \"3.5\" ) Print( l.Text );\n", "text script" );
		if ( m is not null )
		{
			if ( m.Printed.Count > 0 ) failures.Add( "text script: " + m.Printed[0] );
			var texts = m.Extras.Texts;
			if ( texts.Count != 2 || texts.Words[0] != "hello worl" || texts.Words[1] != "42" ) failures.Add( "text script: popped texts wrong (cut to 10, numbers written, far ones dropped)" );
		}
	}

	static void Shares( List<string> failures )
	{
		var s = new PicassoFxShares();
		var given = s.Take( "p1", PicassoFxShares.TrailPoints, 100000 );
		if ( given != PicassoFxCaps.TrailPointsPerPlayer ) failures.Add( "shares: a player got more trail points than their cap" );
		var total = given;
		for ( int p = 2; p < 20; p++ ) total += s.Take( "p" + p, PicassoFxShares.TrailPoints, 100000 );
		if ( total != PicassoFxCaps.TrailPointsInWorld ) failures.Add( "shares: the scene got more trail points than its cap" );
		if ( s.Take( "p1", PicassoFxShares.Texts, 50 ) != PicassoFxCaps.TextMostAlive ) failures.Add( "shares: texts past the player's cap" );
		s.NewFrame( 99f );
		if ( s.Take( "p1", PicassoFxShares.ConnectLines, 100000 ) != PicassoFxCaps.ConnectLinesPerPlayer * 2 ) failures.Add( "shares: the host's level not held to twice" );
		s.NewFrame( float.NaN );
		if ( s.Take( "p1", PicassoFxShares.ChainSegments, 100000 ) != PicassoFxCaps.ChainSegmentsPerPlayer ) failures.Add( "shares: a NaN level isn't 1" );
		if ( s.Take( "p1", 99, 5 ) != 0 || s.Take( "p1", PicassoFxShares.Texts, -5 ) != 0 ) failures.Add( "shares: a bad ask was given" );
	}

	const string Everything = "var s = Sprite();\ns.Trail = 0.5;\ns.Connect = 12;\ns.Path = Shapes.Circle;\ns.PathSpeed = 0.5;\ns.PathOffset = 0.3;\ns.Text = \"hi\";\ns.ComesFrom = ComesFrom.Body;\nvar w = Sprite();\nw.ComesFrom = ComesFrom.Weapon;\nvar c = Sprite();\nc.ComesFrom = ComesFrom.Cosmetics;\nvoid F()\n{\n}\nvar a = After( 1, F );\nvar e = Every( 0.5, F );\nvar q = Sequence();\nq.Then( 0.1, F );\nq.Start();\nq.Loop = true;\nvar r = Random.Range( 1, 2 ) + Random.Next();\nRandom.Seed( 3 );\nvar n = Players.Near( 100 ) + Players.Nearest;\nvar d = Players.NearestDirection;\nvar ground = Player.Surface;\nvar idle = Player.IdleTime + Player.WaterDepth;\nvar wet = Player.InWater;\nif ( !a.Running || !q.Running || s.Trail != 0.5 || s.Connect != 12 || s.PathSpeed != 0.5 || s.Text != \"hi\" || !q.Loop ) Print( \"read\" );\na.Cancel();\nif ( a.Running ) Print( \"cancel\" );\n";

	static void Names( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, Everything, "every name" );
		if ( m is not null )
		{
			if ( m.Printed.Count > 0 ) failures.Add( "every name: " + m.Printed[0] );
			var s = m.Effect.Layers[0];
			if ( s.ComesFrom != PicassoFxExtraNames.ComesFromBody || m.Effect.Layers[1].ComesFrom != PicassoFxExtraNames.ComesFromWeapon || m.Effect.Layers[2].ComesFrom != PicassoFxExtraNames.ComesFromCosmetics ) failures.Add( "every name: ComesFrom values wrong" );
			if ( m.Extras.Timers.Pending != 2 ) failures.Add( $"every name: {m.Extras.Timers.Pending} timers pending, not 2" );
		}
		Faults( failures, library, "void F( float x )\n{\n}\nvar a = After( 1, F );\n", "a timer's function with arguments" );
		Faults( failures, library, "var a = After( 1, 2 );\n", "a timer without a function" );
		Faults( failures, library, "var l = Light();\nl.Trail = 1;\n", "a light's trail" );
		Faults( failures, library, "var s = Sprite();\ns.Text = Color.Red;\n", "a colour as a text" );
		var held = Machine( failures, library, "var s = Sprite();\ns.Trail = 99;\ns.Connect = -4;\n", "ranges" );
		if ( held is not null && (held.Effect.Layers[0].Extras.Trail != PicassoFxCaps.TrailMostSeconds || held.Effect.Layers[0].Extras.Connect != 0f) ) failures.Add( "ranges: trail or connect not held" );
		// Past the timer cap: said, never a fault
		var many = "void F()\n{\n}\n";
		for ( int i = 0; i < 20; i++ ) many += "After( 1, F );\n";
		var capped = Machine( failures, library, many, "many timers" );
		if ( capped is not null && (capped.Extras.Timers.Pending != PicassoFxCaps.TimersPerRun || capped.Printed.Count == 0) ) failures.Add( "many timers: not held to the cap or not said" );
	}

	// Top-level names keep their values between events, and start again when the effect is put on again
	static void Counters( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var source = "var kills = 0;\nvar label = Sprite();\n\nvoid OnKill()\n{\n\tkills = kills + 1;\n\tlabel.Text = \"x\" + kills;\n}\n";
		var m = Machine( failures, library, source, "counter" );
		if ( m is null ) return;
		var kill = m.FunctionOf( "OnKill" );
		for ( int i = 0; i < 3; i++ ) m.Call( kill, 0, 10000 );
		if ( m.Effect.Layers[0].Extras.Text != "x3" ) failures.Add( $"counter: three kills read {m.Effect.Layers[0].Extras.Text}, not x3" );
		var again = Machine( failures, library, source, "counter again" );
		if ( again is not null && again.Effect.Layers[0].Extras.Text != "" ) failures.Add( "counter: putting it on again didn't start again" );
	}

	static void Sprites( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var trailing = Sprite();\ntrailing.Trail = 0.4;\ntrailing.Amount = 100;\ntrailing.Speed = 50;\nvar p = Sprite();\np.Path = Shapes.Circle;\np.Spread = 10;\np.Amount = 50;\nvar b = Sprite();\nb.ComesFrom = ComesFrom.Body;\nb.Amount = 60;\nb.Speed = 5;\n", "sprites" );
		if ( m is null ) return;
		var trail = m.Effect.Layers[0];
		var path = m.Effect.Layers[1];
		var body = m.Effect.Layers[2];
		body.Swarm.Extras.Surfaces = new PicassoFxTestSurface();
		var place = new Vector3( 0f, 0f, 40f );
		for ( int f = 0; f < 60; f++ )
		{
			trail.Swarm.Step( trail, 1f / 30f, place, Rotation.Identity, 1f, null, true, false );
			path.Swarm.Step( path, 1f / 30f, place, Rotation.Identity, 1f, null, true, false );
			body.Swarm.Step( body, 1f / 30f, place, Rotation.Identity, 1f, null, true, false );
		}
		var e = trail.Swarm.Extras;
		var most = 0;
		for ( int i = 0; i < PicassoFxCaps.TrailedPerLayer; i++ ) most = Math.Max( most, e.TrailCount[i] );
		if ( most < 2 || most > PicassoFxCaps.TrailPoints ) failures.Add( $"trails: {most} points kept" );
		for ( int i = 0; i < path.Swarm.Count; i++ )
		{
			var at = new Vector3( path.Swarm.Px[i], path.Swarm.Py[i], path.Swarm.Pz[i] );
			if ( (at - place).Length > 10.5f ) failures.Add( "paths: a sprite off its path" );
		}
		var s = body.Swarm;
		var near = 0;
		for ( int i = 0; i < s.Count; i++ ) if ( (new Vector3( s.Px[i], s.Py[i], s.Pz[i] ) - new Vector3( 10f, 20f, 30f )).Length < 10f ) near++;
		if ( s.Count == 0 || near < s.Count / 2 ) failures.Add( "surfaces: sprites didn't come from the picked points" );
	}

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
