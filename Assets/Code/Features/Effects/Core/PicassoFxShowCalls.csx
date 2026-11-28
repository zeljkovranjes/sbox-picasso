/// <summary>
/// The effect-code additions of batch 3 on the machine's registers, for <see cref="PicassoFxExtras"/>: the functions
/// <c>Beat.*</c> and <c>Pixels</c>; the layer fields <c>Mirror</c>, <c>Radial</c>, <c>Blend</c>, <c>Lights</c>; the
/// wearer's <c>Emote</c>, <c>AimPoint</c>, <c>AimDirection</c>; and the methods <c>shape.Morph</c>,
/// <c>Body.Dissolve</c>, <c>Body.Materialise</c>. Each member call returns 1 done, 0 failed (the machine's fault is
/// set) or -1 not one of these. Everything is held to its caps here (<see cref="PicassoFxCaps"/>).
/// </summary>
public sealed class PicassoFxShowCalls
{
	PicassoFxMachine _m;
	PicassoFxExtras _x;
	List<string> _pictures = new List<string>();
	List<PicassoFxPixels> _made = new List<PicassoFxPixels>();
	// The body overlay as the script had it before a dissolve took it over
	int _savedLook = PicassoFxOverlay.Off;
	float _savedAmount = 1f;
	bool _drove;

