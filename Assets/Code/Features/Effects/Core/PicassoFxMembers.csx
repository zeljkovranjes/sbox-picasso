/// <summary>
/// Members of the values an effect script holds: a vector's X/Y/Z/Length/Normal, a colour's R/G/B/A, a list's Count;
/// a layer's fields (held to their ranges); a sprite's look in a particle function; the <c>Effect</c>'s name, joint and
/// offset; and a shape's drawing methods. Works on the machine's registers.
/// </summary>
public sealed class PicassoFxMembers
{
	PicassoFxMachine _m;

	public PicassoFxMembers( PicassoFxMachine machine )
	{
		_m = machine;
	}

	/// <summary>Replaces the value at <paramref name="at"/> with its member <paramref name="member"/>.</summary>
	public bool Get( int at, int member )
	{
		var m = _m;
		switch ( m.K[at] )
		{
			case PicassoFxOps.KindVector: return GetVector( at, member );
			case PicassoFxOps.KindColour: return GetColour( at, member );
			case PicassoFxOps.KindList:
				if ( member != PicassoFxLibrary.Count ) break;
				m.SetNumber( at, ((PicassoFxList)m.O[at]).Count );
				return true;
			case PicassoFxOps.KindObject:
			{
				var o = m.O[at];
				if ( o is PicassoFxLayer layer ) return GetLayer( at, layer, member );
				if ( o is PicassoFxParticle particle ) return GetParticle( at, particle, member );
				if ( o is PicassoFxShape shape ) return GetShape( at, shape, member );
				if ( o is PicassoFxEffect effect ) return GetEffect( at, effect, member );
				if ( o is PicassoFxShot shot ) return GetShot( at, shot, member );
				if ( o is PicassoFxWeapon weapon ) return GetWeapon( at, weapon, member );
				if ( o is PicassoFxSkinPart part ) return GetSkinPart( at, part, member );
				if ( o is PicassoFxHurt hurt ) return GetHurt( at, hurt, member );
				if ( o is PicassoFxStep step ) return GetStep( at, step, member );
				if ( o is PicassoFxLand land ) return GetLand( at, land, member );
				if ( o is PicassoFxOverlay overlay ) return GetOverlay( at, overlay, member );
				var extra = m.Extras.Get( at, o, member );
				if ( extra >= 0 ) return extra == 1;
				break;
			}
		}

		return NoSuch( at, member );
	}

	bool NoSuch( int at, int member )
	{
		var name = "that";
		foreach ( var pair in _m.Library.Properties ) if ( pair.Value == member ) name = pair.Key;
		return _m.Fail( $"A {Describe( at )} has no '{name}'" );
	}

	string Describe( int at ) => _m.K[at] == PicassoFxOps.KindObject ? _m.Show( at ) : _m.KindName( _m.K[at] );

	bool GetVector( int at, int member )
	{
		var m = _m;
		var x = m.X[at];
		var y = m.Y[at];
		var z = m.Z[at];
		var length = Math.Sqrt( x * x + y * y + z * z );
		switch ( member )
		{
			case PicassoFxLibrary.X: m.SetNumber( at, x ); return true;
			case PicassoFxLibrary.Y: m.SetNumber( at, y ); return true;
			case PicassoFxLibrary.Z: m.SetNumber( at, z ); return true;
			case PicassoFxLibrary.Length: m.SetNumber( at, length ); return true;
			case PicassoFxLibrary.Normal:
				if ( length > 0 ) m.SetVector( at, x / length, y / length, z / length );
				return true;
		}

		return NoSuch( at, member );
	}

	bool GetColour( int at, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.R: m.SetNumber( at, m.X[at] ); return true;
			case PicassoFxLibrary.G: m.SetNumber( at, m.Y[at] ); return true;
			case PicassoFxLibrary.B: m.SetNumber( at, m.Z[at] ); return true;
			case PicassoFxLibrary.A: m.SetNumber( at, m.W[at] ); return true;
		}

