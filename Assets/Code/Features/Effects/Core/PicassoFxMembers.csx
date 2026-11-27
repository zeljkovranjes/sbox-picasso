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
			case PicassoFxLibrary.Solid: m.SetBool( at, l.Solid ); return true;
			case PicassoFxLibrary.Picture: m.SetChoice( at, l.Picture, PicassoFxLibrary.ChoicePicture ); return true;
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
		}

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
				if ( !Choice( v, PicassoFxLibrary.ChoicePicture, "Picture" ) ) return false;
				l.Picture = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Facing:
				if ( !Choice( v, PicassoFxLibrary.ChoiceFacing, "Facing" ) ) return false;
				l.Facing = (int)m.X[v];
				return true;
			case PicassoFxLibrary.Fill:
			case PicassoFxLibrary.Follow:
			case PicassoFxLibrary.Solid:
			{
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "It" ) ) return false;
				var on = m.X[v] != 0;
				if ( member == PicassoFxLibrary.Fill ) l.Fill = on;
				else if ( member == PicassoFxLibrary.Follow ) l.Follow = on;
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
				s.OutR[i] = Math.Clamp( (float)m.X[v], 0f, 1f );
				s.OutG[i] = Math.Clamp( (float)m.Y[v], 0f, 1f );
				s.OutB[i] = Math.Clamp( (float)m.Z[v], 0f, 1f );
				return true;
			case PicassoFxLibrary.Offset:
				if ( !m.IsKind( v, PicassoFxOps.KindVector, "A sprite's Offset" ) ) return false;
				s.OutX[i] = Math.Clamp( (float)m.X[v], -96f, 96f );
				s.OutY[i] = Math.Clamp( (float)m.Y[v], -96f, 96f );
				s.OutZ[i] = Math.Clamp( (float)m.Z[v], -96f, 96f );
				return true;
		}

		if ( !m.IsNumber( v, "It" ) ) return false;
		var n = (float)m.X[v];
		if ( n != n ) n = 0f;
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
				e.Offset = new Vector3( Math.Clamp( o.x, -most, most ), Math.Clamp( o.y, -most, most ), Math.Clamp( o.z, -most, most ) );
				return true;
			}
			case PicassoFxLibrary.Hidden:
				if ( !m.IsKind( v, PicassoFxOps.KindBool, "Effect.Hidden" ) ) return false;
				if ( m.X[v] != 0 ) e.Hide();
				else e.Show( 0f );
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
		}

		return m.Fail( "A skin part's Color and Finish can be set" );
	}

	/// <summary>Calls method <paramref name="method"/> on the value at <paramref name="at"/> with the <paramref name="count"/> values after it; the result goes at <paramref name="at"/>.</summary>
	public bool Call( int at, int method, int count )
	{
		var m = _m;
		var o = m.K[at] == PicassoFxOps.KindObject ? m.O[at] : null;
		var a = at + 1;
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
			layer.Swarm.EmitAt( VectorAt( a ), (int)m.X[a + 1] );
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

	static string ChoiceSpace( int kind ) => kind == PicassoFxLibrary.ChoiceJoint ? "Joint.*" : kind == PicassoFxLibrary.ChoiceComesFrom ? "ComesFrom.*" : kind == PicassoFxLibrary.ChoiceFacing ? "Facing.*" : "Picture.*";

	float F( int at ) => (float)_m.X[at];

	Vector3 VectorAt( int at ) => new Vector3( (float)_m.X[at], (float)_m.Y[at], (float)_m.Z[at] );

	Color ColourAt( int at ) => new Color( (float)_m.X[at], (float)_m.Y[at], (float)_m.Z[at], (float)_m.W[at] );

	void Vector( int at, Vector3 v ) => _m.SetVector( at, v.x, v.y, v.z );

	void Colour( int at, Color c ) => _m.SetColour( at, c.r, c.g, c.b, c.a );
}