	public PicassoFxShowCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
	}

	/// <summary>The effect's beat (<c>Beat.*</c>, <c>OnBeat</c>).</summary>
	public PicassoFxBeat Beat { get; private set; } = new PicassoFxBeat();

	/// <summary>The body's dissolve (<c>Body.Dissolve</c>, <c>Body.Materialise</c>).</summary>
	public PicassoFxBodyFade Fade { get; private set; } = new PicassoFxBodyFade();

	public PicassoFxMorph Morph { get; private set; } = new PicassoFxMorph();

	/// <summary>A library function of batch 3; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		var m = _m;
		switch ( id )
		{
			case PicassoFxExtraNames.BeatTempo:
				if ( !m.IsNumber( first, "Beat.Tempo's beats a minute" ) ) return 0;
				Beat.SetTempo( (float)m.X[first] );
				m.SetNil( first );
				return 1;
			case PicassoFxExtraNames.BeatPhase:
				m.SetNumber( first, Beat.Phase( m.Effect.Clock ) );
				return 1;
			case PicassoFxExtraNames.BeatCount:
				m.SetNumber( first, Beat.Count( m.Effect.Clock ) );
				return 1;
			case PicassoFxExtraNames.PixelsFunction:
				return MakePixels( first, count ) ? 1 : 0;
		}
		return -1;
	}

	// Pixels( row, row, ... ): rows of text, one character a pixel; 4 different pictures an effect
	bool MakePixels( int first, int count )
	{
		var m = _m;
		var rows = new List<string>();
		for ( int i = 0; i < count; i++ )
		{
			if ( !m.IsKind( first + i, PicassoFxOps.KindText, "A row of Pixels" ) ) return false;
			rows.Add( (string)m.O[first + i] );
		}
		var pixels = new PicassoFxPixels();
		if ( !pixels.Read( rows ) ) return m.Fail( "Pixels has no pixel: use 0 to 9 and a to f for colours, . for clear" );
		var known = _pictures.IndexOf( pixels.Key );
		if ( known >= 0 ) pixels = _made[known];
		else if ( _pictures.Count >= PicassoFxCaps.PixelsPerEffect )
		{
			_x.Say( $"An effect makes {PicassoFxCaps.PixelsPerEffect} pixel pictures at most: this one shows the last." );
			pixels = _made[_made.Count - 1];
		}
		else
		{
			_pictures.Add( pixels.Key );
			_made.Add( pixels );
		}
		m.SetObject( first, PicassoFxOps.KindObject, pixels );
		return true;
	}

	// ---- Members

	/// <summary>The wearer's emote and aim.</summary>
	public int Get( int at, object o, int member )
	{
		var w = o as PicassoFxWearer;
		if ( w is null ) return -1;
		var m = _m;
		switch ( member )
		{
			case PicassoFxExtraNames.Emote: m.SetObject( at, PicassoFxOps.KindText, w.Emote ); return 1;
			case PicassoFxExtraNames.AimDirection: m.SetVector( at, w.AimDirection.x, w.AimDirection.y, w.AimDirection.z ); return 1;
			case PicassoFxExtraNames.AimPoint:
				w.WantsAim = true;
				m.SetVector( at, w.AimPoint.x, w.AimPoint.y, w.AimPoint.z );
				return 1;
		}
		return -1;
	}

	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		var e = l.Extras;
		switch ( member )
		{
			case PicassoFxExtraNames.MirrorField: m.SetBool( at, e.Mirror ); return 1;
			case PicassoFxExtraNames.Radial: m.SetNumber( at, e.Radial ); return 1;
			case PicassoFxExtraNames.Lights: m.SetNumber( at, e.Lights ); return 1;
			case PicassoFxExtraNames.BlendField:
				if ( e.Blend < 0 ) m.SetChoice( at, l.Solid ? PicassoFxExtraNames.BlendAlpha : PicassoFxExtraNames.BlendAdditive, PicassoFxExtraNames.ChoiceBlend );
				else m.SetChoice( at, e.Blend, PicassoFxExtraNames.ChoiceBlend );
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
			case PicassoFxExtraNames.MirrorField:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Mirror" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers' sprites are mirrored" ) ? 1 : 0;
				e.Mirror = m.X[v] != 0;
				return 1;
			case PicassoFxExtraNames.Radial:
			case PicassoFxExtraNames.Lights:
			{
				if ( !m.IsNumber( v, member == PicassoFxExtraNames.Radial ? "Radial" : "Lights" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers have radial copies and sprite lights" ) ? 1 : 0;
				var n = double.IsFinite( m.X[v] ) ? (int)Math.Round( Math.Clamp( m.X[v], 0.0, 100.0 ) ) : 0;
				if ( member == PicassoFxExtraNames.Radial ) e.Radial = Math.Clamp( n, 1, PicassoFxCaps.MostCopies );
				else e.Lights = Math.Clamp( n, 0, PicassoFxCaps.SpriteLightsPerLayer );
				return 1;
			}
			case PicassoFxExtraNames.BlendField:
				if ( !(m.K[v] == PicassoFxOps.KindChoice && (int)m.Y[v] == PicassoFxExtraNames.ChoiceBlend) ) return m.Fail( "Blend must be one of Blend.Additive, Blend.Alpha or Blend.Opaque" ) ? 1 : 0;
				if ( l.Kind != PicassoFxLayer.KindSprite && l.Kind != PicassoFxLayer.KindTrail ) return m.Fail( "Only sprite and trail layers blend" ) ? 1 : 0;
				e.Blend = (int)m.X[v];
				return 1;
		}
		return -1;
	}

	// ---- Methods

	public int Method( int at, object o, int method, int count )
	{
		var m = _m;
		var a = at + 1;
		switch ( method )
		{
			case PicassoFxExtraNames.Morph:
			{
				var target = o as PicassoFxShape;
				if ( target is null ) return m.Fail( $"A {m.Show( at )} has no Morph: a shape has" ) ? 1 : 0;
				PicassoFxShape from = m.K[a] == PicassoFxOps.KindObject ? m.O[a] as PicassoFxShape : null;
				PicassoFxShape to = m.K[a + 1] == PicassoFxOps.KindObject ? m.O[a + 1] as PicassoFxShape : null;
				if ( from is null || to is null ) return m.Fail( "Morph takes two shapes and how far between them: shape.Morph( Shapes.Circle, Shapes.Star5, 0.5 )" ) ? 1 : 0;
				if ( from.Id == target.Id || to.Id == target.Id ) return m.Fail( "Morph makes a shape from two others, not from itself" ) ? 1 : 0;
				if ( !m.IsNumber( a + 2, "Morph's amount" ) ) return 0;
				if ( !Morph.Build( target, from, to, (float)m.X[a + 2], m.Effect.T ) ) return m.Fail( "Morph's shapes need outlines" ) ? 1 : 0;
				m.SetObject( at, PicassoFxOps.KindObject, target );
				return 1;
			}
			case PicassoFxExtraNames.Dissolve:
			case PicassoFxExtraNames.Materialise:
			{
				if ( !(o is PicassoFxOverlay) ) return m.Fail( $"A {m.Show( at )} has no {(method == PicassoFxExtraNames.Dissolve ? "Dissolve" : "Materialise")}: Body has" ) ? 1 : 0;
				float seconds = 1f;
				if ( count > 0 )
				{
					if ( !m.IsNumber( a, "Its seconds" ) ) return 0;
					seconds = (float)m.X[a];
				}
				var overlay = m.Effect.Overlay;
				if ( !_drove )
				{
					_savedLook = overlay.Look;
					_savedAmount = overlay.Amount;
				}
				Fade.Start( method == PicassoFxExtraNames.Materialise, seconds, m.Effect.T );
				StepFade();
				m.SetNil( at );
				return 1;
			}
		}
		return -1;
	}

	/// <summary>
	/// Moves the body's dissolve on (once a frame, by whoever runs the effect): while it runs it drives the body
	/// overlay's dissolve look; after, the overlay is the script's again.
	/// </summary>
	public void StepFade()
	{
		var overlay = _m.Effect.Overlay;
		Fade.Step( _m.Effect.T );
		if ( Fade.Drives )
		{
			_drove = true;
			overlay.SetLook( PicassoFxOverlay.Dissolve );
			overlay.SetAmount( Fade.Amount );
			return;
		}
		if ( !_drove ) return;
		_drove = false;
		overlay.SetLook( _savedLook );
		overlay.SetAmount( _savedAmount );
	}
}