		return NoSuch( at, member );
	}

	bool GetLayer( int at, PicassoFxLayer l, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Kind: m.SetObject( at, PicassoFxOps.KindText, l.KindName ); return true;
			case PicassoFxLibrary.Off: m.SetBool( at, l.Off ); return true;
			case PicassoFxLibrary.JointField: m.SetChoice( at, m.Effect.JointOf( l ), PicassoFxLibrary.ChoiceJoint ); return true;
			case PicassoFxLibrary.Offset: Vector( at, l.Offset ); return true;
			case PicassoFxLibrary.ColorField: Colour( at, l.Colour ); return true;
			case PicassoFxLibrary.ColorEnd: Colour( at, l.HasColourEnd ? l.ColourEnd : l.Colour ); return true;
			case PicassoFxLibrary.Size: m.SetNumber( at, l.Size ); return true;
			case PicassoFxLibrary.SizeEnd: m.SetNumber( at, l.SizeEnd > 0 ? l.SizeEnd : l.Size ); return true;
			case PicassoFxLibrary.Speed: m.SetNumber( at, l.Speed ); return true;
			case PicassoFxLibrary.Gravity: m.SetNumber( at, l.Gravity ); return true;
			case PicassoFxLibrary.Lifetime: m.SetNumber( at, l.Lifetime ); return true;
			case PicassoFxLibrary.Amount: m.SetNumber( at, l.Amount ); return true;
			case PicassoFxLibrary.Spread: m.SetNumber( at, l.Spread ); return true;
			case PicassoFxLibrary.ComesFrom: m.SetChoice( at, l.ComesFrom, PicassoFxLibrary.ChoiceComesFrom ); return true;
			case PicassoFxLibrary.Fill: m.SetBool( at, l.Fill ); return true;
			case PicassoFxLibrary.Keep: m.SetNumber( at, l.Keep ); return true;
			case PicassoFxLibrary.Follow: m.SetBool( at, l.Follow ); return true;
			case PicassoFxLibrary.Bolted: m.SetBool( at, l.Bolted ); return true;
			case PicassoFxLibrary.Solid: m.SetBool( at, l.Solid ); return true;
			case PicassoFxLibrary.ShaderField: m.SetChoice( at, l.ShaderId, PicassoFxLibrary.ChoiceShader ); return true;
			case PicassoFxLibrary.ShaderAmount: m.SetNumber( at, l.ShaderAmount ); return true;
			case PicassoFxLibrary.Width: m.SetNumber( at, l.Width ); return true;
			case PicassoFxLibrary.RotationField: Vector( at, l.Turn ); return true;
			case PicassoFxLibrary.Spin: m.SetNumber( at, l.Spin ); return true;
			case PicassoFxLibrary.Facing: m.SetChoice( at, l.Facing, PicassoFxLibrary.ChoiceFacing ); return true;
			case PicassoFxLibrary.Scale: m.SetNumber( at, l.Scale ); return true;
			case PicassoFxLibrary.Count: m.SetNumber( at, l.Swarm.Count ); return true;
			case PicassoFxLibrary.Formation:
				if ( l.Formation is null ) return m.Fail( "This layer has no formation yet" );
				m.SetObject( at, PicassoFxOps.KindObject, l.Formation );
				return true;
			case PicassoFxLibrary.ShapeMember:
				if ( l.Shape is null ) return m.Fail( "This layer has no shape" );
				m.SetObject( at, PicassoFxOps.KindObject, l.Shape );
				return true;
			case PicassoFxLibrary.Picture:
				if ( l.Picture == PicassoFxLibrary.PictureOfShape && (l.PictureShape is not null || l.Extras.Pixels is not null) )
				{
					m.SetObject( at, PicassoFxOps.KindObject, l.PictureShape is not null ? (object)l.PictureShape : l.Extras.Pixels );
					return true;
				}
				m.SetChoice( at, l.Picture, PicassoFxLibrary.ChoicePicture );
				return true;
			case PicassoFxLibrary.Rhythm: m.SetChoice( at, l.RhythmId, PicassoFxLibrary.ChoiceRhythm ); return true;
			case PicassoFxLibrary.RhythmSpeed: m.SetNumber( at, l.RhythmSpeed ); return true;
			case PicassoFxLibrary.RhythmAmount: m.SetNumber( at, l.RhythmAmount ); return true;
			case PicassoFxLibrary.ColorMode: m.SetChoice( at, l.ColourMode, PicassoFxLibrary.ChoiceColorMode ); return true;
			case PicassoFxLibrary.Palette:
			{
				var list = new PicassoFxList( l.PaletteCount );
				for ( int i = 0; i < l.PaletteCount; i++ )
				{
					list.K[i] = PicassoFxOps.KindColour;
					list.X[i] = l.PaletteR[i];
					list.Y[i] = l.PaletteG[i];
					list.Z[i] = l.PaletteB[i];
					list.W[i] = 1;
				}
				m.SetObject( at, PicassoFxOps.KindList, list );
				return true;
			}
			case PicassoFxLibrary.Align: m.SetChoice( at, l.AlignId, PicassoFxLibrary.ChoiceAlign ); return true;
			case PicassoFxLibrary.When: m.SetChoice( at, l.WhenId, PicassoFxLibrary.ChoiceWhen ); return true;
			case PicassoFxLibrary.Burst: m.SetNumber( at, l.Burst ); return true;
			case PicassoFxLibrary.ShowFor: m.SetNumber( at, l.ShowFor ); return true;
			case PicassoFxLibrary.FadeWithSpeed: m.SetBool( at, l.FadeWithSpeed ); return true;
			case PicassoFxLibrary.Sweep: m.SetNumber( at, l.Sweep ); return true;
			case PicassoFxLibrary.ToJoint: m.SetChoice( at, l.ToJointId >= 0 ? l.ToJointId : m.Effect.JointOf( l ), PicassoFxLibrary.ChoiceJoint ); return true;
			case PicassoFxLibrary.Angle: m.SetNumber( at, l.Angle ); return true;
			case PicassoFxLibrary.Every: m.SetNumber( at, l.Every ); return true;
			case PicassoFxLibrary.OnlyWhenMoving: m.SetBool( at, l.OnlyWhenMoving ); return true;
			case PicassoFxLibrary.Copies: m.SetNumber( at, l.Copies ); return true;
			case PicassoFxLibrary.WithWeapon: m.SetBool( at, l.WithWeapon ); return true;
			case PicassoFxLibrary.SlashArc: m.SetNumber( at, l.SlashArc ); return true;
			case PicassoFxLibrary.SlashWidth: m.SetNumber( at, l.SlashWidth ); return true;
		}

		var extra = m.Extras.GetLayer( at, l, member );
		if ( extra >= 0 ) return extra == 1;
		return NoSuch( at, member );
	}

	/// <summary>Sets member <paramref name="member"/> of the value at <paramref name="at"/> to the value at <paramref name="value"/>.</summary>
	public bool Set( int at, int member, int value )
	{
		var m = _m;
		if ( m.K[at] == PicassoFxOps.KindObject )
		{
			var o = m.O[at];
			if ( o is PicassoFxLayer layer ) return SetLayer( layer, member, value );
			if ( o is PicassoFxParticle particle ) return SetParticle( particle, member, value );
			if ( o is PicassoFxEffect effect ) return SetEffect( effect, member, value );
			if ( o is PicassoFxSkinPart part ) return SetSkinPart( part, member, value );
			if ( o is PicassoFxOverlay overlay ) return SetOverlay( overlay, member, value );
			var extra = m.Extras.Set( o, member, value );
			if ( extra >= 0 ) return extra == 1;
		}

		if ( m.K[at] == PicassoFxOps.KindVector || m.K[at] == PicassoFxOps.KindColour ) return m.Fail( "A vector's or colour's parts are read only: make a new one" );
		return m.Fail( $"Can't set members of a {Describe( at )}" );
	}

	bool SetLayer( PicassoFxLayer l, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Off:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Off" ) ) return false;
				l.Off = m.X[v] != 0;
				return true;
			case PicassoFxLibrary.JointField:
				if ( !Choice( v, PicassoFxLibrary.ChoiceJoint, "Joint" ) ) return false;
				l.JointId = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Offset:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "Offset" ) ) return false;
				l.SetOffset( VectorAt( v ) );
				return true;
			case PicassoFxLibrary.ColorField:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "Color" ) ) return false;
				l.Colour = PicassoFxLayer.CleanColour( ColourAt( v ) );
				return true;
			case PicassoFxLibrary.ColorEnd:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "ColorEnd" ) ) return false;
				l.ColourEnd = PicassoFxLayer.CleanColour( ColourAt( v ) );
				l.HasColourEnd = true;
				return true;
			case PicassoFxLibrary.ComesFrom:
				if ( !Choice( v, PicassoFxLibrary.ChoiceComesFrom, "ComesFrom" ) ) return false;
				l.ComesFrom = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Picture:
			{
				// A shape is a picture too: its strokes and fills drawn into the sprite
				var pictured = m.K[v] == PicassoFxOps.KindObject ? m.O[v] as PicassoFxShape : null;
				// A pixel picture (Pixels( ... )): drawn pixel for pixel, its own colours
				var pixels = m.K[v] == PicassoFxOps.KindObject ? m.O[v] as PicassoFxPixels : null;
				if ( pixels is not null && l.Kind != PicassoFxLayer.KindSprite ) return m.Fail( "Only sprite layers show pixel pictures" );
				l.Extras.Pixels = pixels;
				if ( pictured is not null || pixels is not null )
				{
					l.PictureShape = pictured;
					l.Picture = PicassoFxLibrary.PictureOfShape;
					return true;
				}
				if ( !Choice( v, PicassoFxLibrary.ChoicePicture, "Picture" ) ) return false;
				l.Picture = (int)m.X[v];
				l.PictureShape = null;
				return true;
			}
			case PicassoFxLibrary.Rhythm:
				if ( !Choice( v, PicassoFxLibrary.ChoiceRhythm, "Rhythm" ) ) return false;
				l.RhythmId = (int)m.X[v];
				return true;
			case PicassoFxLibrary.ColorMode:
				if ( !Choice( v, PicassoFxLibrary.ChoiceColorMode, "ColorMode" ) ) return false;
				l.ColourMode = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Palette:
				if ( !m.IsKind( v, PicassoFxOps.KindList, "Palette" ) ) return false;
				l.SetPalette( (PicassoFxList)m.O[v] );
				return true;
			case PicassoFxLibrary.Align:
				if ( !Choice( v, PicassoFxLibrary.ChoiceAlign, "Align" ) ) return false;
				l.AlignId = (int)m.X[v];
				return true;
			case PicassoFxLibrary.When:
				if ( !Choice( v, PicassoFxLibrary.ChoiceWhen, "When" ) ) return false;
				l.WhenId = (int)m.X[v];
				l.ShowUntil = -1f;
				return true;
			case PicassoFxLibrary.ToJoint:
				if ( !Choice( v, PicassoFxLibrary.ChoiceJoint, "ToJoint" ) ) return false;
				l.ToJointId = (int)m.X[v];
				if ( l.ComesFrom == PicassoFxLibrary.ComesFromPoint ) l.ComesFrom = PicassoFxLibrary.ComesFromLine;
				return true;
			case PicassoFxLibrary.FadeWithSpeed:
			case PicassoFxLibrary.OnlyWhenMoving:
			case PicassoFxLibrary.WithWeapon:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "It" ) ) return false;
				var yes = m.X[v] != 0;
				if ( member == PicassoFxLibrary.FadeWithSpeed ) l.FadeWithSpeed = yes;
				else if ( member == PicassoFxLibrary.OnlyWhenMoving ) l.OnlyWhenMoving = yes;
				else l.WithWeapon = yes;
				return true;
			}
			case PicassoFxLibrary.ShaderField:
				return SetShader( l, v );
			case PicassoFxLibrary.Facing:
				if ( !Choice( v, PicassoFxLibrary.ChoiceFacing, "Facing" ) ) return false;
				l.Facing = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Fill:
			case PicassoFxLibrary.Follow:
			case PicassoFxLibrary.Bolted:
			case PicassoFxLibrary.Solid:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "It" ) ) return false;
				var on = m.X[v] != 0;
				if ( member == PicassoFxLibrary.Fill ) l.Fill = on;
				else if ( member == PicassoFxLibrary.Follow ) l.Follow = on;
				else if ( member == PicassoFxLibrary.Bolted ) l.Bolted = on;
				else l.Solid = on;
				return true;
			}
			case PicassoFxLibrary.RotationField:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "Rotation" ) ) return false;
				l.SetTurn( VectorAt( v ) );
				return true;
			case PicassoFxLibrary.Formation:
			case PicassoFxLibrary.ShapeMember:
			{
				var shape = m.O[v] as PicassoFxShape;
				if ( shape is null ) return m.Fail( $"It must be a shape, not a {Describe( v )}" );
				if ( member == PicassoFxLibrary.Formation )
				{
					l.Formation = shape;
					if ( l.ComesFrom == PicassoFxLibrary.ComesFromPoint ) l.ComesFrom = PicassoFxLibrary.ComesFromShape;
				}
				else l.Shape = shape;
				return true;
			}
			case PicassoFxLibrary.ParticleField:
				if ( !m.IsKind( v, PicassoFxOps.KindFunction, "Particle" ) ) return false;
				if ( m.Program.FunctionArguments[(int)m.X[v]] != 1 ) return m.Fail( "A particle function takes one argument: the sprite" );
				l.ParticleFunction = (int)m.X[v];
				return true;
		}

		var extra = m.Extras.SetLayer( l, member, v );
		if ( extra >= 0 ) return extra == 1;

		if ( !m.IsNumber( v, "It" ) ) return false;
		var n = (float)m.X[v];
		switch ( member )
		{
			case PicassoFxLibrary.Size: l.SetSize( n ); return true;
			case PicassoFxLibrary.SizeEnd: l.SetSizeEnd( n ); return true;
			case PicassoFxLibrary.Speed: l.SetSpeed( n ); return true;
			case PicassoFxLibrary.Gravity: l.SetGravity( n ); return true;
			case PicassoFxLibrary.Lifetime: l.SetLifetime( n ); return true;
			case PicassoFxLibrary.Amount: l.SetAmount( n ); return true;
			case PicassoFxLibrary.Spread: l.SetSpread( n ); return true;
			case PicassoFxLibrary.Keep: l.SetKeep( n ); return true;
			case PicassoFxLibrary.Width: l.SetWidth( n ); return true;
			case PicassoFxLibrary.Spin: l.SetSpin( n ); return true;
			case PicassoFxLibrary.Scale: l.SetScale( n ); return true;
			case PicassoFxLibrary.ShaderAmount: l.SetShaderAmount( n ); return true;
			case PicassoFxLibrary.RhythmSpeed: l.SetRhythmSpeed( n ); return true;
			case PicassoFxLibrary.RhythmAmount: l.SetRhythmAmount( n ); return true;
			case PicassoFxLibrary.Burst: l.SetBurst( n ); return true;
			case PicassoFxLibrary.ShowFor: l.SetShowFor( n ); return true;
			case PicassoFxLibrary.Sweep: l.SetSweep( n ); return true;
			case PicassoFxLibrary.Angle: l.SetAngle( n ); return true;
			case PicassoFxLibrary.Every: l.SetEvery( n ); return true;
			case PicassoFxLibrary.Copies: l.SetCopies( n ); return true;
			case PicassoFxLibrary.SlashArc: l.SetSlashArc( n ); return true;
			case PicassoFxLibrary.SlashWidth: l.SetSlashWidth( n ); return true;
		}

		return m.Fail( "That member of a layer is read only" );
	}

	bool GetParticle( int at, PicassoFxParticle p, int member )
	{
		var m = _m;
		var s = p.Layer.Swarm;
		var i = p.Index;
		switch ( member )
		{
			case PicassoFxLibrary.Index: m.SetNumber( at, i ); return true;
			case PicassoFxLibrary.Count: m.SetNumber( at, s.Count ); return true;
			case PicassoFxLibrary.Age: m.SetNumber( at, s.Age[i] ); return true;
			case PicassoFxLibrary.Life: m.SetNumber( at, s.LifeOf( i, p.Layer ) ); return true;
			case PicassoFxLibrary.Seed: m.SetNumber( at, s.Seed[i] ); return true;
			case PicassoFxLibrary.Position: m.SetVector( at, s.Px[i], s.Py[i], s.Pz[i] ); return true;
			case PicassoFxLibrary.ColorField: m.SetColour( at, s.OutR[i], s.OutG[i], s.OutB[i], 1 ); return true;
			case PicassoFxLibrary.Alpha: m.SetNumber( at, s.OutAlpha[i] ); return true;
			case PicassoFxLibrary.Size: m.SetNumber( at, s.OutSize[i] ); return true;
			case PicassoFxLibrary.RotationField: m.SetNumber( at, s.OutRoll[i] ); return true;
			case PicassoFxLibrary.Offset: m.SetVector( at, s.OutX[i], s.OutY[i], s.OutZ[i] ); return true;
		}

		var extra = m.Extras.GetParticle( at, p, member );
		if ( extra >= 0 ) return extra == 1;
		return NoSuch( at, member );
	}

	bool SetParticle( PicassoFxParticle p, int member, int v )
	{
		var m = _m;
		var s = p.Layer.Swarm;
		var i = p.Index;
		switch ( member )
		{
			case PicassoFxLibrary.ColorField:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "A sprite's Color" ) ) return false;
				s.OutR[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.X[v] ), 0f, 1f );
				s.OutG[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.Y[v] ), 0f, 1f );
				s.OutB[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.Z[v] ), 0f, 1f );
				return true;
			case PicassoFxLibrary.Offset:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "A sprite's Offset" ) ) return false;
				s.OutX[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.X[v] ), -96f, 96f );
				s.OutY[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.Y[v] ), -96f, 96f );
				s.OutZ[i] = Math.Clamp( PicassoFxCaps.Clean( (float)m.Z[v] ), -96f, 96f );
				return true;
		}

		if ( !m.IsNumber( v, "It" ) ) return false;
		var n = PicassoFxCaps.Clean( (float)m.X[v] );
		switch ( member )
		{
			case PicassoFxLibrary.Alpha: s.OutAlpha[i] = Math.Clamp( n, 0f, 1f ); return true;
			case PicassoFxLibrary.Size: s.OutSize[i] = Math.Clamp( n, 0f, PicassoFxLayer.MaxSize ); return true;
			case PicassoFxLibrary.RotationField: s.OutRoll[i] = n % 3600f; return true;
		}

		return m.Fail( "That member of a sprite is read only" );
	}

	bool GetEffect( int at, PicassoFxEffect e, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Name: m.SetObject( at, PicassoFxOps.KindText, e.Name ); return true;
			case PicassoFxLibrary.JointField: m.SetChoice( at, e.JointId, PicassoFxLibrary.ChoiceJoint ); return true;
			case PicassoFxLibrary.Offset: Vector( at, e.Offset ); return true;
			case PicassoFxLibrary.Count: m.SetNumber( at, e.Layers.Count ); return true;
			case PicassoFxLibrary.Hidden: m.SetBool( at, e.Hidden ); return true;
			case PicassoFxLibrary.Bolted: m.SetBool( at, e.Bolted ); return true;
		}

		return NoSuch( at, member );
	}

	bool SetEffect( PicassoFxEffect e, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Name:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindText, "Effect.Name" ) ) return false;
				var name = ((string)m.O[v]).Trim();
				e.Name = name.Length > PicassoFxEffect.MaxNameLength ? name.Substring( 0, PicassoFxEffect.MaxNameLength ) : name;
				return true;
			}
			case PicassoFxLibrary.JointField:
				if ( !Choice( v, PicassoFxLibrary.ChoiceJoint, "Effect.Joint" ) ) return false;
				e.JointId = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Offset:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "Effect.Offset" ) ) return false;
				var o = VectorAt( v );
				var most = PicassoFxLayer.MaxOffset;
				e.Offset = new Vector3( Math.Clamp( PicassoFxCaps.Clean( o.x ), -most, most ), Math.Clamp( PicassoFxCaps.Clean( o.y ), -most, most ), Math.Clamp( PicassoFxCaps.Clean( o.z ), -most, most ) );
				return true;
			}
			case PicassoFxLibrary.Hidden:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Effect.Hidden" ) ) return false;
				if ( m.X[v] != 0 ) e.Hide();
				else e.Show( 0f );
				return true;
			case PicassoFxLibrary.Bolted:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Effect.Bolted" ) ) return false;
				e.Bolted = m.X[v] != 0;
				return true;
		}

		return m.Fail( "That member of the effect is read only" );
	}

	bool GetShape( int at, PicassoFxShape shape, int member )
	{
		switch ( member )
		{
			case PicassoFxLibrary.PointCount: _m.SetNumber( at, shape.PointCount ); return true;
			case PicassoFxLibrary.StrokeCount: _m.SetNumber( at, shape.StrokeCount ); return true;
			case PicassoFxLibrary.Count: _m.SetNumber( at, shape.PointCount ); return true;
		}

		return NoSuch( at, member );
	}

	bool GetShot( int at, PicassoFxShot s, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Name:
			case PicassoFxLibrary.WeaponField: m.SetObject( at, PicassoFxOps.KindText, s.Weapon ); return true;
			case PicassoFxLibrary.From: Vector( at, s.From ); return true;
			case PicassoFxLibrary.To: Vector( at, s.To ); return true;
			case PicassoFxLibrary.Direction: Vector( at, (s.To - s.From).Normal ); return true;
			case PicassoFxLibrary.Hit: m.SetBool( at, s.Hit ); return true;
			case PicassoFxLibrary.Part: m.SetObject( at, PicassoFxOps.KindText, s.Part ); return true;
		}

		var extra = m.Extras.Get( at, s, member );
		if ( extra >= 0 ) return extra == 1;
		return NoSuch( at, member );
	}

	bool GetWeapon( int at, PicassoFxWeapon w, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Name: m.SetObject( at, PicassoFxOps.KindText, w.Name ); return true;
			case PicassoFxLibrary.Muzzle: Vector( at, w.Muzzle ); return true;
			case PicassoFxLibrary.Direction: Vector( at, w.Aim ); return true;
			case PicassoFxLibrary.Ammo: m.SetNumber( at, w.Ammo ); return true;
		}

		var extra = m.Extras.Get( at, w, member );
		if ( extra >= 0 ) return extra == 1;
		return NoSuch( at, member );
	}

	bool GetOverlay( int at, PicassoFxOverlay b, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Overlay: m.SetObject( at, PicassoFxOps.KindText, b.Look == PicassoFxOverlay.Off ? "" : PicassoFxOverlay.Names()[b.Look] ); return true;
			case PicassoFxLibrary.OverlayColor: Colour( at, b.Colour ); return true;
			case PicassoFxLibrary.OverlayAmount: m.SetNumber( at, b.Amount ); return true;
			case PicassoFxLibrary.OverlayCosmetics: m.SetBool( at, b.Cosmetics ); return true;
		}

		return NoSuch( at, member );
	}

	// Body.Overlay = Shader.Rim; or by name ("hologram", "frozen", "" for none); the others take a colour, a number, a bool
	bool SetOverlay( PicassoFxOverlay b, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Overlay:
			{
				int look;
				if ( m.K[v] == PicassoFxOps.KindText )
				{
					look = PicassoFxOverlay.LookNamed( (string)m.O[v] );
					if ( look == -2 ) return m.Fail( "Body.Overlay is one of " + string.Join( ", ", PicassoFxOverlay.Names() ) + ", or \"\" for none" );
				}
				else
				{
					if ( !Choice( v, PicassoFxLibrary.ChoiceShader, "Body.Overlay" ) ) return false;
					var shader = (int)m.X[v];
					look = shader == PicassoFxShaders.Default ? PicassoFxOverlay.Off : PicassoFxOverlay.LookOfShader( shader );
					if ( look == -1 && shader != PicassoFxShaders.Default ) return m.Fail( "That shader has no body overlay: use Shader.Rim, Shader.Dissolve, Shader.Glitter or Shader.Fire, or \"hologram\" / \"frozen\"" );
				}
				b.SetLook( look );
				return true;
			}
			case PicassoFxLibrary.OverlayColor:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "Body.OverlayColor" ) ) return false;
				b.SetColour( ColourAt( v ) );
				return true;
			case PicassoFxLibrary.OverlayAmount:
				if ( !m.IsNumber( v, "Body.OverlayAmount" ) ) return false;
				b.SetAmount( (float)m.X[v] );
				return true;
			case PicassoFxLibrary.OverlayCosmetics:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Body.OverlayCosmetics" ) ) return false;
				b.Cosmetics = m.X[v] != 0;
				return true;
		}

		return m.Fail( "Body has Overlay, OverlayColor, OverlayAmount and OverlayCosmetics" );
	}

	bool GetHurt( int at, PicassoFxHurt h, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Amount: m.SetNumber( at, h.Amount ); return true;
			case PicassoFxLibrary.Direction: Vector( at, h.Direction ); return true;
			case PicassoFxLibrary.Part: m.SetObject( at, PicassoFxOps.KindText, h.Part ); return true;
		}

		return NoSuch( at, member );
	}

	bool GetStep( int at, PicassoFxStep s, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Foot: m.SetChoice( at, s.Foot, PicassoFxLibrary.ChoiceJoint ); return true;
			case PicassoFxLibrary.Speed: m.SetNumber( at, s.Speed ); return true;
			case PicassoFxLibrary.Surface: m.SetObject( at, PicassoFxOps.KindText, s.Surface ); return true;
			case PicassoFxLibrary.Place: Vector( at, s.Place ); return true;
			case PicassoFxLibrary.InWater: m.SetBool( at, s.InWater ); return true;
		}

		return NoSuch( at, member );
	}

	bool GetLand( int at, PicassoFxLand l, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Force: m.SetNumber( at, l.Force ); return true;
			case PicassoFxLibrary.Surface: m.SetObject( at, PicassoFxOps.KindText, l.Surface ); return true;
			case PicassoFxLibrary.Place: Vector( at, l.Place ); return true;
			case PicassoFxLibrary.InWater: m.SetBool( at, l.InWater ); return true;
		}

		return NoSuch( at, member );
	}

	bool GetSkinPart( int at, PicassoFxSkinPart p, int member )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.Name: m.SetObject( at, PicassoFxOps.KindText, p.Name ); return true;
			case PicassoFxLibrary.ColorField: Colour( at, p.Colour ); return true;
			case PicassoFxLibrary.Finish: m.SetObject( at, PicassoFxOps.KindText, p.Finish ); return true;
			case PicassoFxExtraNames.Metalness: m.SetNumber( at, p.Metalness ); return true;
			case PicassoFxExtraNames.Roughness: m.SetNumber( at, p.Roughness ); return true;
			case PicassoFxExtraNames.Glow: m.SetNumber( at, p.Glow ); return true;
			case PicassoFxExtraNames.Pattern: m.SetObject( at, PicassoFxOps.KindText, p.Pattern ); return true;
			case PicassoFxExtraNames.PatternColor: Colour( at, p.PatternColour ); return true;
			case PicassoFxExtraNames.PatternScale: m.SetNumber( at, p.PatternScale ); return true;
			case PicassoFxExtraNames.PatternScroll: m.SetNumber( at, p.PatternScroll ); return true;
			case PicassoFxExtraNames.Motion: m.SetObject( at, PicassoFxOps.KindText, p.Motion ); return true;
			case PicassoFxLibrary.Speed: m.SetNumber( at, p.Speed ); return true;
			case PicassoFxExtraNames.Bands: m.SetNumber( at, p.Bands ); return true;
			case PicassoFxLibrary.Palette: m.SetObject( at, PicassoFxOps.KindText, p.Palette ); return true;
			case PicassoFxLibrary.Hidden: m.SetBool( at, p.Hidden ); return true;
		}

		return NoSuch( at, member );
	}

	bool SetSkinPart( PicassoFxSkinPart p, int member, int v )
	{
		var m = _m;
		switch ( member )
		{
			case PicassoFxLibrary.ColorField:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "A part's Color" ) ) return false;
				p.SetColour( PicassoFxLayer.CleanColour( ColourAt( v ) ) );
				return true;
			case PicassoFxLibrary.Finish:
				if ( !m.IsKind( v, PicassoFxOps.KindText, "A part's Finish" ) ) return false;
				p.SetFinish( (string)m.O[v] );
				return true;
			case PicassoFxExtraNames.Pattern:
				if ( !m.IsKind( v, PicassoFxOps.KindText, "A part's Pattern" ) ) return false;
				p.SetPattern( (string)m.O[v] );
				return true;
			case PicassoFxExtraNames.Motion:
				if ( !m.IsKind( v, PicassoFxOps.KindText, "A part's Motion" ) ) return false;
				p.SetMotion( (string)m.O[v] );
				return true;
			case PicassoFxExtraNames.PatternColor:
				if ( !m.IsKind( v, PicassoFxOps.KindColour, "A part's PatternColor" ) ) return false;
				p.SetPatternColour( PicassoFxLayer.CleanColour( ColourAt( v ) ) );
				return true;
			case PicassoFxLibrary.Hidden:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "A part's Hidden" ) ) return false;
				p.SetHidden( m.X[v] != 0 );
				return true;
			case PicassoFxLibrary.Palette:
				return SetSkinPalette( p, v );
			case PicassoFxExtraNames.Metalness:
			case PicassoFxExtraNames.Roughness:
			case PicassoFxExtraNames.Glow:
			case PicassoFxExtraNames.PatternScale:
			case PicassoFxExtraNames.PatternScroll:
			case PicassoFxLibrary.Speed:
			case PicassoFxExtraNames.Bands:
			{
				if ( !m.IsNumber( v, "That skin field" ) ) return false;
				var x = (float)m.X[v];
				if ( float.IsNaN( x ) || float.IsInfinity( x ) ) return m.Fail( "A skin field takes a finite number" );
				if ( member == PicassoFxExtraNames.Metalness ) p.SetMetalness( x );
				else if ( member == PicassoFxExtraNames.Roughness ) p.SetRoughness( x );
				else if ( member == PicassoFxExtraNames.Glow ) p.SetGlow( x );
				else if ( member == PicassoFxExtraNames.PatternScale ) p.SetPatternScale( x );
				else if ( member == PicassoFxExtraNames.PatternScroll ) p.SetPatternScroll( x );
				else if ( member == PicassoFxLibrary.Speed ) p.SetSpeed( x );
				else p.SetBands( x );
				return true;
			}
		}

		return m.Fail( "A skin part's Color, Finish, Metalness, Roughness, Glow, Pattern, PatternColor, PatternScale, PatternScroll, Motion, Speed, Bands, Palette and Hidden can be set" );
	}

	// A skin part's palette: text ("#2bffb0 #19e6c8") or a list of colours
	bool SetSkinPalette( PicassoFxSkinPart p, int v )
	{
		var m = _m;
		if ( m.K[v] == PicassoFxOps.KindText )
		{
			p.SetPalette( (string)m.O[v] );
			return true;
		}
		if ( !m.IsKind( v, PicassoFxOps.KindList, "A part's Palette (text like \"#2bffb0 #19e6c8\" or a list of colours)" ) ) return false;
		var list = (PicassoFxList)m.O[v];
		var text = "";
		var count = 0;
		for ( int i = 0; i < list.Count && count < PicassoFxSkinPart.MaxPalette; i++ )
		{
			if ( list.K[i] != PicassoFxOps.KindColour ) return m.Fail( "A part's Palette list holds colours" );
			var colour = new Color( (float)list.X[i], (float)list.Y[i], (float)list.Z[i], 1f );
			text += (count > 0 ? " " : "") + PicassoFxSkinPart.HexOf( colour );
			count++;
		}
		p.SetPalette( text );
		return true;
	}

	/// <summary>Calls method <paramref name="method"/> on the value at <paramref name="at"/> with the <paramref name="count"/> values after it; the result goes at <paramref name="at"/>.</summary>
	public bool Call( int at, int method, int count )
	{
		var m = _m;
		var o = m.K[at] == PicassoFxOps.KindObject ? m.O[at] : null;
		var a = at + 1;
		var extra = m.Extras.Call( at, o, method, count );
		if ( extra >= 0 ) return extra == 1;
		if ( method == PicassoFxLibrary.Emit )
		{
			var layer = o as PicassoFxLayer;
			if ( layer is null ) return m.Fail( $"A {Describe( at )} can't Emit" );
			if ( !m.IsNumber( a, "Emit's count" ) ) return false;
			layer.Swarm.Emit( (int)m.X[a] );
			m.SetNil( at );
			return true;
		}

		if ( method == PicassoFxLibrary.EmitAt )
		{
			var layer = o as PicassoFxLayer;
			if ( layer is null || layer.Kind != PicassoFxLayer.KindSprite ) return m.Fail( $"A {Describe( at )} can't EmitAt: sprite layers can" );
			if ( !m.IsKind( a, PicassoFxOps.KindVector, "EmitAt's place" ) || !m.IsNumber( a + 1, "EmitAt's count" ) ) return false;
			// Only near the wearer: no bursts across the map (a shot's reach from a gun by the body)
			var place = VectorAt( a );
			if ( PicassoFxCaps.Within( place, m.Effect.Anchor, PicassoFxCaps.MostReach + PicassoFxCaps.MostFromBody ) ) layer.Swarm.EmitAt( place, (int)PicassoFxCaps.Clean( (float)m.X[a + 1] ) );
			m.SetNil( at );
			return true;
		}

		if ( method == PicassoFxLibrary.Is )
		{
			var name = o is PicassoFxWeapon weapon ? weapon.Name : o is PicassoFxShot shot ? shot.Weapon : null;
			if ( name is null ) return m.Fail( $"A {Describe( at )} has no Is: a weapon or a shot has" );
			if ( !m.IsKind( a, PicassoFxOps.KindText, "Is's weapon name" ) ) return false;
			m.SetBool( at, PicassoFxWeapon.Matches( name, (string)m.O[a] ) );
			return true;
		}

		if ( method == PicassoFxLibrary.ShowMethod || method == PicassoFxLibrary.HideMethod || method == PicassoFxLibrary.PlayOnce || method == PicassoFxLibrary.Toggle )
		{
			var effect = o as PicassoFxEffect;
			if ( effect is null ) return m.Fail( $"A {Describe( at )} can't do that: the Effect can" );
			if ( method == PicassoFxLibrary.ShowMethod )
			{
				if ( count > 0 && !m.IsNumber( a, "Show's seconds" ) ) return false;
				effect.Show( count > 0 ? (float)Math.Clamp( m.X[a], 0.0, 3600.0 ) : 0f );
			}
			else if ( method == PicassoFxLibrary.HideMethod ) effect.Hide();
			else if ( method == PicassoFxLibrary.PlayOnce ) effect.PlayOnce();
			else effect.Toggle();
			m.SetNil( at );
			return true;
		}

		var shape = o as PicassoFxShape;
		if ( shape is null ) return m.Fail( $"A {Describe( at )} isn't a shape" );
		var done = true;
		switch ( method )
		{
			case PicassoFxLibrary.Point:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Point( F( a ), F( a + 1 ), count > 2 ? F( a + 2 ) : 0f );
				break;
			case PicassoFxLibrary.EndLine: done = shape.EndLine(); break;
			case PicassoFxLibrary.EndLoop: done = shape.EndLoop(); break;
			case PicassoFxLibrary.EndFill: done = shape.EndFill(); break;
			case PicassoFxLibrary.LineMethod:
				if ( !m.IsKind( a, PicassoFxOps.KindVector, "Line's start" ) || !m.IsKind( a + 1, PicassoFxOps.KindVector, "Line's end" ) ) return false;
				done = shape.Line( VectorAt( a ), VectorAt( a + 1 ) );
				break;
			case PicassoFxLibrary.Circle:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Circle( F( a ), count > 1 ? (int)F( a + 1 ) : 48 );
				break;
			case PicassoFxLibrary.Polygon:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Polygon( (int)F( a ), F( a + 1 ) );
				break;
			case PicassoFxLibrary.Star:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Star( (int)F( a ), F( a + 1 ), F( a + 2 ) );
				break;
			case PicassoFxLibrary.Arc:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Arc( F( a ), F( a + 1 ), F( a + 2 ), count > 3 ? (int)F( a + 3 ) : 24 );
				break;
			case PicassoFxLibrary.Rect:
				if ( !Numbers( a, count ) ) return false;
				done = shape.Rect( F( a ), F( a + 1 ) );
				break;
			case PicassoFxLibrary.AddShape:
			{
				var other = m.O[a] as PicassoFxShape;
				if ( other is null ) return m.Fail( "Add takes a shape first" );
				if ( !Numbers( a + 1, count - 1 ) ) return false;
				done = shape.Add( other, F( a + 1 ), F( a + 2 ), count > 3 ? F( a + 3 ) : 1f, count > 4 ? F( a + 4 ) : 0f );
				break;
			}
			case PicassoFxLibrary.Box:
				if ( !m.IsKind( a, PicassoFxOps.KindVector, "Box's centre" ) || !m.IsKind( a + 1, PicassoFxOps.KindVector, "Box's size" ) ) return false;
				done = shape.Box( VectorAt( a ), VectorAt( a + 1 ) );
				break;
			case PicassoFxLibrary.Ball:
				if ( !m.IsKind( a, PicassoFxOps.KindVector, "Ball's centre" ) || !m.IsNumber( a + 1, "Ball's radius" ) ) return false;
				done = shape.Ball( VectorAt( a ), F( a + 1 ) );
				break;
			case PicassoFxLibrary.Tube:
				if ( !m.IsKind( a, PicassoFxOps.KindVector, "Tube's start" ) || !m.IsKind( a + 1, PicassoFxOps.KindVector, "Tube's end" ) || !m.IsNumber( a + 2, "Tube's radius" ) ) return false;
				done = shape.Tube( VectorAt( a ), VectorAt( a + 1 ), F( a + 2 ) );
				break;
			case PicassoFxLibrary.Clear: shape.Clear(); break;
			case PicassoFxLibrary.Mirror: done = shape.Mirror(); break;
			default: return m.Fail( "A shape can't do that" );
		}

		if ( !m.Natives.Refused( shape, done ) ) return false;
		m.SetNil( at );
		return true;
	}

	bool Numbers( int first, int count )
	{
		for ( int i = 0; i < count; i++ )
		{
			if ( !_m.IsNumber( first + i, "Its value" ) ) return false;
		}

		return true;
	}

	bool Choice( int at, int kind, string what )
	{
		var m = _m;
		if ( m.K[at] == PicassoFxOps.KindChoice && (int)m.Y[at] == kind ) return true;
		return m.Fail( $"{what} must be one of {ChoiceSpace( kind )}" );
	}

	static string ChoiceSpace( int kind ) => kind == PicassoFxLibrary.ChoiceJoint ? "Joint.*" : kind == PicassoFxLibrary.ChoiceComesFrom ? "ComesFrom.*" : kind == PicassoFxLibrary.ChoiceFacing ? "Facing.*"
		: kind == PicassoFxLibrary.ChoiceShader ? "Shader.*" : kind == PicassoFxLibrary.ChoiceRhythm ? "Rhythm.*" : kind == PicassoFxLibrary.ChoiceColorMode ? "ColorMode.*"
		: kind == PicassoFxLibrary.ChoiceAlign ? "Align.*" : kind == PicassoFxLibrary.ChoiceWhen ? "When.*" : "Picture.* (or a shape)";

	// layer.Shader = Shader.LitSmoke; or by name, layer.Shader = "lit smoke"; an unknown name draws with Default and
	// says so in the code window (as Print does), never stopping the effect. Lights and drawn shapes take none.
	bool SetShader( PicassoFxLayer l, int v )
	{
		var m = _m;
		if ( l.Kind == PicassoFxLayer.KindGhost )
		{
			// A ghost is a body: Default draws it as a see-through glow; Rim glow, Dissolve, Glitter and Fire as the body overlay's looks
			if ( !Choice( v, PicassoFxLibrary.ChoiceShader, "A ghost's Shader" ) ) return false;
			var shader = (int)m.X[v];
			if ( shader != PicassoFxShaders.Default && PicassoFxOverlay.LookOfShader( shader ) < 0 ) return m.Fail( "A ghost draws with Shader.Default, Shader.Rim, Shader.Dissolve, Shader.Glitter or Shader.Fire" );
			l.ShaderId = shader;
			return true;
		}
		if ( l.Kind != PicassoFxLayer.KindSprite && l.Kind != PicassoFxLayer.KindTrail ) return m.Fail( "Only sprite, trail and ghost layers take a shader" );
		if ( m.K[v] == PicassoFxOps.KindText )
		{
			var name = (string)m.O[v];
			var id = PicassoFxShaders.Find( name );
			if ( id < 0 )
			{
				id = PicassoFxShaders.Default;
				m.Printed.Add( $"No shader called \"{name}\": drawn with Default" );
				if ( m.Printed.Count > PicassoFxNatives.MaxPrinted ) m.Printed.RemoveAt( 0 );
			}
			l.ShaderId = id;
			return true;
		}

		if ( !Choice( v, PicassoFxLibrary.ChoiceShader, "Shader" ) ) return false;
		l.ShaderId = (int)m.X[v];
		return true;
	}

	float F( int at ) => (float)_m.X[at];

	Vector3 VectorAt( int at ) => new Vector3( (float)_m.X[at], (float)_m.Y[at], (float)_m.Z[at] );

	Color ColourAt( int at ) => new Color( (float)_m.X[at], (float)_m.Y[at], (float)_m.Z[at], (float)_m.W[at] );

	void Vector( int at, Vector3 v ) => _m.SetVector( at, v.x, v.y, v.z );

	void Colour( int at, Color c ) => _m.SetColour( at, c.r, c.g, c.b, c.a );
}
