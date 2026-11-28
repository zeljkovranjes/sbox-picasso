/// <summary>
/// The effect-code additions of batch 4 on the machine's registers, for <see cref="PicassoFxExtras"/>: the functions
/// <c>Signal</c> and <c>Param</c>; the inputs <c>Look</c> (<c>Look.Palette( i )</c>, <c>Look.PaletteCount</c>),
/// <c>World</c> (<c>World.Light</c>) and <c>Debug</c> (<c>Debug.Show</c>); and the layer fields <c>FadeNear</c>,
/// <c>FadeFar</c>, <c>Occlude</c>. Each member call returns 1 done, 0 failed (the machine's fault is set) or -1 not one
/// of these. Everything is held to its caps here (<see cref="PicassoFxCaps"/>).
/// </summary>
public sealed class PicassoFxReactCalls
{
	PicassoFxMachine _m;
	PicassoFxExtras _x;
	PicassoFxSignals _ownSignals = new PicassoFxSignals();

	public PicassoFxReactCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
		Signals = _ownSignals;
	}

	/// <summary>The wearer's signals, shared by all their effects (whoever runs the effect sets it; its own until then).</summary>
	public PicassoFxSignals Signals { get; set; }

	/// <summary>This effect's id among the wearer's (its own signals aren't heard back), and how deep the signal being handled is (-1 outside <c>OnSignal</c>).</summary>
	public int SignalFrom { get; set; }
	public int HandlingDepth { get; set; } = -1;

	/// <summary>The wearer's knobs and overrides (<c>Param</c>).</summary>
	public PicassoFxParams Params { get; private set; } = new PicassoFxParams();

	/// <summary>The wearer's outfit colours (<c>Look</c>), filled by whoever runs the effect.</summary>
	public PicassoFxPalette Palette { get; private set; } = new PicassoFxPalette();

	/// <summary>The light level and what else <c>World</c> reads, filled by whoever runs the effect.</summary>
	public PicassoFxSurroundings World { get; private set; } = new PicassoFxSurroundings();

	/// <summary>The authoring overlay's switch (<c>Debug.Show</c>).</summary>
	public PicassoFxDebug Debug { get; private set; } = new PicassoFxDebug();

	/// <summary>The input <paramref name="input"/> of batch 4, or false.</summary>
	public bool Input( int at, int input )
	{
		if ( input == PicassoFxExtraNames.InputLook ) _m.SetObject( at, PicassoFxOps.KindObject, Palette );
		else if ( input == PicassoFxExtraNames.InputWorld ) _m.SetObject( at, PicassoFxOps.KindObject, World );
		else if ( input == PicassoFxExtraNames.InputDebug ) _m.SetObject( at, PicassoFxOps.KindObject, Debug );
		else return false;
		return true;
	}

	/// <summary>A library function of batch 4; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		var m = _m;
		switch ( id )
		{
			case PicassoFxExtraNames.SignalFunction:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Signal's name" ) ) return 0;
				var name = (string)m.O[first];
				var depth = HandlingDepth < 0 ? 0 : HandlingDepth + 1;
				if ( !Signals.Send( name, SignalFrom, depth ) && depth <= PicassoFxCaps.SignalMostDepth )
					_x.Say( $"At most {PicassoFxCaps.SignalsPerFrame} signals a frame: this one is dropped." );
				m.SetNil( first );
				return 1;
			}
			case PicassoFxExtraNames.ParamFunction:
				return MakeParam( first, count ) ? 1 : 0;
		}
		return -1;
	}

	// Param( name, number[, least, most] ), Param( name, colour ), Param( name, bool ), Param( name, word, word, word... )
	bool MakeParam( int first, int count )
	{
		var m = _m;
		if ( !m.IsKind( first, PicassoFxOps.KindText, "A param's name" ) ) return false;
		var name = (string)m.O[first];
		if ( !PicassoFxParams.NameFits( name ) ) return m.Fail( $"A param's name is 1 to {PicassoFxCaps.ParamNameMostLength} letters, digits and spaces" );
		var p = new PicassoFxParam();
		p.Name = name;
		var v = first + 1;
		int kind = m.K[v];
		if ( kind == PicassoFxOps.KindNumber )
		{
			if ( count != 2 && count != 4 ) return m.Fail( "A number param takes a default, or a default and its least and most: Param( \"Size\", 2, 0.5, 4 )" );
			var d = Finite( m.X[v] );
			if ( count == 4 && (!m.IsNumber( v + 1, "A param's least" ) || !m.IsNumber( v + 2, "A param's most" )) ) return false;
			var least = count == 4 ? Finite( m.X[v + 1] ) : MathF.Min( 0f, d * 2f );
			var most = count == 4 ? Finite( m.X[v + 2] ) : MathF.Max( 1f, d * 2f );
			if ( !(most > least) ) return m.Fail( "A param's most must be more than its least" );
			p.Kind = PicassoFxParam.KindNumber;
			p.Least = least;
			p.Most = most;
			p.DefaultX = Math.Clamp( d, least, most );
		}
		else if ( kind == PicassoFxOps.KindColour )
		{
			if ( count != 2 ) return m.Fail( "A colour param takes its default only: Param( \"Colour\", Color.Cyan )" );
			p.Kind = PicassoFxParam.KindColour;
			p.DefaultX = Channel( m.X[v] );
			p.DefaultY = Channel( m.Y[v] );
			p.DefaultZ = Channel( m.Z[v] );
			p.DefaultW = Channel( m.W[v] );
		}
		else if ( kind == PicassoFxOps.KindBool )
		{
			if ( count != 2 ) return m.Fail( "A toggle param takes its default only: Param( \"Glow\", true )" );
			p.Kind = PicassoFxParam.KindBool;
			p.DefaultX = m.X[v] != 0 ? 1f : 0f;
		}
		else if ( kind == PicassoFxOps.KindText )
		{
			if ( count < 3 || count - 2 > PicassoFxCaps.ParamChoicesMost ) return m.Fail( $"A choice param takes its default and 1 to {PicassoFxCaps.ParamChoicesMost} words: Param( \"Shape\", \"Ring\", \"Ring\", \"Star\" )" );
			p.Kind = PicassoFxParam.KindChoice;
			for ( int i = v + 1; i < first + count; i++ )
			{
				if ( !m.IsKind( i, PicassoFxOps.KindText, "A choice param's word" ) ) return false;
				var word = (string)m.O[i];
				if ( !PicassoFxParams.ValueFits( word ) ) return m.Fail( $"A choice param's word is 1 to {PicassoFxCaps.ParamValueMostLength} characters, without ; or =" );
				if ( !p.Choices.Contains( word ) ) p.Choices.Add( word );
			}
			var picked = p.Choices.IndexOf( (string)m.O[v] );
			p.DefaultX = picked < 0 ? 0 : picked;
		}
		else return m.Fail( "A param's default is a number, a colour, true or false, or a word followed by its choices" );

		p.Reset();
		var known = Params.Declare( p );
		if ( known is null )
		{
			_x.Say( Params.Declared.Count >= PicassoFxCaps.ParamsPerEffect
				? $"An effect has {PicassoFxCaps.ParamsPerEffect} params at most: \"{name}\" keeps its default."
				: $"The param \"{name}\" is declared twice, differently: the second keeps its default." );
			known = p;
		}
		Put( first, known );
		return true;
	}

	// A param's value into register at, as its kind
	void Put( int at, PicassoFxParam p )
	{
		var m = _m;
		if ( p.Kind == PicassoFxParam.KindNumber ) m.SetNumber( at, p.X );
		else if ( p.Kind == PicassoFxParam.KindColour ) m.SetColour( at, p.X, p.Y, p.Z, p.W );
		else if ( p.Kind == PicassoFxParam.KindBool ) m.SetBool( at, p.X >= 0.5f );
		else
		{
			var index = (int)p.X;
			m.SetObject( at, PicassoFxOps.KindText, index >= 0 && index < p.Choices.Count ? p.Choices[index] : "" );
		}
	}

	// ---- Members

	/// <summary><c>Look.PaletteCount</c>, <c>World.Light</c>, <c>Debug.Show</c>.</summary>
	public int Get( int at, object o, int member )
	{
		var m = _m;
		var palette = o as PicassoFxPalette;
		if ( palette is not null && member == PicassoFxExtraNames.PaletteCount )
		{
			m.SetNumber( at, palette.Count );
			return 1;
		}
		var world = o as PicassoFxSurroundings;
		if ( world is not null && member == PicassoFxExtraNames.LightLevel )
		{
			world.Wanted = true;
			m.SetNumber( at, world.Light );
			return 1;
		}
		var debug = o as PicassoFxDebug;
		if ( debug is not null && member == PicassoFxExtraNames.DebugShow )
		{
			m.SetBool( at, debug.Show );
			return 1;
		}
		return -1;
	}

	/// <summary><c>Debug.Show = true</c>.</summary>
	public int Set( object o, int member, int v )
	{
		if ( !(o is PicassoFxDebug) || member != PicassoFxExtraNames.DebugShow ) return -1;
		if ( !_m.IsKind( v, PicassoFxOps.KindBool, "Debug.Show" ) ) return 0;
		Debug.Show = _m.X[v] != 0;
		return 1;
	}

	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.FadeNear: m.SetNumber( at, e.FadeNear ); return 1;
			case PicassoFxExtraNames.FadeFar: m.SetNumber( at, e.FadeFar ); return 1;
			case PicassoFxExtraNames.Occlude: m.SetBool( at, e.Occlude ); return 1;
		}
		return -1;
	}

	public int SetLayer( PicassoFxLayer l, int member, int v )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.FadeNear:
			case PicassoFxExtraNames.FadeFar:
			{
				if ( !m.IsNumber( v, member == PicassoFxExtraNames.FadeNear ? "FadeNear" : "FadeFar" ) ) return 0;
				var d = Math.Clamp( Finite( m.X[v] ), 0f, PicassoFxCaps.FadeMostDistance );
				if ( member == PicassoFxExtraNames.FadeNear ) e.FadeNear = d;
				else e.FadeFar = d;
				return 1;
			}
			case PicassoFxExtraNames.Occlude:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Occlude" ) ) return 0;
				e.Occlude = m.X[v] != 0;
				return 1;
		}
		return -1;
	}

	// ---- Methods

	/// <summary><c>Look.Palette( i )</c>: the i-th outfit colour (wrapping round), white when there is none.</summary>
	public int Method( int at, object o, int method, int count )
	{
		if ( method != PicassoFxExtraNames.PaletteMethod ) return -1;
		var m = _m;
		var palette = o as PicassoFxPalette;
		if ( palette is null ) return m.Fail( $"A {m.Show( at )} has no Palette( i ): Look has" ) ? 1 : 0;
		if ( !m.IsNumber( at + 1, "Palette's index" ) ) return 0;
		var x = m.X[at + 1];
		var i = double.IsFinite( x ) ? (int)Math.Floor( Math.Clamp( x, -1000.0, 1000.0 ) ) : 0;
		if ( palette.Count == 0 ) m.SetColour( at, 1, 1, 1, 1 );
		else m.SetColour( at, palette.R( i ), palette.G( i ), palette.B( i ), 1 );
		return 1;
	}

	static float Finite( double v ) => double.IsFinite( v ) ? (float)Math.Clamp( v, -1000000.0, 1000000.0 ) : 0f;
	static float Channel( double v ) => double.IsFinite( v ) ? (float)Math.Clamp( v, 0.0, 1.0 ) : 0f;
}
