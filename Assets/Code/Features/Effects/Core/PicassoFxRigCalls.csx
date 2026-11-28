/// <summary>
/// The effect-code additions of batch 6 on the machine's registers, for <see cref="PicassoFxExtras"/>: the functions
/// <c>Lightning</c> and <c>Trail.Record</c>; the input <c>Date</c>; the members of a lightning arc
/// (<see cref="PicassoFxArc"/>) and a recording (<see cref="PicassoFxRecording"/>), <c>rec.Along( share )</c>; the
/// physgun's and toolgun's state on <c>Weapon</c> and the seat and team on <c>Player</c>
/// (<see cref="PicassoFxRigState"/>); and riding a recording (<c>layer.Path = rec</c>). Each member call returns 1
/// done, 0 failed (the machine's fault is set) or -1 not one of these. Everything is held to its caps here
/// (<see cref="PicassoFxCaps"/>). Whoever runs the effect fills <see cref="State"/>, <see cref="Seat"/>,
/// <see cref="Date"/>, records the recordings and draws the arcs.
/// </summary>
public sealed class PicassoFxRigCalls
{
	PicassoFxMachine _m;
	PicassoFxExtras _x;

	public PicassoFxRigCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
	}

	/// <summary>The effect's lightning arcs, at most <see cref="PicassoFxCaps.ArcsPerEffect"/>.</summary>
	public List<PicassoFxArc> Arcs { get; private set; } = new List<PicassoFxArc>();

	/// <summary>The effect's recordings (<c>Trail.Record</c>), at most <see cref="PicassoFxCaps.RecordingsPerEffect"/>.</summary>
	public List<PicassoFxRecording> Recordings { get; private set; } = new List<PicassoFxRecording>();

	/// <summary>The layers riding a recording, the recording each rides and the path it rides on (refilled each frame by whoever runs the effect).</summary>
	public List<PicassoFxLayer> Riders { get; private set; } = new List<PicassoFxLayer>();
	public List<PicassoFxRecording> RiderRecordings { get; private set; } = new List<PicassoFxRecording>();
	public List<PicassoFxPath> RiderPaths { get; private set; } = new List<PicassoFxPath>();

	/// <summary>The date (<c>Date</c>), the local clock's.</summary>
	public PicassoFxCalendar Date { get; private set; } = new PicassoFxCalendar();

	/// <summary>The wearer's physgun, toolgun, seat and team.</summary>
	public PicassoFxRigState State { get; private set; } = new PicassoFxRigState();

	/// <summary>The seat anchors (<c>Joint.Seat</c>, <c>Joint.Vehicle</c>).</summary>
	public PicassoFxRigSeat Seat { get; private set; } = new PicassoFxRigSeat();

	/// <summary>What a thing of these is called in messages and <c>Print</c>; null when it isn't one.</summary>
	public static string Show( object o ) => o is PicassoFxArc ? "Lightning" : o is PicassoFxRecording ? "Recording" : o is PicassoFxCalendar ? "Date" : null;

	/// <summary>The input <paramref name="input"/> of batch 6, or false.</summary>
	public bool Input( int at, int input )
	{
		if ( input != PicassoFxExtraNames.InputDate ) return false;
		_m.SetObject( at, PicassoFxOps.KindObject, Date );
		return true;
	}

	/// <summary>A library function of batch 6; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		if ( id == PicassoFxExtraNames.LightningFunction ) return MakeArc( first, count ) ? 1 : 0;
		if ( id == PicassoFxExtraNames.TrailRecord ) return MakeRecording( first, count ) ? 1 : 0;
		return -1;
	}

	// Lightning( from, to[, branches] ): ends are joints (anchors too) or world places
	bool MakeArc( int first, int count )
	{
		var m = _m;
		if ( Arcs.Count >= PicassoFxCaps.ArcsPerEffect ) return m.Fail( $"An effect has at most {PicassoFxCaps.ArcsPerEffect} lightning arcs" );
		var arc = new PicassoFxArc();
		arc.Index = Arcs.Count;
		if ( !End( arc, false, first, "Lightning's first end" ) || !End( arc, true, first + 1, "Lightning's far end" ) ) return false;
		if ( count > 2 )
		{
			if ( !m.IsNumber( first + 2, "Lightning's branches" ) ) return false;
			arc.SetBranches( Finite( m.X[first + 2] ) );
		}
		Arcs.Add( arc );
		m.SetObject( first, PicassoFxOps.KindObject, arc );
		return true;
	}

	// One end of an arc from register at: a joint (or anchor) or a place
	bool End( PicassoFxArc arc, bool far, int at, string what )
	{
		var m = _m;
		var joint = -1;
		var place = Vector3.Zero;
		if ( m.K[at] == PicassoFxOps.KindChoice && (int)m.Y[at] == PicassoFxLibrary.ChoiceJoint ) joint = (int)m.X[at];
		else if ( m.K[at] == PicassoFxOps.KindVector ) place = new Vector3( Finite( m.X[at] ), Finite( m.Y[at] ), Finite( m.Z[at] ) );
		else return m.Fail( $"{what} is a joint (Joint.LeftHand) or a place (a Vector3), not a {m.KindName( m.K[at] )}" );
		if ( far )
		{
			arc.ToJoint = joint;
			arc.ToPlace = place;
		}
		else
		{
			arc.FromJoint = joint;
			arc.FromPlace = place;
		}
		return true;
	}

	// Trail.Record( seconds[, joint] ): the effect's joint unless a joint is given
	bool MakeRecording( int first, int count )
	{
		var m = _m;
		if ( Recordings.Count >= PicassoFxCaps.RecordingsPerEffect ) return m.Fail( $"An effect has at most {PicassoFxCaps.RecordingsPerEffect} recordings" );
		if ( !m.IsNumber( first, "Trail.Record's seconds" ) ) return false;
		var rec = new PicassoFxRecording();
		rec.Index = Recordings.Count;
		rec.SetSeconds( Finite( m.X[first] ) );
		if ( count > 1 )
		{
			if ( !(m.K[first + 1] == PicassoFxOps.KindChoice && (int)m.Y[first + 1] == PicassoFxLibrary.ChoiceJoint) ) return m.Fail( "Trail.Record's second value is the joint it records (Joint.RightHand)" );
			rec.Joint = (int)m.X[first + 1];
		}
		Recordings.Add( rec );
		m.SetObject( first, PicassoFxOps.KindObject, rec );
		return true;
	}

	/// <summary>
	/// <c>layer.Path = rec</c>: <paramref name="l"/> rides recording <paramref name="o"/> on a path of its own, refilled
	/// each frame from where the recording was, in the layer's frame. False when <paramref name="o"/> isn't a recording.
	/// </summary>
	public bool Ride( PicassoFxLayer l, object o )
	{
		var rec = o as PicassoFxRecording;
		if ( rec is null ) return false;
		var path = new PicassoFxPath();
		path.Begin();
		var at = Riders.IndexOf( l );
		if ( at < 0 )
		{
			Riders.Add( l );
			RiderRecordings.Add( rec );
			RiderPaths.Add( path );
		}
		else
		{
			RiderRecordings[at] = rec;
			RiderPaths[at] = path;
		}
		l.Extras.Path = path;
		return true;
	}

	// ---- Members

	/// <summary>A member of an arc, a recording, the date, or batch 6's members of <c>Weapon</c> and <c>Player</c>.</summary>
	public int Get( int at, object o, int member )
	{
		var arc = o as PicassoFxArc;
		if ( arc is not null ) return GetArc( at, arc, member );
		var rec = o as PicassoFxRecording;
		if ( rec is not null ) return GetRecording( at, rec, member );
		var m = _m;
		var date = o as PicassoFxCalendar;
		if ( date is not null )
		{
			switch ( member )
			{
				case PicassoFxExtraNames.Month: m.SetNumber( at, date.Month ); return 1;
				case PicassoFxExtraNames.Day: m.SetNumber( at, date.Day ); return 1;
				case PicassoFxExtraNames.Weekday: m.SetNumber( at, date.Weekday ); return 1;
				case PicassoFxExtraNames.Hour: m.SetNumber( at, date.Hour ); return 1;
			}
			return -1;
		}
		var s = State;
		if ( o is PicassoFxWeapon )
		{
			switch ( member )
			{
				case PicassoFxExtraNames.Grabbing: m.SetBool( at, s.Grabbing ); return 1;
				case PicassoFxExtraNames.BeamEnd: m.SetVector( at, s.BeamEnd.x, s.BeamEnd.y, s.BeamEnd.z ); return 1;
				case PicassoFxExtraNames.GrabbedSize: m.SetNumber( at, s.GrabbedSize ); return 1;
				case PicassoFxExtraNames.ToolMode: m.SetObject( at, PicassoFxOps.KindText, s.ToolMode ); return 1;
			}
			return -1;
		}
		if ( o is PicassoFxWearer )
		{
			switch ( member )
			{
				case PicassoFxExtraNames.Seated: m.SetBool( at, s.Seated ); return 1;
				case PicassoFxExtraNames.InVehicle: m.SetBool( at, s.InVehicle ); return 1;
				case PicassoFxExtraNames.HasTeam: m.SetBool( at, s.HasTeam ); return 1;
				case PicassoFxExtraNames.TeamColor:
				{
					// No team: the outfit's first colour (white without one)
					var palette = _x.Reacts.Palette;
					if ( s.HasTeam ) m.SetColour( at, s.TeamColor.r, s.TeamColor.g, s.TeamColor.b, 1 );
					else if ( palette.Count > 0 ) m.SetColour( at, palette.R( 0 ), palette.G( 0 ), palette.B( 0 ), 1 );
					else m.SetColour( at, 1, 1, 1, 1 );
					return 1;
				}
			}
		}
		return -1;
	}

	int GetArc( int at, PicassoFxArc a, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.From:
				if ( a.FromJoint >= 0 ) m.SetChoice( at, a.FromJoint, PicassoFxLibrary.ChoiceJoint );
				else m.SetVector( at, a.FromPlace.x, a.FromPlace.y, a.FromPlace.z );
				return 1;
			case PicassoFxLibrary.To:
				if ( a.ToJoint >= 0 ) m.SetChoice( at, a.ToJoint, PicassoFxLibrary.ChoiceJoint );
				else m.SetVector( at, a.ToPlace.x, a.ToPlace.y, a.ToPlace.z );
				return 1;
			case PicassoFxExtraNames.Segments: m.SetNumber( at, a.Segments ); return 1;
			case PicassoFxExtraNames.Branches: m.SetNumber( at, a.Branches ); return 1;
			case PicassoFxLibrary.Width: m.SetNumber( at, a.Width ); return 1;
			case PicassoFxExtraNames.Jitter: m.SetNumber( at, a.Jitter ); return 1;
			case PicassoFxLibrary.Every: m.SetNumber( at, a.Every ); return 1;
			case PicassoFxLibrary.Seed: m.SetNumber( at, a.Seed ); return 1;
			case PicassoFxLibrary.Length: m.SetNumber( at, a.Length ); return 1;
			case PicassoFxLibrary.ColorField: m.SetColour( at, a.Colour.r, a.Colour.g, a.Colour.b, a.Colour.a ); return 1;
			case PicassoFxLibrary.Off: m.SetBool( at, a.Off ); return 1;
		}
		return -1;
	}

	int GetRecording( int at, PicassoFxRecording r, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Count: m.SetNumber( at, r.Count ); return 1;
			case PicassoFxLibrary.Width: m.SetNumber( at, r.Width ); return 1;
			case PicassoFxLibrary.Lifetime: m.SetNumber( at, r.Seconds ); return 1;
			case PicassoFxLibrary.ColorField: m.SetColour( at, r.Colour.r, r.Colour.g, r.Colour.b, r.Colour.a ); return 1;
			case PicassoFxLibrary.ColorEnd: m.SetColour( at, r.ColourEnd.r, r.ColourEnd.g, r.ColourEnd.b, r.ColourEnd.a ); return 1;
			case PicassoFxLibrary.Off: m.SetBool( at, r.Off ); return 1;
			case PicassoFxLibrary.JointField: m.SetChoice( at, r.Joint >= 0 ? r.Joint : m.Effect.JointId, PicassoFxLibrary.ChoiceJoint ); return 1;
		}
		return -1;
	}

	/// <summary>Sets a member of an arc or a recording.</summary>
	public int Set( object o, int member, int v )
	{
		var arc = o as PicassoFxArc;
		if ( arc is not null ) return SetArc( arc, member, v );
		var rec = o as PicassoFxRecording;
		if ( rec is not null ) return SetRecording( rec, member, v );
		return -1;
	}

	int SetArc( PicassoFxArc a, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.From: return End( a, false, v, "Lightning's From" ) ? 1 : 0;
			case PicassoFxLibrary.To: return End( a, true, v, "Lightning's To" ) ? 1 : 0;
			case PicassoFxLibrary.ColorField:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "Lightning's colour" ) ) return 0;
				a.Colour = Colour( v );
				return 1;
			case PicassoFxLibrary.Off:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Off" ) ) return 0;
				a.Off = m.X[v] != 0;
				return 1;
			case PicassoFxExtraNames.Segments:
			case PicassoFxExtraNames.Branches:
			case PicassoFxLibrary.Width:
			case PicassoFxExtraNames.Jitter:
			case PicassoFxLibrary.Every:
			case PicassoFxLibrary.Seed:
			{
				if ( !m.IsNumber( v, "It" ) ) return 0;
				var n = Finite( m.X[v] );
				if ( member == PicassoFxExtraNames.Segments ) a.SetSegments( n );
				else if ( member == PicassoFxExtraNames.Branches ) a.SetBranches( n );
				else if ( member == PicassoFxLibrary.Width ) a.SetWidth( n );
				else if ( member == PicassoFxExtraNames.Jitter ) a.SetJitter( n );
				else if ( member == PicassoFxLibrary.Every ) a.SetEvery( n );
				else a.SetSeed( n );
				return 1;
			}
		}
		return -1;
	}

	int SetRecording( PicassoFxRecording r, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Width:
				if ( !m.IsNumber( v, "A recording's Width" ) ) return 0;
				r.SetWidth( Finite( m.X[v] ) );
				return 1;
			case PicassoFxLibrary.Lifetime:
				if ( !m.IsNumber( v, "A recording's Lifetime" ) ) return 0;
				r.SetSeconds( Finite( m.X[v] ) );
				return 1;
			case PicassoFxLibrary.ColorField:
			case PicassoFxLibrary.ColorEnd:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "A recording's colour" ) ) return 0;
				if ( member == PicassoFxLibrary.ColorField ) r.Colour = Colour( v );
				else
				{
					r.ColourEnd = Colour( v );
					r.HasColourEnd = true;
				}
				return 1;
			case PicassoFxLibrary.Off:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Off" ) ) return 0;
				r.Off = m.X[v] != 0;
				return 1;
		}
		return -1;
	}

	// ---- Methods

	/// <summary><c>rec.Along( share )</c>: the place that share of the way along the recording (0 where its joint is now, 1 its oldest point).</summary>
	public int Method( int at, object o, int method, int count )
	{
		if ( method != PicassoFxExtraNames.Along ) return -1;
		var m = _m;
		var rec = o as PicassoFxRecording;
		if ( rec is null ) return m.Fail( $"A {m.Show( at )} has no Along: a recording (Trail.Record) has" ) ? 1 : 0;
		if ( !m.IsNumber( at + 1, "Along's share" ) ) return 0;
		var place = rec.Along( Finite( m.X[at + 1] ) );
		m.SetVector( at, place.x, place.y, place.z );
		return 1;
	}

	Color Colour( int v ) => PicassoFxLayer.CleanColour( new Color( (float)_m.X[v], (float)_m.Y[v], (float)_m.Z[v], (float)_m.W[v] ) );

	static float Finite( double v ) => double.IsFinite( v ) ? (float)Math.Clamp( v, -1000000.0, 1000000.0 ) : 0f;
}
