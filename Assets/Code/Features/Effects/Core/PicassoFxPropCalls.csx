/// <summary>
/// The scene-object additions on the machine's registers, for <see cref="PicassoFxExtras"/>: the input <c>Prop</c> (the
/// object an effect script runs on, <see cref="PicassoFxProp"/>) and its members <c>Color</c> (also <c>Tint</c>),
/// <c>Glow</c>, <c>Visible</c>, <c>Offset</c>, <c>Turn</c> and <c>Size</c>, read and written. A script run anywhere else
/// (on a character, in the editor's preview) gets a prop of its own that nothing draws, so the same script runs there
/// without a fault. Each member call returns 1 done, 0 failed (the machine's fault is set) or -1 not one of these.
/// </summary>
public sealed class PicassoFxPropCalls
{
	PicassoFxMachine _m;

	public PicassoFxPropCalls( PicassoFxMachine machine )
	{
		_m = machine;
	}

	/// <summary>The object's prop (set by whoever runs the effect on a scene object before it is built); a loose one otherwise.</summary>
	public PicassoFxProp Prop { get; set; } = new PicassoFxProp();

	/// <summary>What a thing of these is called in messages and <c>Print</c>; null when it isn't one.</summary>
	public static string Show( object o ) => o is PicassoFxProp ? "Prop" : null;

	/// <summary>The input <c>Prop</c>, or false.</summary>
	public bool Input( int at, int input )
	{
		if ( input != PicassoFxExtraNames.InputProp ) return false;
		_m.SetObject( at, PicassoFxOps.KindObject, Prop );
		return true;
	}

	public int Get( int at, object o, int member )
	{
		var p = o as PicassoFxProp;
		if ( p is null ) return -1;
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.ColorField:
			case PicassoFxExtraNames.Tint:
				m.SetColour( at, p.Colour.r, p.Colour.g, p.Colour.b, 1 );
				return 1;
			case PicassoFxExtraNames.Glow: m.SetNumber( at, p.Glow ); return 1;
			case PicassoFxExtraNames.Visible: m.SetBool( at, p.Visible ); return 1;
			case PicassoFxLibrary.Offset: m.SetVector( at, p.Offset.x, p.Offset.y, p.Offset.z ); return 1;
			case PicassoFxExtraNames.Turn: m.SetVector( at, p.Turn.x, p.Turn.y, p.Turn.z ); return 1;
			case PicassoFxLibrary.Size: m.SetNumber( at, p.Size ); return 1;
		}
		return -1;
	}

	public int Set( object o, int member, int v )
	{
		var p = o as PicassoFxProp;
		if ( p is null ) return -1;
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.ColorField:
			case PicassoFxExtraNames.Tint:
				if ( m.K[v] != PicassoFxOps.KindColour ) return m.Fail( "Prop.Color is a colour (Color.Red, Color.Parse( \"#ff8800\" ))" ) ? 1 : 0;
				p.SetColour( new Color( (float)m.X[v], (float)m.Y[v], (float)m.Z[v], 1f ) );
				return 1;
			case PicassoFxExtraNames.Glow:
				if ( !m.IsNumber( v, "Prop.Glow" ) ) return 0;
				p.SetGlow( (float)m.X[v] );
				return 1;
			case PicassoFxExtraNames.Visible:
				if ( m.K[v] != PicassoFxOps.KindBool ) return m.Fail( "Prop.Visible is true or false" ) ? 1 : 0;
				p.SetVisible( m.X[v] != 0.0 );
				return 1;
			case PicassoFxLibrary.Offset:
				if ( m.K[v] != PicassoFxOps.KindVector ) return m.Fail( "Prop.Offset is a Vector3 (inches: forward, left, up)" ) ? 1 : 0;
				p.SetOffset( new Vector3( (float)m.X[v], (float)m.Y[v], (float)m.Z[v] ) );
				return 1;
			case PicassoFxExtraNames.Turn:
				if ( m.K[v] != PicassoFxOps.KindVector ) return m.Fail( "Prop.Turn is a Vector3 of degrees (pitch, yaw, roll)" ) ? 1 : 0;
				p.SetTurn( new Vector3( (float)m.X[v], (float)m.Y[v], (float)m.Z[v] ) );
				return 1;
			case PicassoFxLibrary.Size:
				if ( !m.IsNumber( v, "Prop.Size" ) ) return 0;
				p.SetSize( (float)m.X[v] );
				return 1;
		}
		return m.Fail( "A prop's Color (or Tint), Glow, Visible, Offset, Turn and Size can be set" ) ? 1 : 0;
	}
}
