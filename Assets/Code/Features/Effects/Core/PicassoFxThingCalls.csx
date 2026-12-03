/// <summary>
/// The thing a script runs on, on the machine's registers, for <see cref="PicassoFxExtras"/>: the input <c>Thing</c>
/// (<see cref="PicassoFxThing"/>) with <c>Speed</c>, <c>Active</c>, <c>Kind</c>, <c>Height</c>, <c>Ground</c> and
/// <c>Alive</c> to read, and <c>EffectColor( colour )</c>, <c>EffectOn( on )</c>, <c>Do( action )</c> and
/// <c>Play( index, on )</c> to call; and the function <c>Effects.Play( preset[, seconds] )</c>. Each call returns 1
/// done, 0 failed (the machine's fault is set) or -1 not one of these. Engine-free.
/// </summary>
public sealed class PicassoFxThingCalls
{
	public const int InputThing = 159;
	public const int EffectsPlayFunction = 189;
	public const int Active = 291;
	public const int Height = 292;
	public const int Ground = 293;
	public const int Alive = 294;
	public const int EffectColor = 296;
	public const int EffectOn = 297;
	public const int Do = 299;
	public const int Play = 300;

	PicassoFxMachine _m;

	public PicassoFxThingCalls( PicassoFxMachine machine )
	{
		_m = machine;
	}

	/// <summary>The thing (set by whoever runs the script on one); a still one of no kind otherwise.</summary>
	public PicassoFxThing Thing { get; set; } = new PicassoFxThing();

	public static string Show( object o ) => o is PicassoFxThing ? "Thing" : null;

	public static void Add( PicassoFxLibrary library )
	{
		library.Inputs["Thing"] = InputThing;
		library.Property( "Active", Active );
		library.Property( "Height", Height );
		library.Property( "Ground", Ground );
		library.Property( "Alive", Alive );
		library.Method( "EffectColor", EffectColor, 1, 1 );
		library.Method( "EffectColour", EffectColor, 1, 1 );
		library.Method( "EffectOn", EffectOn, 1, 1 );
		library.Method( "Do", Do, 1, 1 );
		library.Method( "Play", Play, 2, 2 );
		library.Function( "Effects.Play", EffectsPlayFunction, 1, 2 );
		library.Namespaces.Add( "Effects" );
	}

	public bool Input( int at, int input )
	{
		if ( input != InputThing ) return false;
		_m.SetObject( at, PicassoFxOps.KindObject, Thing );
		return true;
	}

	public int Get( int at, object o, int member )
	{
		var t = o as PicassoFxThing;
		if ( t is null ) return -1;
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Speed: m.SetNumber( at, t.Speed ); return 1;
			case PicassoFxLibrary.Kind: m.SetObject( at, PicassoFxOps.KindText, t.Kind ); return 1;
			case Active: m.SetBool( at, t.Active ); return 1;
			case Height: m.SetNumber( at, t.Height ); return 1;
			case Ground: m.SetNumber( at, t.Ground ); return 1;
			case Alive: m.SetNumber( at, t.Alive ); return 1;
		}
		return -1;
	}

	public int Set( object o, int member, int v )
	{
		if ( !(o is PicassoFxThing) ) return -1;
		return _m.Fail( "A thing's Speed, Active, Kind, Height, Ground and Alive are read only: change it with EffectColor, EffectOn and Do" ) ? 1 : 0;
	}

	public int Method( int at, object o, int method, int count )
	{
		var t = o as PicassoFxThing;
		if ( t is null ) return -1;
		var m = _m;
		var a = at + 1;
		switch ( method )
		{
			case EffectColor:
			{
				if ( m.K[a] == PicassoFxOps.KindText && ((string)m.O[a]).Trim() == "" ) t.SetEffectColour( "" );
				else if ( m.K[a] == PicassoFxOps.KindColour ) t.SetEffectColour( Hex( m.X[a], m.Y[a], m.Z[a] ) );
				else return m.Fail( "Thing.EffectColor takes a colour (Color.Red), or \"\" for its own colours" ) ? 1 : 0;
				m.SetNil( at );
				return 1;
			}
			case EffectOn:
			{
				if ( m.K[a] != PicassoFxOps.KindBool ) return m.Fail( "Thing.EffectOn takes true or false" ) ? 1 : 0;
				t.SetEffectOn( m.X[a] != 0.0 );
				m.SetNil( at );
				return 1;
			}
			case Do:
			{
				if ( !m.IsKind( a, PicassoFxOps.KindText, "Thing.Do's action" ) ) return 0;
				t.Ask( (string)m.O[a] );
				m.SetNil( at );
				return 1;
			}
			case Play:
			{
				if ( !m.IsNumber( a, "Thing.Play's effect" ) ) return 0;
				if ( m.K[a + 1] != PicassoFxOps.KindBool ) return m.Fail( "Thing.Play( effect, on ) takes true or false" ) ? 1 : 0;
				t.SetPlaying( (int)m.X[a], m.X[a + 1] != 0.0 );
				m.SetNil( at );
				return 1;
			}
		}
		return -1;
	}

	/// <summary>Effects.Play( preset[, seconds] ): 1 done, 0 failed, -1 not this function.</summary>
	public int Call( int id, int first, int count )
	{
		if ( id != EffectsPlayFunction ) return -1;
		var m = _m;
		if ( !m.IsKind( first, PicassoFxOps.KindText, "Effects.Play's preset" ) ) return 0;
		if ( count > 1 && !m.IsNumber( first + 1, "Effects.Play's seconds" ) ) return 0;
		Thing.Play( (string)m.O[first], count > 1 ? (float)m.X[first + 1] : 2f );
		m.SetNil( first );
		return 1;
	}

	static string Hex( double r, double g, double b ) => "#" + Byte( r ) + Byte( g ) + Byte( b );

	static string Byte( double v )
	{
		var n = double.IsFinite( v ) ? (int)Math.Round( Math.Clamp( v, 0.0, 1.0 ) * 255.0 ) : 255;
		return n.ToString( "x2" );
	}
}
