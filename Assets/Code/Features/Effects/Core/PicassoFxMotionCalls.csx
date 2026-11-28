/// <summary>
/// The effect-code additions of batch 2 on the machine's registers, for <see cref="PicassoFxExtras"/>: the functions
/// <c>Text</c>, <c>Chain</c>, <c>After</c>, <c>Every</c>, <c>Sequence</c> and <c>Random.*</c>; layer fields for
/// trails, connecting lines, paths and texts; members of chains, timers, sequences and <c>Players</c>; and the methods
/// <c>Cancel</c>, <c>Then</c>, <c>Start</c>, <c>Near</c>. Each member call returns 1 done, 0 failed (the machine's
/// fault is set) or -1 not one of these. Everything is held to its caps here (<see cref="PicassoFxCaps"/>).
/// </summary>
public sealed class PicassoFxMotionCalls
{
	PicassoFxMachine _m;
	PicassoFxExtras _x;
	PicassoFxShapeGeometry _geometry = new PicassoFxShapeGeometry();

	public PicassoFxMotionCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
	}

	/// <summary>A library function of batch 2; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		switch ( id )
		{
			case PicassoFxExtraNames.TextFunction: return Done( PopText( first, count ) );
			case PicassoFxExtraNames.ChainFunction: return Done( MakeChain( first ) );
			case PicassoFxExtraNames.After:
			case PicassoFxExtraNames.EveryFunction: return Done( StartTimer( id, first ) );
			case PicassoFxExtraNames.SequenceFunction:
				_m.SetObject( first, PicassoFxOps.KindObject, new PicassoFxSequence() );
				return 1;
			case PicassoFxExtraNames.RandomNext:
				_m.SetNumber( first, _x.Random.Next() );
				return 1;
			case PicassoFxExtraNames.RandomRange:
				if ( !_m.IsNumber( first, "Random.Range's start" ) || !_m.IsNumber( first + 1, "Random.Range's end" ) ) return 0;
				_m.SetNumber( first, _x.Random.Range( Finite( _m.X[first] ), Finite( _m.X[first + 1] ) ) );
				return 1;
			case PicassoFxExtraNames.RandomSeed:
				if ( !_m.IsNumber( first, "Random.Seed's number" ) ) return 0;
				_x.Random.Seed( _m.X[first] );
				_m.SetNil( first );
				return 1;
		}
		return -1;
	}

	static int Done( bool ok ) => ok ? 1 : 0;

	// Text( text, place[, size[, colour[, seconds]]] ): a text popped at a place, rising and fading
	bool PopText( int first, int count )
	{
		var m = _m;
		var text = TextOf( first, "Text's words" );
		if ( text is null ) return false;
		if ( !m.IsKind( first + 1, PicassoFxOps.KindVector, "Text's place" ) ) return false;
		if ( count > 2 && !m.IsNumber( first + 2, "Text's size" ) ) return false;
		if ( count > 3 && !m.IsKind( first + 3, PicassoFxOps.KindColour, "Text's colour" ) ) return false;
		if ( count > 4 && !m.IsNumber( first + 4, "Text's seconds" ) ) return false;
		var at = new Vector3( Finite( m.X[first + 1] ), Finite( m.Y[first + 1] ), Finite( m.Z[first + 1] ) );
		float size = count > 2 ? Finite( m.X[first + 2] ) : 4f;
		Color colour = new Color( 1f, 1f, 1f, 1f );
		if ( count > 3 ) colour = new Color( (float)m.X[first + 3], (float)m.Y[first + 3], (float)m.Z[first + 3], (float)m.W[first + 3] );
		float seconds = count > 4 ? Finite( m.X[first + 4] ) : 1.5f;
		m.SetNil( first );
		// Only near the wearer, as every place an effect makes
		if ( !PicassoFxCaps.Within( at, m.Effect.Anchor, PicassoFxCaps.MostReach + PicassoFxCaps.MostFromBody ) ) return true;
		_x.Texts.Pop( PicassoFxTextGate.Clean( text ), at, colour, size, seconds );
		return true;
	}

	// A text, or a number written as text ("3", "2.5")
	string TextOf( int at, string what )
	{
		var m = _m;
		if ( m.K[at] == PicassoFxOps.KindText ) return (string)m.O[at];
		if ( m.K[at] == PicassoFxOps.KindNumber ) return Number( m.X[at] );
		m.Fail( $"{what} must be a text or a number, not a {m.KindName( m.K[at] )}" );
		return null;
	}

	static string Number( double value )
	{
		if ( !double.IsFinite( value ) ) return "0";
		value = Math.Clamp( value, -999999999.0, 999999999.0 );
		// Whole numbers as they are, others to two places, always with a full stop
		long hundredths = (long)Math.Round( Math.Abs( value ) * 100.0 );
		string sign = value < 0 && hundredths > 0 ? "-" : "";
		long whole = hundredths / 100;
		long part = hundredths % 100;
		if ( part == 0 ) return sign + whole;
		return sign + whole + "." + (part < 10 ? "0" + part : (part % 10 == 0 ? (part / 10).ToString() : part.ToString()));
	}

	// Chain( joint, segments, length ): a spring chain hanging from a body joint, 4 an effect
	bool MakeChain( int first )
	{
		var m = _m;
		if ( !(m.K[first] == PicassoFxOps.KindChoice && (int)m.Y[first] == PicassoFxLibrary.ChoiceJoint) || PicassoFxAnchors.Is( (int)m.X[first] ) ) return m.Fail( "Chain's first value is a joint of the body (Joint.Hips, ...)" );
		if ( !m.IsNumber( first + 1, "Chain's segments" ) || !m.IsNumber( first + 2, "Chain's length" ) ) return false;
		if ( _x.Chains.Count >= PicassoFxCaps.ChainsPerEffect ) return m.Fail( $"An effect has at most {PicassoFxCaps.ChainsPerEffect} chains" );
		var chain = new PicassoFxChain();
		chain.Index = _x.Chains.Count;
		chain.Joint = (int)m.X[first];
		chain.SetSegments( Finite( m.X[first + 1] ) );
		chain.SetLength( Finite( m.X[first + 2] ) );
		_x.Chains.Add( chain );
		m.SetObject( first, PicassoFxOps.KindObject, chain );
		return true;
	}

	// After( seconds, F ) / Every( seconds, F ): F takes no arguments; past the cap the timer never runs (and says so)
	bool StartTimer( int id, int first )
	{
		var m = _m;
		if ( !m.IsNumber( first, id == PicassoFxExtraNames.After ? "After's seconds" : "Every's seconds" ) ) return false;
		var function = FunctionOf( first + 1, id == PicassoFxExtraNames.After ? "After" : "Every" );
		if ( function < 0 ) return false;
		int kind = PicassoFxTimers.KindEvery;
		if ( id == PicassoFxExtraNames.After ) kind = PicassoFxTimers.KindAfter;
		var timer = _x.Timers.Start( kind, m.Effect.T, Finite( m.X[first] ), function );
		if ( timer is null )
		{
			_x.Say( $"An effect has at most {PicassoFxCaps.TimersPerRun} timers waiting: this one won't run." );
			timer = new PicassoFxTimer();
		}
		m.SetObject( first, PicassoFxOps.KindObject, timer );
		return true;
	}

	int FunctionOf( int at, string what )
	{
		var m = _m;
		if ( !m.IsKind( at, PicassoFxOps.KindFunction, $"{what}'s function" ) ) return -1;
		var function = (int)m.X[at];
		if ( m.Program.FunctionArguments[function] != 0 )
		{
			m.Fail( $"{what}'s function takes no arguments: void Name() {{ ... }}" );
			return -1;
		}
		return function;
	}

	// ---- Members

	/// <summary>A member of a chain, timer, sequence, <c>Players</c>, or a batch 2 field of a layer.</summary>
	public int Get( int at, object o, int member )
	{
		var m = _m;
		if ( o is PicassoFxChain chain ) return GetChain( at, chain, member );
		if ( o is PicassoFxTimer timer )
		{
			if ( member != PicassoFxExtraNames.Running ) return -1;
			m.SetBool( at, _x.Timers.IsRunning( timer ) );
			return 1;
		}
		if ( o is PicassoFxSequence sequence )
		{
			if ( member == PicassoFxExtraNames.Running ) m.SetBool( at, _x.Timers.IsRunning( sequence.Timer ) );
			else if ( member == PicassoFxExtraNames.Loop ) m.SetBool( at, sequence.Loop );
			else if ( member == PicassoFxLibrary.Count ) m.SetNumber( at, sequence.Count );
			else return -1;
			return 1;
		}
		if ( o is PicassoFxCrowd crowd )
		{
			if ( member == PicassoFxExtraNames.Nearest ) m.SetNumber( at, crowd.Nearest );
			else if ( member == PicassoFxExtraNames.NearestDirection )
			{
				Vector3 way = crowd.NearestDirection;
				m.SetVector( at, way.x, way.y, way.z );
			}
			else return -1;
			return 1;
		}
		return -1;
	}

	int GetChain( int at, PicassoFxChain c, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxExtraNames.Tip: m.SetChoice( at, c.Tip, PicassoFxLibrary.ChoiceJoint ); return 1;
			case PicassoFxExtraNames.End:
			{
				Vector3 end = c.End;
				m.SetVector( at, end.x, end.y, end.z );
				return 1;
			}
			case PicassoFxLibrary.JointField: m.SetChoice( at, c.Joint, PicassoFxLibrary.ChoiceJoint ); return 1;
			case PicassoFxExtraNames.Segments: m.SetNumber( at, c.Segments ); return 1;
			case PicassoFxLibrary.Length: m.SetNumber( at, c.Length ); return 1;
			case PicassoFxExtraNames.Stiffness: m.SetNumber( at, c.Stiffness ); return 1;
			case PicassoFxExtraNames.Damping: m.SetNumber( at, c.Damping ); return 1;
			case PicassoFxLibrary.Gravity: m.SetNumber( at, c.Gravity ); return 1;
			case PicassoFxLibrary.Width: m.SetNumber( at, c.Width ); return 1;
			case PicassoFxExtraNames.WidthEnd: m.SetNumber( at, c.WidthEnd ); return 1;
			case PicassoFxLibrary.ColorField: m.SetColour( at, c.Colour.r, c.Colour.g, c.Colour.b, c.Colour.a ); return 1;
			case PicassoFxLibrary.ColorEnd: m.SetColour( at, c.ColourEnd.r, c.ColourEnd.g, c.ColourEnd.b, c.ColourEnd.a ); return 1;
			case PicassoFxLibrary.Off: m.SetBool( at, c.Off ); return 1;
			case PicassoFxLibrary.Direction: m.SetVector( at, c.Direction.x, c.Direction.y, c.Direction.z ); return 1;
		}
		return -1;
	}

	/// <summary>Sets a member of a chain or a sequence.</summary>
	public int Set( object o, int member, int v )
	{
		var m = _m;
		if ( o is PicassoFxSequence sequence )
		{
			if ( member != PicassoFxExtraNames.Loop ) return -1;
			if ( !m.IsKind( v, PicassoFxOps.KindBool, "Loop" ) ) return 0;
			sequence.Loop = m.X[v] != 0;
			return 1;
		}
		var c = o as PicassoFxChain;
		if ( c is null ) return -1;
		switch ( member )
		{
			case PicassoFxLibrary.ColorField:
			case PicassoFxLibrary.ColorEnd:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "A chain's colour" ) ) return 0;
				var colour = PicassoFxLayer.CleanColour( new Color( (float)m.X[v], (float)m.Y[v], (float)m.Z[v], (float)m.W[v] ) );
				if ( member == PicassoFxLibrary.ColorField ) c.Colour = colour;
				else c.ColourEnd = colour;
				return 1;
			}
			case PicassoFxLibrary.Off:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Off" ) ) return 0;
				c.Off = m.X[v] != 0;
				return 1;
			case PicassoFxLibrary.Direction:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "A chain's Direction" ) ) return 0;
				c.SetDirection( new Vector3( Finite( m.X[v] ), Finite( m.Y[v] ), Finite( m.Z[v] ) ) );
				return 1;
			case PicassoFxExtraNames.Segments:
			case PicassoFxLibrary.Length:
			case PicassoFxExtraNames.Stiffness:
			case PicassoFxExtraNames.Damping:
			case PicassoFxLibrary.Gravity:
			case PicassoFxLibrary.Width:
			case PicassoFxExtraNames.WidthEnd:
			{
				if ( !m.IsNumber( v, "It" ) ) return 0;
				var n = Finite( m.X[v] );
				if ( member == PicassoFxExtraNames.Segments ) c.SetSegments( n );
				else if ( member == PicassoFxLibrary.Length ) c.SetLength( n );
				else if ( member == PicassoFxExtraNames.Stiffness ) c.SetStiffness( n );
				else if ( member == PicassoFxExtraNames.Damping ) c.SetDamping( n );
				else if ( member == PicassoFxLibrary.Gravity ) c.SetGravity( n );
				else if ( member == PicassoFxLibrary.Width ) c.SetWidth( n );
				else c.SetWidthEnd( n );
				return 1;
			}
		}
		return -1;
	}

	/// <summary>A batch 2 field of a layer.</summary>
	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.TrailField: m.SetNumber( at, e.Trail ); return 1;
			case PicassoFxExtraNames.Connect: m.SetNumber( at, e.Connect ); return 1;
			case PicassoFxExtraNames.PathSpeed: m.SetNumber( at, e.PathSpeed ); return 1;
			case PicassoFxExtraNames.PathOffset: m.SetNumber( at, e.PathOffset ); return 1;
			case PicassoFxExtraNames.TextField: m.SetObject( at, PicassoFxOps.KindText, e.Text ); return 1;
			case PicassoFxExtraNames.PathField:
				if ( e.Path is null ) return m.Fail( "This layer has no Path yet" ) ? 1 : 0;
				m.SetNumber( at, e.Path.Count );
				return 1;
		}
		return -1;
	}

	public int SetLayer( PicassoFxLayer l, int member, int v )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.TextField:
			{
				var text = TextOf( v, "Text" );
				if ( text is null ) return 0;
				e.Text = PicassoFxTextGate.Clean( text );
				return 1;
			}
			case PicassoFxExtraNames.PathField: return SetPath( l, v );
			case PicassoFxExtraNames.TrailField:
			case PicassoFxExtraNames.Connect:
			case PicassoFxExtraNames.PathSpeed:
			case PicassoFxExtraNames.PathOffset:
			{
				if ( !m.IsNumber( v, "It" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers' sprites have trails, lines and paths" ) ? 1 : 0;
				var n = Finite( m.X[v] );
				if ( member == PicassoFxExtraNames.TrailField ) e.SetTrail( n );
				else if ( member == PicassoFxExtraNames.Connect ) e.SetConnect( n );
				else if ( member == PicassoFxExtraNames.PathSpeed ) e.SetPathSpeed( n );
				else e.SetPathOffset( n );
				return 1;
			}
		}
		return -1;
	}

	// layer.Path = a shape (its outline, in Spread units) or a list of Vector3 (inches); nil takes it off
	int SetPath( PicassoFxLayer l, int v )
	{
		var m = _m;
		if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers' sprites ride a path" ) ? 1 : 0;
		if ( m.K[v] == PicassoFxOps.KindNil )
		{
			l.Extras.Path = null;
			return 1;
		}
		var path = new PicassoFxPath();
		PicassoFxShape shape = m.K[v] == PicassoFxOps.KindObject ? m.O[v] as PicassoFxShape : null;
		if ( shape is not null )
		{
			if ( !path.FromShape( shape, _geometry ) ) return m.Fail( "That shape has no outline to ride" ) ? 1 : 0;
		}
		else if ( m.K[v] == PicassoFxOps.KindList )
		{
			var list = (PicassoFxList)m.O[v];
			path.Begin();
			for ( int i = 0; i < list.Count && i < PicassoFxCaps.PathMostPoints; i++ )
			{
				if ( list.K[i] != PicassoFxOps.KindVector ) return m.Fail( "A path's list holds places (Vector3)" ) ? 1 : 0;
				path.Add( (float)list.X[i], (float)list.Y[i], (float)list.Z[i] );
			}
			if ( path.Count < 2 ) return m.Fail( "A path needs two places at least" ) ? 1 : 0;
		}
		// Batch 6: a recording (Trail.Record) is ridden on a path of the layer's own, refilled each frame
		else if ( m.K[v] == PicassoFxOps.KindObject && _x.Rig.Ride( l, m.O[v] ) ) return 1;
		else return m.Fail( "Path takes a shape (Shapes.Heart), a list of places (new[] { a, b, c }) or a recording (Trail.Record)" ) ? 1 : 0;
		l.Extras.Path = path;
		return 1;
	}

	// ---- Methods

	public int Method( int at, object o, int method, int count )
	{
		var m = _m;
		var a = at + 1;
		switch ( method )
		{
			case PicassoFxExtraNames.Cancel:
			{
				var timer = o as PicassoFxTimer;
				var running = o as PicassoFxSequence;
				if ( timer is not null ) _x.Timers.Cancel( timer );
				else if ( running is not null ) _x.Timers.Cancel( running.Timer );
				else return m.Fail( $"A {m.Show( at )} has no Cancel: a timer or a sequence has" ) ? 1 : 0;
				m.SetNil( at );
				return 1;
			}
			case PicassoFxExtraNames.Then:
			{
				var s = o as PicassoFxSequence;
				if ( s is null ) return m.Fail( $"A {m.Show( at )} has no Then: a Sequence() has" ) ? 1 : 0;
				if ( !m.IsNumber( a, "Then's seconds" ) ) return 0;
				var function = FunctionOf( a + 1, "Then" );
				if ( function < 0 ) return 0;
				if ( !s.Then( Finite( m.X[a] ), function ) ) _x.Say( $"A sequence has at most {PicassoFxCaps.SequenceMostSteps} steps: the rest are left out." );
				m.SetObject( at, PicassoFxOps.KindObject, s );
				return 1;
			}
			case PicassoFxExtraNames.Start:
			{
				var s = o as PicassoFxSequence;
				if ( s is null ) return m.Fail( $"A {m.Show( at )} has no Start: a Sequence() has" ) ? 1 : 0;
				if ( !_x.Timers.StartSequence( s, m.Effect.T ) && s.Count > 0 ) _x.Say( $"An effect has at most {PicassoFxCaps.TimersPerRun} timers waiting: this sequence won't run." );
				m.SetNil( at );
				return 1;
			}
			case PicassoFxExtraNames.Near:
			{
				var crowd = o as PicassoFxCrowd;
				if ( crowd is null ) return m.Fail( $"A {m.Show( at )} has no Near: Players has" ) ? 1 : 0;
				if ( !m.IsNumber( a, "Near's radius" ) ) return 0;
				m.SetNumber( at, crowd.Near( Finite( m.X[a] ) ) );
				return 1;
			}
		}
		return -1;
	}

	static float Finite( double value ) => double.IsFinite( value ) ? (float)Math.Clamp( value, -1e6, 1e6 ) : 0f;
}
