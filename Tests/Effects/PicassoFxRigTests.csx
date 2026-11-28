/// <summary>
/// Engine-free checks of batch 6 of the effect-code additions: lightning (the same seed and beat give the same bolt,
/// another beat or wearer another; segments, branches and the other numbers held to their caps; ends held to the reach
/// caps), recorded trails (seconds and points capped, the oldest let go, a teleport starting again, reading along it,
/// riding it), the date (weekdays worked out, parts held to their ranges, scripts reading it), the physgun's grab and
/// drop moments, tool names, the seat anchors, and old effects unchanged. <see cref="Run"/> returns the failures.
/// </summary>
public static class PicassoFxRigTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		ArcShapes( failures );
		ArcCaps( failures );
		ArcScripts( failures );
		Recordings( failures );
		RecordingScripts( failures );
		Dates( failures );
		Tools( failures );
		Seats( failures );
		OldEffects( failures );
		var presets = new PicassoEffectPresets().Search( "", "Sandbox" );
		foreach ( var name in new[] { "Tesla arc", "Physgun grip glow", "Summer and winter" } )
			if ( !presets.Exists( p => p.Name == name ) ) failures.Add( $"presets: no {name} in Sandbox" );
		return failures;
	}

	static bool Near( float a, float b, float within ) => MathF.Abs( a - b ) <= within;

	static bool Same( PicassoFxArc a, PicassoFxArc b )
	{
		if ( a.PointCount != b.PointCount || a.BranchCount != b.BranchCount ) return false;
		for ( int i = 0; i < a.PointCount; i++ )
			if ( a.T[i] != b.T[i] || a.U[i] != b.U[i] || a.V[i] != b.V[i] ) return false;
		for ( int k = 0; k < a.BranchCount; k++ )
		{
			if ( a.BranchPoints[k] != b.BranchPoints[k] ) return false;
			for ( int p = 0; p < a.BranchPoints[k]; p++ )
			{
				var at = k * PicassoFxArc.MostBranchPoints + p;
				if ( a.BT[at] != b.BT[at] || a.BU[at] != b.BU[at] || a.BV[at] != b.BV[at] ) return false;
			}
		}
		return true;
	}

	static PicassoFxArc Arc( int seed, int branches )
	{
		var arc = new PicassoFxArc();
		arc.SetSeed( seed );
		arc.SetBranches( branches );
		arc.SetSegments( 16 );
		return arc;
	}

	// The same wearer, effect, seed and beat make the same bolt on every machine; anything else another
	static void ArcShapes( List<string> failures )
	{
		var wearer = PicassoFxSyncedRandom.Hash( "76561198000000001" );
		var effect = PicassoFxSyncedRandom.Hash( "var arc = Lightning( Joint.LeftHand, Joint.RightHand, 3 );" );
		var a = Arc( 7, 3 );
		var b = Arc( 7, 3 );
		if ( !a.Shape( wearer, effect, 120 ) || !b.Shape( wearer, effect, 120 ) ) failures.Add( "lightning: a first shape wasn't made" );
		if ( !Same( a, b ) ) failures.Add( "lightning: the same seed and beat made two different bolts" );
		if ( a.Shape( wearer, effect, 120 ) ) failures.Add( "lightning: the same beat made its shape again" );
		var c = Arc( 7, 3 );
		c.Shape( wearer, effect, 121 );
		if ( Same( a, c ) ) failures.Add( "lightning: the next beat kept the same bolt" );
		var d = Arc( 7, 3 );
		d.Shape( PicassoFxSyncedRandom.Hash( "someone else" ), effect, 120 );
		if ( Same( a, d ) ) failures.Add( "lightning: another wearer drew the same bolt" );
		var e = Arc( 8, 3 );
		e.Shape( wearer, effect, 120 );
		if ( Same( a, e ) ) failures.Add( "lightning: another seed drew the same bolt" );
		var second = Arc( 7, 3 );
		second.Index = 1;
		second.Shape( wearer, effect, 120 );
		if ( Same( a, second ) ) failures.Add( "lightning: the effect's second arc drew the first's bolt" );

		// The bolt runs from 0 to 1 along the way, still at its ends, its branches leaving from its inner points
		if ( a.PointCount != 17 || a.T[0] != 0f || a.T[16] != 1f || a.U[0] != 0f || a.V[16] != 0f ) failures.Add( "lightning: the bolt doesn't start and end on its ends" );
		for ( int i = 1; i < a.PointCount; i++ )
			if ( !(a.T[i] > a.T[i - 1]) ) failures.Add( $"lightning: the bolt goes back at point {i}" );
		if ( a.BranchCount != 3 ) failures.Add( $"lightning: {a.BranchCount} branches, not 3" );
		for ( int k = 0; k < a.BranchCount; k++ )
			if ( a.BranchPoints[k] < 3 || a.BranchPoints[k] > PicassoFxArc.MostBranchPoints || a.BT[k * PicassoFxArc.MostBranchPoints] <= 0f ) failures.Add( $"lightning: branch {k} has {a.BranchPoints[k]} points or starts at an end" );

		// The beat follows the shared clock: a new one every Every seconds
		var beat = new PicassoFxArc();
		beat.SetEvery( 0.1f );
		if ( beat.BeatAt( 1.05f ) != 10 || beat.BeatAt( 1.15f ) != 11 || beat.BeatAt( float.NaN ) != 0 ) failures.Add( "lightning: the beat doesn't follow the clock" );

		// Placed between its ends: the first point on the first end, the last on the far end, jitter scaled with the body
		if ( !a.Frame( new Vector3( 0f, 0f, 50f ), new Vector3( 100f, 0f, 50f ), Vector3.Zero, 1f ) ) failures.Add( "lightning: a plain arc wasn't placed" );
		else
		{
			var first = a.Point( 0 );
			var last = a.Point( a.PointCount - 1 );
			if ( !Near( first.x, 0f, 0.01f ) || !Near( last.x, 100f, 0.01f ) || !Near( last.z, 50f, 0.01f ) ) failures.Add( $"lightning: placed from {first} to {last}" );
			if ( !Near( a.Length, 100f, 0.01f ) ) failures.Add( $"lightning: its length is {a.Length}" );
		}
	}

	// Every number held to its cap; the ends held to the reach caps
	static void ArcCaps( List<string> failures )
	{
		var a = new PicassoFxArc();
		a.SetSegments( 500f );
		a.SetBranches( 99f );
		a.SetWidth( 1000f );
		a.SetJitter( -5f );
		a.SetEvery( 0f );
		a.SetSeed( float.NaN );
		if ( a.Segments != PicassoFxCaps.ArcMostSegments || a.Branches != PicassoFxCaps.ArcMostBranches ) failures.Add( $"lightning caps: {a.Segments} segments and {a.Branches} branches" );
		if ( a.Width != PicassoFxCaps.ArcMostWidth || a.Jitter != 0f || a.Every != PicassoFxCaps.ArcLeastSeconds || a.Seed != 0 ) failures.Add( $"lightning caps: width {a.Width}, jitter {a.Jitter}, every {a.Every}, seed {a.Seed}" );
		a.SetSegments( 1f );
		a.SetEvery( 50f );
		if ( a.Segments != 2 || a.Every != PicassoFxCaps.ArcMostSeconds ) failures.Add( "lightning caps: too few segments or too long a shape kept" );
		a.SetSegments( 500f );
		a.Shape( 1u, 2u, 3 );
		if ( a.PointCount > PicassoFxArc.MostPoints ) failures.Add( $"lightning caps: {a.PointCount} points" );
		for ( int k = 0; k < a.BranchCount; k++ )
			if ( a.BranchPoints[k] > PicassoFxCaps.ArcBranchMostSegments + 1 ) failures.Add( $"lightning caps: a branch of {a.BranchPoints[k]} points" );

		// A first end far from the body is pulled to MostFromBody, a far end to ArcMostLength from the first
		var body = new Vector3( 0f, 0f, 0f );
		if ( !a.Frame( new Vector3( 5000f, 0f, 0f ), new Vector3( 5000f, 9000f, 0f ), body, 1f ) ) failures.Add( "lightning reach: a far arc wasn't placed" );
		else
		{
			var first = a.Point( 0 );
			var last = a.Point( a.PointCount - 1 );
			if ( !Near( first.Length, PicassoFxCaps.MostFromBody, 0.1f ) ) failures.Add( $"lightning reach: its first end is {first.Length} from the body" );
			if ( !Near( (last - first).Length, PicassoFxCaps.ArcMostLength, 0.5f ) ) failures.Add( $"lightning reach: it is {(last - first).Length} long" );
		}
		if ( a.Frame( new Vector3( float.NaN, 0f, 0f ), Vector3.Zero, body, 1f ) ) failures.Add( "lightning reach: a NaN end was placed" );
		if ( a.Frame( new Vector3( 1f, 1f, 1f ), new Vector3( 1f, 1f, 1f ), body, 1f ) ) failures.Add( "lightning reach: ends on one place were placed" );
		// Straight up: still two ways across it
		if ( !a.Frame( Vector3.Zero, new Vector3( 0f, 0f, 80f ), body, 1f ) || !PicassoFxCaps.Finite( a.Point( 5 ) ) ) failures.Add( "lightning reach: a straight up arc isn't placed" );
	}

	// Scripts make arcs with joints, anchors and places; the caps and wrong ends fault
	static void ArcScripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var a = Lightning( Joint.LeftHand, Joint.RightHand, 9 );\na.Segments = 99;\na.Width = 2;\nvar b = Lightning( Joint.Seat, new Vector3( 0, 0, 90 ) );\nb.To = Joint.Vehicle;\nb.Off = true;\n", "lightning script" );
		if ( m is not null )
		{
			var arcs = m.Extras.Rig.Arcs;
			if ( arcs.Count != 2 ) failures.Add( $"lightning script: {arcs.Count} arcs, not 2" );
			else
			{
				if ( arcs[0].Branches != PicassoFxCaps.ArcMostBranches || arcs[0].Segments != PicassoFxCaps.ArcMostSegments || arcs[0].Width != 2f ) failures.Add( "lightning script: the first arc's numbers weren't held or set" );
				if ( arcs[0].FromJoint != PicassoFxJoints.LeftHand || arcs[0].ToJoint != PicassoFxJoints.RightHand ) failures.Add( "lightning script: the first arc's joints" );
				if ( arcs[1].FromJoint != PicassoFxRigSeat.SeatJoint || arcs[1].ToJoint != PicassoFxRigSeat.VehicleJoint || !arcs[1].Off ) failures.Add( "lightning script: the seat anchors or Off didn't reach the arc" );
				if ( arcs[1].Index != 1 ) failures.Add( "lightning script: the second arc's index" );
			}
		}
		Faults( failures, library, "for ( var i = 0; i < 5; i++ ) Lightning( Joint.LeftHand, Joint.RightHand );\n", "a fifth arc" );
		Faults( failures, library, "var a = Lightning( 1, 2 );\n", "lightning between numbers" );
	}

	// Seconds and points capped, the oldest let go, a teleport starting again, read along
	static void Recordings( List<string> failures )
	{
		var r = new PicassoFxRecording();
		r.SetSeconds( 100f );
		if ( r.Seconds != PicassoFxCaps.RecordingMostSeconds ) failures.Add( $"recording: {r.Seconds} seconds kept" );
		r.SetSeconds( 0f );
		if ( r.Seconds != PicassoFxCaps.RecordingLeastSeconds ) failures.Add( $"recording: {r.Seconds} seconds at least" );
		r.SetSeconds( float.NaN );
		if ( r.Seconds != 1f ) failures.Add( "recording: NaN seconds" );
		r.SetWidth( 999f );
		if ( r.Width != PicassoFxLayer.MaxWidth ) failures.Add( $"recording: width {r.Width}" );

		// A minute of frames: never more than its points, nothing older than its seconds
		var rec = new PicassoFxRecording();
		rec.SetSeconds( 1f );
		if ( rec.Count != 0 ) failures.Add( "recording: a new recording has points" );
		for ( int f = 0; f < 3600; f++ ) rec.Record( f / 60f, f * 0.1f, 0f, 0f );
		if ( rec.Count > PicassoFxCaps.RecordingMostPoints ) failures.Add( $"recording: {rec.Count} points, past {PicassoFxCaps.RecordingMostPoints}" );
		if ( rec.Count < PicassoFxCaps.RecordingMostPoints / 2 ) failures.Add( $"recording: only {rec.Count} points over a second" );
		var now = 3599 * 0.1f;
		var oldest = rec.Point( rec.Count - 1 ).x;
		// 1 second at 6 inches a second (0.1 a frame at 60 frames), one point's gap of room
		if ( now - oldest > 6f + 6f * rec.Interval + 0.01f ) failures.Add( $"recording: its oldest point is {now - oldest} inches back, older than its seconds" );
		if ( !Near( rec.Point( 0 ).x, now, 0.001f ) ) failures.Add( "recording: point 0 isn't where the joint is now" );
		if ( !Near( rec.Along( 0f ).x, now, 0.001f ) || !Near( rec.Along( 1f ).x, oldest, 0.001f ) ) failures.Add( "recording: Along's ends aren't its newest and oldest points" );
		var middle = rec.Along( 0.5f ).x;
		if ( !(middle < now && middle > oldest) ) failures.Add( "recording: Along( 0.5 ) isn't between its ends" );
		if ( rec.Along( float.NaN ).x != rec.Along( 0f ).x || rec.Along( 7f ).x != rec.Along( 1f ).x ) failures.Add( "recording: Along wasn't held to 0..1" );

		// Bad places are left out; a jump past the teleport distance starts it again; time going back too
		var count = rec.Count;
		rec.Record( 61f, float.NaN, 0f, 0f );
		if ( rec.Count != count ) failures.Add( "recording: a NaN place was recorded" );
		// Started again: where it is now, kept once
		var far = now + PicassoFxCaps.RecordingTeleport + 10f;
		rec.Record( 61f, far, 0f, 0f );
		if ( rec.Count != 2 || rec.Along( 1f ).x != far ) failures.Add( $"recording: a teleport kept {rec.Count} points" );
		rec.Record( 61.5f, far + 1f, 0f, 0f );
		if ( rec.Count != 3 ) failures.Add( $"recording: a point half a second on wasn't kept ({rec.Count})" );
		rec.Record( 1f, far + 2f, 0f, 0f );
		if ( rec.Count != 2 || rec.Along( 1f ).x != far + 2f ) failures.Add( "recording: time going back kept the old points" );
		rec.Clear();
		if ( rec.Count != 0 || rec.Along( 0.5f ) != Vector3.Zero ) failures.Add( "recording: Clear kept points" );
	}

	// Trail.Record in scripts: capped, ridden as a path, read along
	static void RecordingScripts( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var m = Machine( failures, library, "var rec = Trail.Record( 9, Joint.RightHand );\nrec.Width = 2;\nrec.ColorEnd = Color.Red;\nvar s = Sprite();\ns.Path = rec;\nvar n = rec.Count;\nvar p = rec.Along( 0.5 );\nvar plain = Trail();\n", "recording script" );
		if ( m is not null )
		{
			var recs = m.Extras.Rig.Recordings;
			if ( recs.Count != 1 || recs[0].Seconds != PicassoFxCaps.RecordingMostSeconds || recs[0].Joint != PicassoFxJoints.RightHand || recs[0].Width != 2f || !recs[0].HasColourEnd )
				failures.Add( "recording script: its seconds, joint, width or end colour" );
			var s = m.Effect.Layers[0];
			if ( m.Extras.Rig.Riders.Count != 1 || s.Extras.Path is null || s.Extras.Path != m.Extras.Rig.RiderPaths[0] ) failures.Add( "recording script: the layer doesn't ride its own path" );
		}
		Faults( failures, library, "for ( var i = 0; i < 5; i++ ) Trail.Record( 1 );\n", "a fifth recording" );
		Faults( failures, library, "var r = Trail.Record( 1, 2 );\n", "a recording of a number" );
		Faults( failures, library, "var s = Sprite();\nvar p = s.Along( 0.5 );\n", "Along on a layer" );
	}

	// Weekdays worked out, parts held to their ranges, scripts reading the date
	static void Dates( List<string> failures )
	{
		var c = new PicassoFxCalendar();
		if ( c.Month < 1 || c.Month > 12 || c.Day < 1 || c.Day > 31 || c.Weekday < 1 || c.Weekday > 7 || c.Hour < 0 || c.Hour > 23 ) failures.Add( "date: today reads out of range" );
		if ( !c.Set( 2026, 11, 28, 13 ) || c.Month != 11 || c.Day != 28 || c.Hour != 13 || c.Weekday != 6 ) failures.Add( $"date: 28 November 2026 at 13 reads {c.Day}/{c.Month} {c.Hour}h weekday {c.Weekday}, not a Saturday" );
		c.Set( 2026, 11, 30, 0 );
		if ( c.Weekday != 1 ) failures.Add( $"date: 30 November 2026 is weekday {c.Weekday}, not Monday (1)" );
		c.Set( 2026, 11, 29, 23 );
		if ( c.Weekday != 7 ) failures.Add( $"date: 29 November 2026 is weekday {c.Weekday}, not Sunday (7)" );
		if ( c.Set( 2025, 2, 30, 25 ) ) failures.Add( "date: 30 February at 25 o'clock taken as it is" );
		if ( c.Day != 28 || c.Hour != 23 || c.Month != 2 ) failures.Add( $"date: 30 February 2025 at 25 held to {c.Day}/{c.Month} {c.Hour}h" );
		c.Set( 2024, 2, 30, -4 );
		if ( c.Day != 29 || c.Hour != 0 ) failures.Add( "date: a leap year's February not held to the 29th" );
		c.Set( 2026, 13, 0, 5 );
		if ( c.Month != 12 || c.Day != 1 ) failures.Add( "date: month 13 and day 0 not held" );
		c.Read( new DateTime( 2027, 1, 3, 9, 30, 0 ) );
		if ( c.Month != 1 || c.Day != 3 || c.Hour != 9 || c.Weekday != 7 ) failures.Add( "date: a read local time" );

		// A script reads the date its machine has: set before it is built
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( "var s = Sprite();\ns.Size = Date.Month;\ns.Speed = Date.Weekday;\ns.Lifetime = Date.Day;\ns.Amount = Date.Hour;\nvar winter = Date.Month == 12 || Date.Month <= 2;\ns.Off = !winter;\n" );
		if ( !program.IsGood )
		{
			failures.Add( $"date script: doesn't compile: {program.Errors[0]}" );
			return;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		m.Extras.Rig.Date.Set( 2026, 12, 4, 18 );
		if ( !m.Build( 30000 ) )
		{
			failures.Add( $"date script: faults at line {m.FaultLine}: {m.Fault}" );
			return;
		}
		var l = m.Effect.Layers[0];
		if ( l.Size != 12f || l.Speed != 5f || l.Lifetime != 4f || l.Amount != 18f || l.Off ) failures.Add( $"date script: read size {l.Size}, speed {l.Speed}, lifetime {l.Lifetime}, amount {l.Amount}, off {l.Off}" );
	}

	// Grab and drop moments, sizes held, tool names the same in every language
	static void Tools( List<string> failures )
	{
		var s = new PicassoFxRigState();
		s.Grab( false, Vector3.Zero, 0f );
		if ( s.Grabbed || s.Dropped || s.Grabbing ) failures.Add( "tools: nothing held made a moment" );
		s.Grab( true, new Vector3( 10f, 0f, 0f ), 5000f );
		if ( !s.Grabbed || s.Dropped || !s.Grabbing || s.GrabbedSize != PicassoFxCaps.GrabbedMostSize ) failures.Add( "tools: a grab wasn't a grab moment, or its size not held" );
		s.Grab( true, new Vector3( float.NaN, 0f, 0f ), float.NaN );
		if ( s.Grabbed || s.Dropped || s.BeamEnd != Vector3.Zero || s.GrabbedSize != 0f ) failures.Add( "tools: holding on was a moment again, or a NaN end or size kept" );
		s.Grab( false, new Vector3( 1f, 2f, 3f ), 50f );
		if ( !s.Dropped || s.Grabbed || s.Grabbing || s.GrabbedSize != 0f || s.BeamEnd != new Vector3( 1f, 2f, 3f ) ) failures.Add( "tools: letting go wasn't a drop moment" );
		s.Grab( false, Vector3.Zero, 0f );
		if ( s.Dropped ) failures.Add( "tools: a drop moment lasted two frames" );

		if ( PicassoFxRigState.ToolName( "BalloonTool" ) != "balloon" || PicassoFxRigState.ToolName( "NoCollideTool" ) != "nocollide" ) failures.Add( "tools: class names to tool names" );
		if ( PicassoFxRigState.ToolName( "MyToolMode" ) != "my" || PicassoFxRigState.ToolName( "Tool" ) != "tool" || PicassoFxRigState.ToolName( null ) != "" ) failures.Add( "tools: edge names" );
		if ( PicassoFxRigState.ToolName( "Évil<b>Tool" ) != "vilb" ) failures.Add( $"tools: a strange name gave {PicassoFxRigState.ToolName( "Évil<b>Tool" )}" );
		if ( PicassoFxRigState.ToolName( new string( 'a', 100 ) ).Length != PicassoFxCaps.ToolNameMostLength ) failures.Add( "tools: a long name not cut" );
		foreach ( var name in PicassoFxRigState.ToolNames() )
			if ( PicassoFxRigState.ToolName( name ) != name ) failures.Add( $"tools: the listed tool {name} isn't a tool name" );

		// What completion offers inside Weapon.ToolMode == "
		var docs = new PicassoFxDocs( new PicassoFxLibrary() );
		var set = docs.Values.SetFor( ".ToolMode", -1 );
		if ( set is null || !docs.Values.Values( set ).Contains( "balloon" ) ) failures.Add( "tools: Weapon.ToolMode completes no tool names" );
	}

	// The seat anchors: found only while seated, at the seat, turning with it; chain tips unchanged
	static void Seats( List<string> failures )
	{
		var seat = new PicassoFxRigSeat();
		if ( seat.Locate( PicassoFxRigSeat.SeatJoint ) || seat.Locate( PicassoFxRigSeat.VehicleJoint ) ) failures.Add( "seat: found while not seated" );
		seat.HasSeat = true;
		seat.SeatAt = new Vector3( 1f, 2f, 3f );
		seat.SeatTurn = Rotation.FromYaw( 90f );
		if ( !seat.Locate( PicassoFxRigSeat.SeatJoint ) || seat.At != new Vector3( 1f, 2f, 3f ) ) failures.Add( "seat: not found at the seat" );
		if ( seat.Locate( PicassoFxRigSeat.VehicleJoint ) ) failures.Add( "seat: a vehicle found without one" );
		var run = new PicassoFxRunAnchors();
		run.Chains = new List<PicassoFxChain>();
		if ( run.Locate( PicassoFxRigSeat.SeatJoint ) ) failures.Add( "seat: a run without seat anchors found one" );
		run.Seat = seat;
		if ( !run.Locate( PicassoFxRigSeat.SeatJoint ) || run.At != seat.SeatAt || run.Turn != seat.SeatTurn ) failures.Add( "seat: the run's anchors didn't give the seat" );
		if ( run.Locate( PicassoFxAnchors.ChainTip ) ) failures.Add( "seat: a chain tip found without chains" );
		if ( !PicassoFxAnchors.Is( PicassoFxRigSeat.SeatJoint ) || PicassoFxRigSeat.IsSeat( PicassoFxAnchors.ChainTip ) ) failures.Add( "seat: the seat's values aren't anchors of their own" );
	}

	// An old script: no arcs, no recordings, no riders; Player's new members read their defaults
	static void OldEffects( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var old = Machine( failures, library, "var s = Sprite();\ns.Amount = 10;\ns.Path = Shapes.Heart;\nvar d = Draw( Shapes.Circle );\n", "old effect" );
		if ( old is not null )
		{
			var rig = old.Extras.Rig;
			if ( rig.Arcs.Count != 0 || rig.Recordings.Count != 0 || rig.Riders.Count != 0 ) failures.Add( "old effects: arcs, recordings or riders without asking" );
			if ( rig.State.Grabbing || rig.State.Seated || rig.State.InVehicle || rig.State.HasTeam || rig.State.ToolMode != "" ) failures.Add( "old effects: the tools or seat read something" );
		}
		var reads = Machine( failures, library, "var s = Sprite();\ns.Color = Player.TeamColor;\ns.Off = Player.HasTeam || Player.Seated || Player.InVehicle || Weapon.Grabbing;\ns.Size = Weapon.GrabbedSize + 1;\nvar tool = Weapon.ToolMode;\nvar beam = Weapon.BeamEnd;\n", "player reads" );
		if ( reads is not null )
		{
			var l = reads.Effect.Layers[0];
			if ( l.Off || l.Size != 1f || l.Colour.r != 1f || l.Colour.g != 1f || l.Colour.b != 1f ) failures.Add( $"player reads: off {l.Off}, size {l.Size}, colour {l.Colour}" );
		}
		var palette = MachineUnbuilt( failures, library, "var s = Sprite();\ns.Color = Player.TeamColor;\n" );
		if ( palette is not null )
		{
			palette.Extras.Reacts.Palette.Add( 1f, 0f, 0f );
			palette.Extras.Reacts.Palette.Add( 0f, 0f, 1f );
			if ( !palette.Build( 30000 ) ) failures.Add( $"team colour: faults: {palette.Fault}" );
			else if ( palette.Effect.Layers[0].Colour.r != 1f || palette.Effect.Layers[0].Colour.b != 0f ) failures.Add( "team colour: not the outfit's first colour" );
		}
	}

	static void Faults( List<string> failures, PicassoFxLibrary library, string source, string what )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( program.IsGood && new PicassoFxMachine( library, program, new PicassoFxEffect() ).Build( 30000 ) ) failures.Add( $"{what}: built, but should have faulted" );
	}

	static PicassoFxMachine MachineUnbuilt( List<string> failures, PicassoFxLibrary library, string source )
	{
		var program = new PicassoFxCompiler( library ).Compile( source );
		if ( !program.IsGood )
		{
			failures.Add( $"doesn't compile: {program.Errors[0]}" );
			return null;
		}
		return new PicassoFxMachine( library, program, new PicassoFxEffect() );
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
