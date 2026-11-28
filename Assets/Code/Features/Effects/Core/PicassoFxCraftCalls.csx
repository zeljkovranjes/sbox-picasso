/// <summary>
/// The effect-code additions of batch 7 on the machine's registers, for <see cref="PicassoFxExtras"/>: the function
/// <c>Pixels.Frames( a, b, ... )</c> (a flipbook of pixel pictures) and the layer field <c>Fps</c>; a light's projected
/// pattern (<c>Pattern</c>, <c>PatternAngle</c>, <c>PatternAim</c>, <c>PatternSpin</c>); and the held weapon's skin
/// colours (<c>Weapon.SkinPalette( i )</c>, <c>Weapon.SkinPaletteCount</c>). Each member call returns 1 done, 0 failed
/// (the machine's fault is set) or -1 not one of these. Everything is held to its caps here (<see cref="PicassoFxCaps"/>).
/// </summary>
public sealed class PicassoFxCraftCalls
{
	PicassoFxMachine _m;
	PicassoFxExtras _x;
	// The flipbooks made so far: the same frames again give the same one (a script may make it every frame)
	List<PicassoFxPixels> _books = new List<PicassoFxPixels>();

	public PicassoFxCraftCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
	}

	/// <summary>The held weapon's skin colours (<c>Weapon.SkinPalette</c>), filled by whoever runs the effect.</summary>
	public PicassoFxPalette SkinPalette { get; private set; } = new PicassoFxPalette();

	/// <summary>A library function of batch 7; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		if ( id != PicassoFxExtraNames.PixelsFrames ) return -1;
		return MakeFrames( first, count ) ? 1 : 0;
	}

	// Pixels.Frames( a, b, ... ): 1 to 8 pictures (one may come again); the different ones hold 32 by 32 pixels together
	bool MakeFrames( int first, int count )
	{
		var m = _m;
		if ( count > PicassoFxCaps.FramesMost ) return m.Fail( $"Pixels.Frames takes {PicassoFxCaps.FramesMost} frames at most" );
		var frames = new List<PicassoFxPixels>();
		var different = new List<PicassoFxPixels>();
		var pixels = 0;
		for ( int i = 0; i < count; i++ )
		{
			var frame = m.K[first + i] == PicassoFxOps.KindObject ? m.O[first + i] as PicassoFxPixels : null;
			if ( frame is null ) return m.Fail( "Pixels.Frames takes pictures made with Pixels( ... ): Pixels.Frames( open, open, shut )" );
			if ( frame.Frames is not null ) return m.Fail( "A frame is one picture: Pixels.Frames can't take another flipbook" );
			if ( !different.Contains( frame ) )
			{
				if ( pixels + frame.Width * frame.Height > PicassoFxCaps.FramesMostPixels )
				{
					_x.Say( $"A flipbook's different frames hold {PicassoFxCaps.FramesMostPixels} pixels together at most: it stops before frame {i + 1}." );
					break;
				}
				pixels += frame.Width * frame.Height;
				different.Add( frame );
			}
			frames.Add( frame );
		}
		if ( frames.Count == 0 ) return m.Fail( "Pixels.Frames needs a frame that fits" );

		var book = Known( frames );
		if ( book is null )
		{
			if ( _books.Count >= PicassoFxCaps.FramesMost )
			{
				_x.Say( $"An effect makes {PicassoFxCaps.FramesMost} flipbooks at most: this one shows the last." );
				book = _books[_books.Count - 1];
			}
			else
			{
				book = new PicassoFxPixels();
				book.TakeFrames( frames );
				_books.Add( book );
			}
		}
		m.SetObject( first, PicassoFxOps.KindObject, book );
		return true;
	}

	// A flipbook made before from these very frames, in this order
	PicassoFxPixels Known( List<PicassoFxPixels> frames )
	{
		for ( int b = 0; b < _books.Count; b++ )
		{
			var known = _books[b].Frames;
			if ( known.Count != frames.Count ) continue;
			var same = true;
			for ( int i = 0; i < known.Count && same; i++ ) same = known[i] == frames[i];
			if ( same ) return _books[b];
		}
		return null;
	}

	// ---- Members

	/// <summary><c>Weapon.SkinPaletteCount</c>.</summary>
	public int Get( int at, object o, int member )
	{
		if ( member != PicassoFxExtraNames.SkinPaletteCount || !(o is PicassoFxWeapon) ) return -1;
		_m.SetNumber( at, SkinPalette.Count );
		return 1;
	}

	public int GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		var c = l.Extras.Craft;
		switch ( member )
		{
			case PicassoFxExtraNames.Fps: m.SetNumber( at, c is null ? PicassoFxCaps.FramesDefaultFps : c.Fps ); return 1;
			case PicassoFxExtraNames.Pattern:
				if ( c is null || !c.HasPattern ) m.SetNil( at );
				else m.SetObject( at, PicassoFxOps.KindObject, c.PatternShape is not null ? (object)c.PatternShape : c.PatternPixels );
				return 1;
			case PicassoFxExtraNames.PatternAngle: m.SetNumber( at, c is null ? PicassoFxCaps.PatternDefaultAngle : c.PatternAngle ); return 1;
			case PicassoFxExtraNames.PatternSpin: m.SetNumber( at, c is null ? 0f : c.PatternSpin ); return 1;
			case PicassoFxExtraNames.PatternAim:
				if ( c is null ) m.SetVector( at, 0, 0, -1 );
				else m.SetVector( at, c.PatternAim.x, c.PatternAim.y, c.PatternAim.z );
				return 1;
		}
		return -1;
	}

	public int SetLayer( PicassoFxLayer l, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxExtraNames.Fps:
				if ( !m.IsNumber( v, "Fps" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindSprite && l.Kind != PicassoFxLayer.KindLight ) return m.Fail( "Only sprite layers (and a light's pattern) play flipbooks" ) ? 1 : 0;
				Craft( l ).SetFps( m.X[v] );
				return 1;
			case PicassoFxExtraNames.Pattern:
				return SetPattern( l, v );
			case PicassoFxExtraNames.PatternAngle:
			case PicassoFxExtraNames.PatternSpin:
				if ( !m.IsNumber( v, member == PicassoFxExtraNames.PatternAngle ? "PatternAngle" : "PatternSpin" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindLight ) return m.Fail( "Only light layers project a pattern" ) ? 1 : 0;
				if ( member == PicassoFxExtraNames.PatternAngle ) Craft( l ).SetPatternAngle( m.X[v] );
				else Craft( l ).SetPatternSpin( m.X[v] );
				return 1;
			case PicassoFxExtraNames.PatternAim:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "PatternAim" ) ) return 0;
				if ( l.Kind != PicassoFxLayer.KindLight ) return m.Fail( "Only light layers project a pattern" ) ? 1 : 0;
				Craft( l ).SetPatternAim( m.X[v], m.Y[v], m.Z[v] );
				return 1;
		}
		return -1;
	}

	// light.Pattern = a shape (Shapes.*, Shape()) or a pixel picture; nothing or "" for none
	int SetPattern( PicassoFxLayer l, int v )
	{
		var m = _m;
		if ( l.Kind != PicassoFxLayer.KindLight ) return m.Fail( "Only light layers project a pattern" ) ? 1 : 0;
		var none = m.K[v] == PicassoFxOps.KindNil || (m.K[v] == PicassoFxOps.KindText && ((string)m.O[v]).Trim() == "");
		if ( none )
		{
			if ( l.Extras.Craft is not null ) l.Extras.Craft.SetPattern( null, null );
			return 1;
		}
		var shape = m.K[v] == PicassoFxOps.KindObject ? m.O[v] as PicassoFxShape : null;
		var pixels = m.K[v] == PicassoFxOps.KindObject ? m.O[v] as PicassoFxPixels : null;
		if ( shape is null && pixels is null ) return m.Fail( "Pattern takes a shape (Shapes.Star5, Shape()) or a picture made with Pixels( ... )" ) ? 1 : 0;
		if ( shape is not null && shape.PointCount == 0 ) return m.Fail( "A pattern's shape needs lines: draw into it first" ) ? 1 : 0;
		Craft( l ).SetPattern( shape, pixels );
		return 1;
	}

	static PicassoFxCraftLayer Craft( PicassoFxLayer l )
	{
		if ( l.Extras.Craft is null ) l.Extras.Craft = new PicassoFxCraftLayer();
		return l.Extras.Craft;
	}

	// ---- Methods

	/// <summary><c>Weapon.SkinPalette( i )</c>: the i-th colour of the held weapon's skin (wrapping round), white when it has none.</summary>
	public int Method( int at, object o, int method, int count )
	{
		if ( method != PicassoFxExtraNames.SkinPaletteMethod ) return -1;
		var m = _m;
		if ( !(o is PicassoFxWeapon) ) return m.Fail( $"A {m.Show( at )} has no SkinPalette( i ): Weapon has" ) ? 1 : 0;
		if ( !m.IsNumber( at + 1, "SkinPalette's index" ) ) return 0;
		var x = m.X[at + 1];
		var i = double.IsFinite( x ) ? (int)Math.Floor( Math.Clamp( x, -1000.0, 1000.0 ) ) : 0;
		var palette = SkinPalette;
		if ( palette.Count == 0 ) m.SetColour( at, 1, 1, 1, 1 );
		else m.SetColour( at, palette.R( i ), palette.G( i ), palette.B( i ), 1 );
		return 1;
	}
}
