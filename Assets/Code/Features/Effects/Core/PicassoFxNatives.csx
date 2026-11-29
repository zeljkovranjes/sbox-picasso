/// <summary>
/// The library functions an effect script calls (<c>Sprite()</c>, <c>Math.Sin</c>, <c>Color.Parse</c>,
/// <c>Shapes.Heart</c>, ...), working on the machine's registers: arguments from <c>first</c> on, the result written
/// at <c>first</c>. Argument counts were checked when the script compiled; kinds are checked here.
/// </summary>
public sealed class PicassoFxNatives
{
	public const int MaxListCreate = 1024;
	public const int MaxPrinted = 20;

	PicassoFxMachine _m;
	PicassoFxStockShapes _stock = new PicassoFxStockShapes();
	// Each stock shape is made once per effect: the script's own copy, so using one every frame allocates nothing
	List<PicassoFxShape> _stockMade = new List<PicassoFxShape>();

	public PicassoFxNatives( PicassoFxMachine machine )
	{
		_m = machine;
	}

	public bool Call( int id, int first, int count )
	{
		var m = _m;
		if ( id >= PicassoFxExtraNames.FirstId ) return m.Extras.Call( id, first, count );
		if ( id >= PicassoFxLibrary.StockShape && id < PicassoFxLibrary.StockShape + m.Library.StockNames.Count ) return Stock( id - PicassoFxLibrary.StockShape, first );

		switch ( id )
		{
			case PicassoFxLibrary.SpriteLayer: return Layer( first, PicassoFxLayer.KindSprite );
			case PicassoFxLibrary.LightLayer: return Layer( first, PicassoFxLayer.KindLight );
			case PicassoFxLibrary.TrailLayer: return Layer( first, PicassoFxLayer.KindTrail );
			case PicassoFxLibrary.BeamLayer:
				if ( CountOf( PicassoFxLayer.KindBeam ) >= PicassoFxCaps.BeamsPerEffect ) return m.Fail( $"An effect has at most {PicassoFxCaps.BeamsPerEffect} beams" );
				return Layer( first, PicassoFxLayer.KindBeam );
			case PicassoFxLibrary.GhostLayer:
				if ( CountOf( PicassoFxLayer.KindGhost ) >= PicassoFxCaps.GhostLayersPerEffect ) return m.Fail( $"An effect has at most {PicassoFxCaps.GhostLayersPerEffect} ghost layer" );
				return Layer( first, PicassoFxLayer.KindGhost );
			case PicassoFxLibrary.ShapesSlash:
			{
				if ( !Numbers( first, 2, "Slash's values" ) ) return false;
				var arc = (float)m.X[first];
				var width = (float)m.X[first + 1];
				var shape = MakeShape( first );
				if ( shape is null ) return false;
				PicassoFxStockShapes.Slash( shape, arc, width );
				return true;
			}
			case PicassoFxLibrary.KeyHeld:
			case PicassoFxLibrary.KeyHeldFor:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "The key" ) ) return false;
				var key = (string)m.O[first];
				var keys = m.Effect.Keys;
				if ( id == PicassoFxLibrary.KeyHeld ) m.SetBool( first, keys.Held( key ) );
				else m.SetNumber( first, keys.HeldFor( key, m.Effect.Clock ) );
				return true;
			}
			case PicassoFxLibrary.FaceSet:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Face.Set's name" ) || !m.IsNumber( first + 1, "Face.Set's amount" ) ) return false;
				if ( !m.Effect.Face.Set( (string)m.O[first], (float)m.X[first + 1] ) ) Say( $"An effect sets at most {PicassoFxFace.Most} face shapes, each named in {PicassoFxFace.LongestName} letters" );
				m.SetNil( first );
				return true;
			}
			case PicassoFxLibrary.FaceGet:
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Face.Get's name" ) ) return false;
				m.SetNumber( first, m.Effect.Face.Get( (string)m.O[first] ) );
				return true;
			case PicassoFxLibrary.FaceReset:
				m.Effect.Face.Reset();
				m.SetNil( first );
				return true;
			case PicassoFxLibrary.DrawLayer:
			{
				var shape = m.O[first] as PicassoFxShape;
				if ( shape is null ) return m.Fail( $"Draw takes a shape, not a {m.KindName( m.K[first] )}" );
				if ( !Layer( first, PicassoFxLayer.KindDraw ) ) return false;
				((PicassoFxLayer)m.O[first]).Shape = shape;
				return true;
			}
			case PicassoFxLibrary.NewShape: return MakeShape( first ) is not null;
			case PicassoFxLibrary.MakeColor:
				if ( !Numbers( first, count, "Color's values" ) ) return false;
				m.SetColour( first, m.X[first], m.X[first + 1], m.X[first + 2], count > 3 ? m.X[first + 3] : 1 );
				return true;
			case PicassoFxLibrary.MakeVector:
				if ( !Numbers( first, 3, "Vector3's values" ) ) return false;
				m.SetVector( first, m.X[first], m.X[first + 1], m.X[first + 2] );
				return true;
			case PicassoFxLibrary.Print:
				m.Printed.Add( m.Show( first ) );
				if ( m.Printed.Count > MaxPrinted ) m.Printed.RemoveAt( 0 );
				m.SetNil( first );
				return true;
			case PicassoFxLibrary.ColorParse: return Parse( first );
			case PicassoFxLibrary.ColorFromHsv: return Hsv( first, count );
			case PicassoFxLibrary.ColorLerp:
			case PicassoFxLibrary.VectorLerp:
			{
				var kind = id == PicassoFxLibrary.ColorLerp ? PicassoFxOps.KindColour : PicassoFxOps.KindVector;
				if ( !m.IsKind( first, kind, "Lerp's first value" ) || !m.IsKind( first + 1, kind, "Lerp's second value" ) || !m.IsNumber( first + 2, "Lerp's amount" ) ) return false;
				var t = m.X[first + 2];
				m.X[first] += (m.X[first + 1] - m.X[first]) * t;
				m.Y[first] += (m.Y[first + 1] - m.Y[first]) * t;
				m.Z[first] += (m.Z[first + 1] - m.Z[first]) * t;
				m.W[first] += (m.W[first + 1] - m.W[first]) * t;
				return true;
			}
			case PicassoFxLibrary.VectorDot:
			case PicassoFxLibrary.VectorCross:
			case PicassoFxLibrary.VectorDistance: return VectorMaths( id, first );
			case PicassoFxLibrary.ListCreate:
			{
				if ( !m.IsNumber( first, "List.Create's count" ) ) return false;
				var size = (int)m.X[first];
				if ( size < 0 || size > MaxListCreate ) return m.Fail( $"List.Create makes 0 to {MaxListCreate} values" );
				if ( !m.CountListValues( size ) ) return false;
				var list = new PicassoFxList( size );
				var v = first + 1;
				for ( int i = 0; i < size; i++ )
				{
					list.K[i] = m.K[v];
					list.X[i] = m.X[v];
					list.Y[i] = m.Y[v];
					list.Z[i] = m.Z[v];
					list.W[i] = m.W[v];
					list.O[i] = m.O[v];
				}

				m.SetObject( first, PicassoFxOps.KindList, list );
				return true;
			}
			case PicassoFxLibrary.ShapesPolygon:
			{
				if ( !m.IsNumber( first, "Polygon's sides" ) ) return false;
				var sides = (int)m.X[first];
				var shape = MakeShape( first );
				return shape is not null && Refused( shape, shape.Polygon( sides, 1f ) );
			}
			case PicassoFxLibrary.ShapesStar:
			{
				if ( !Numbers( first, 2, "Star's values" ) ) return false;
				var tips = (int)m.X[first];
				var inner = (float)m.X[first + 1];
				var shape = MakeShape( first );
				return shape is not null && Refused( shape, shape.Star( tips, 1f, inner ) );
			}
			case PicassoFxLibrary.Tracer:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindVector, "Tracer's start" ) || !m.IsKind( first + 1, PicassoFxOps.KindVector, "Tracer's end" ) ) return false;
				if ( count > 2 && !m.IsKind( first + 2, PicassoFxOps.KindColour, "Tracer's colour" ) ) return false;
				if ( count > 3 && !m.IsNumber( first + 3, "Tracer's width" ) ) return false;
				var colour = count > 2 ? PicassoFxLayer.CleanColour( new Color( (float)m.X[first + 2], (float)m.Y[first + 2], (float)m.Z[first + 2], (float)m.W[first + 2] ) ) : new Color( 1f, 0.92f, 0.65f, 1f );
				var width = count > 3 ? (float)m.X[first + 3] : 1.2f;
				m.Effect.Tracers.Add( VectorAt( first ), VectorAt( first + 1 ), colour, width );
				m.SetNil( first );
				return true;
			}
			case PicassoFxLibrary.SkinPart:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Skin.Part's name" ) ) return false;
				var part = m.Effect.Skin.Part( (string)m.O[first] );
				if ( part is null ) return m.Fail( $"An effect changes at most {PicassoFxSkin.MaxParts} parts" );
				m.SetObject( first, PicassoFxOps.KindObject, part );
				return true;
			}
			case PicassoFxLibrary.WeaponPart:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Part's name" ) ) return false;
				var name = ((string)m.O[first]).Trim();
				if ( name == "" ) return m.Fail( "Part( … ) needs the part's name, like Part( \"Front\" )" );
				var part = m.Effect.Skin.Part( PicassoFxSkin.WeaponPrefix + name );
				if ( part is null ) return m.Fail( $"An effect changes at most {PicassoFxSkin.MaxParts} parts" );
				m.SetObject( first, PicassoFxOps.KindObject, part );
				return true;
			}
			case PicassoFxLibrary.WeaponWhole:
			{
				var part = m.Effect.Skin.Part( PicassoFxSkin.WholeWeapon );
				if ( part is null ) return m.Fail( $"An effect changes at most {PicassoFxSkin.MaxParts} parts" );
				m.SetObject( first, PicassoFxOps.KindObject, part );
				return true;
			}
			case PicassoFxLibrary.SkinRevert:
			{
				if ( count > 0 && !m.IsNumber( first, "Skin.Revert's seconds" ) ) return false;
				var seconds = count > 0 ? (float)Math.Clamp( m.X[first], 0.0, 3600.0 ) : 0f;
				var skin = m.Effect.Skin;
				if ( seconds <= 0f ) skin.Clear();
				else skin.RevertAt = m.Effect.T + seconds;
				m.SetNil( first );
				return true;
			}
			case PicassoFxLibrary.StickersFlash:
				return StickerCall( first, count, "Flash", false );
			case PicassoFxLibrary.StickersGlow:
				return StickerCall( first, count, "Glow", false );
			case PicassoFxLibrary.StickersRun:
				return StickerCall( first, count, "BorderRun", false );
			case PicassoFxLibrary.StickersMaterial:
				return StickerCall( first, count, "Material", true );
			case PicassoFxLibrary.StickersColour:
				return StickerCall( first, count, "Colour", true );
			case PicassoFxLibrary.StickersBorder:
				return StickerCall( first, count, "Effect", true );
			case PicassoFxLibrary.JointOf:
			{
				if ( !m.IsKind( first, PicassoFxOps.KindText, "Joint.Of's part" ) ) return false;
				m.SetChoice( first, JointOfPart( (string)m.O[first] ), PicassoFxLibrary.ChoiceJoint );
				return true;
			}
		}

		return Maths( id, first );
	}

	// The joint a body part ("head", "hands", ...) is shown on; the chest for any other
	static int JointOfPart( string part )
	{
		switch ( (part ?? "").Trim().ToLowerInvariant() )
		{
			case "head": return PicassoFxJoints.Head;
			case "face": return PicassoFxJoints.Eyes;
			case "arms": return PicassoFxJoints.RightElbow;
			case "hands": return PicassoFxJoints.RightHand;
			case "legs": return PicassoFxJoints.RightKnee;
			case "feet": return PicassoFxJoints.Ground;
			case "weapon": return PicassoFxJoints.Weapon;
		}
		return PicassoFxJoints.Chest;
	}

	Vector3 VectorAt( int at ) => new Vector3( (float)_m.X[at], (float)_m.Y[at], (float)_m.Z[at] );

	bool Maths( int id, int first )
	{
		var m = _m;
		if ( !m.IsNumber( first, "Its value" ) ) return false;
		var x = m.X[first];
		var y = 0.0;
		var z = 0.0;
		var arity = m.Library.MostArguments[id];
		if ( arity >= 2 && (id != PicassoFxLibrary.Noise || m.K[first + 1] == PicassoFxOps.KindNumber) )
		{
			if ( id != PicassoFxLibrary.Noise && !m.IsNumber( first + 1, "Its second value" ) ) return false;
			y = m.X[first + 1];
		}

		if ( arity >= 3 )
		{
			if ( !m.IsNumber( first + 2, "Its third value" ) ) return false;
			z = m.X[first + 2];
		}

		double result;
		switch ( id )
		{
			case PicassoFxLibrary.Abs: result = Math.Abs( x ); break;
			case PicassoFxLibrary.Sign: result = Math.Sign( x ); break;
			case PicassoFxLibrary.Floor: result = Math.Floor( x ); break;
			case PicassoFxLibrary.Ceiling: result = Math.Ceiling( x ); break;
			case PicassoFxLibrary.Round: result = Math.Round( x ); break;
			case PicassoFxLibrary.Frac: result = x - Math.Floor( x ); break;
			case PicassoFxLibrary.Min: result = Math.Min( x, y ); break;
			case PicassoFxLibrary.Max: result = Math.Max( x, y ); break;
			case PicassoFxLibrary.Clamp: result = y <= z ? Math.Clamp( x, y, z ) : y; break;
			case PicassoFxLibrary.Lerp: result = x + (y - x) * z; break;
			case PicassoFxLibrary.Sin: result = Math.Sin( x ); break;
			case PicassoFxLibrary.Cos: result = Math.Cos( x ); break;
			case PicassoFxLibrary.Tan: result = Math.Tan( x ); break;
			case PicassoFxLibrary.Atan2: result = Math.Atan2( x, y ); break;
			case PicassoFxLibrary.Sqrt: result = Math.Sqrt( Math.Max( x, 0 ) ); break;
			case PicassoFxLibrary.Pow: result = Math.Pow( x, y ); break;
			case PicassoFxLibrary.Exp: result = Math.Exp( Math.Min( x, 700 ) ); break;
			case PicassoFxLibrary.SmoothStep:
			{
				double f = y == x ? 0.0 : Math.Clamp( (z - x) / (y - x), 0.0, 1.0 );
				result = f * f * (3 - 2 * f);
				break;
			}
			case PicassoFxLibrary.Noise: result = Noise( x, y ); break;
			case PicassoFxLibrary.RandomNumber: result = PicassoFxRandom.Hash( x ); break;
			default: return m.Fail( "Unknown library function" );
		}

		// Nothing is ever NaN or infinite
		if ( result != result || result > 1e300 || result < -1e300 ) result = 0;
		m.SetNumber( first, result );
		return true;
	}

	// Smooth value noise from -1 to 1
	static double Noise( double x, double y )
	{
		var ix = Math.Floor( x );
		var iy = Math.Floor( y );
		var fx = x - ix;
		var fy = y - iy;
		fx = fx * fx * (3 - 2 * fx);
		fy = fy * fy * (3 - 2 * fy);
		var a = Corner( ix, iy );
		var b = Corner( ix + 1, iy );
		var c = Corner( ix, iy + 1 );
		var d = Corner( ix + 1, iy + 1 );
		var top = a + (b - a) * fx;
		var bottom = c + (d - c) * fx;
		return (top + (bottom - top) * fy) * 2 - 1;
	}

	static double Corner( double x, double y ) => PicassoFxRandom.Hash( x * 0.7919 + y * 13.13 );

	// Stickers.X( [value,] seconds [, sticker] ): queued on the effect for the stickers feature (the newest 16 a frame)
	bool StickerCall( int first, int count, string action, bool hasValue )
	{
		var m = _m;
		var at = first;
		var call = new PicassoFxStickerCall();
		call.Action = action;
		if ( hasValue )
		{
			if ( action == "Colour" )
			{
				if ( !m.IsKind( at, PicassoFxOps.KindColour, "Stickers.Colour's colour" ) ) return false;
				call.Value = "#" + Hex2( m.X[at] ) + Hex2( m.Y[at] ) + Hex2( m.Z[at] );
			}
			else
			{
				if ( !m.IsKind( at, PicassoFxOps.KindText, action == "Material" ? "Stickers.Material's material" : "Stickers.Border's effect" ) ) return false;
				call.Value = (string)m.O[at] ?? "";
				if ( call.Value.Length > 32 ) call.Value = call.Value.Substring( 0, 32 );
				call.Border = action == "Effect";
			}
			at++;
		}

		if ( !m.IsNumber( at, "the seconds" ) ) return false;
		call.Seconds = (float)Math.Clamp( m.X[at], 0.05, 30.0 );
		if ( first + count > at + 1 )
		{
			if ( !m.IsNumber( at + 1, "the sticker's number" ) ) return false;
			call.Index = (int)Math.Clamp( m.X[at + 1], 0.0, 64.0 ) - 1;
		}

		var calls = m.Effect.StickerCalls;
		if ( calls.Count >= PicassoFxStickerCall.MaxPerFrame ) calls.RemoveAt( 0 );
		calls.Add( call );
		m.SetNil( first );
		return true;
	}

	static string Hex2( double channel ) => ( (int)Math.Clamp( channel * 255.0 + 0.5, 0.0, 255.0 ) ).ToString( "x2" );

	bool Numbers( int first, int count, string what )
	{
		for ( int i = 0; i < count; i++ )
		{
			if ( !_m.IsNumber( first + i, what ) ) return false;
		}

		return true;
	}

	// How many layers of kind the effect has made
	int CountOf( int kind )
	{
		var count = 0;
		var layers = _m.Effect.Layers;
		for ( int i = 0; i < layers.Count; i++ ) if ( layers[i].Kind == kind ) count++;
		return count;
	}

	/// <summary>Shows a note in the code window, as <c>Print</c> does, without stopping the effect.</summary>
	public void Say( string note )
	{
		var printed = _m.Printed;
		if ( printed.Count > 0 && printed[printed.Count - 1] == note ) return;
		printed.Add( note );
		if ( printed.Count > MaxPrinted ) printed.RemoveAt( 0 );
	}

	bool Layer( int at, int kind )
	{
		var m = _m;
		if ( m.Effect.Layers.Count >= PicassoFxEffect.MaxLayers ) return m.Fail( $"An effect has at most {PicassoFxEffect.MaxLayers} layers" );
		var layer = new PicassoFxLayer( kind );
		m.Effect.Layers.Add( layer );
		m.SetObject( at, PicassoFxOps.KindObject, layer );
		return true;
	}

	/// <summary>A new empty shape for the script, at <paramref name="at"/>; null (and a fault) past the most.</summary>
	public PicassoFxShape MakeShape( int at )
	{
		var m = _m;
		if ( m.ShapesMade >= PicassoFxMachine.MaxShapes )
		{
			m.Fail( $"An effect makes at most {PicassoFxMachine.MaxShapes} shapes" );
			return null;
		}

		var shape = new PicassoFxShape();
		shape.Id = ++m.ShapesMade;
		m.Effect.Shapes.Add( shape );
		m.SetObject( at, PicassoFxOps.KindObject, shape );
		return shape;
	}

	bool Stock( int index, int at )
	{
		while ( _stockMade.Count <= index ) _stockMade.Add( null );
		var shape = _stockMade[index];
		if ( shape is null )
		{
			shape = MakeShape( at );
			if ( shape is null ) return false;
			_stock.Draw( index, shape );
			_stockMade[index] = shape;
			return true;
		}

		_m.SetObject( at, PicassoFxOps.KindObject, shape );
		return true;
	}

	/// <summary>Fails with the shape's reason when <paramref name="done"/> is false.</summary>
	public bool Refused( PicassoFxShape shape, bool done ) => done || _m.Fail( shape.Refusal ?? "The shape refused it" );

	// "#rgb", "#rrggbb" or "#rrggbbaa"
	bool Parse( int at )
	{
		var m = _m;
		if ( !m.IsKind( at, PicassoFxOps.KindText, "Color.Parse's value" ) ) return false;
		var text = (string)m.O[at];
		var start = text.StartsWith( "#" ) ? 1 : 0;
		var digits = text.Length - start;
		if ( digits != 3 && digits != 6 && digits != 8 ) return m.Fail( $"'{text}' isn't a colour like #ffcc33" );

		var values = new double[4];
		values[3] = 1;
		var width = digits == 3 ? 1 : 2;
		for ( int c = 0; c < digits / width; c++ )
		{
			var v = 0;
			for ( int k = 0; k < width; k++ )
			{
				var h = Hex( text[start + c * width + k] );
				if ( h < 0 ) return m.Fail( $"'{text}' isn't a colour like #ffcc33" );
				v = v * 16 + h;
			}

			values[c] = width == 1 ? v / 15.0 : v / 255.0;
		}

		m.SetColour( at, values[0], values[1], values[2], values[3] );
		return true;
	}

	static int Hex( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}

	// Hue in degrees, saturation and value 0 to 1
	bool Hsv( int at, int count )
	{
		var m = _m;
		if ( !Numbers( at, count, "FromHsv's values" ) ) return false;
		var h = (m.X[at] % 360 + 360) % 360 / 60;
		double s = Math.Clamp( m.X[at + 1], 0.0, 1.0 );
		double v = Math.Clamp( m.X[at + 2], 0.0, 1.0 );
		double a = count > 3 ? m.X[at + 3] : 1.0;
		int sector = ((int)Math.Floor( h )) % 6;
		var f = h - Math.Floor( h );
		var p = v * (1 - s);
		var q = v * (1 - s * f);
		var t = v * (1 - s * (1 - f));
		switch ( sector )
		{
			case 0: m.SetColour( at, v, t, p, a ); break;
			case 1: m.SetColour( at, q, v, p, a ); break;
			case 2: m.SetColour( at, p, v, t, a ); break;
			case 3: m.SetColour( at, p, q, v, a ); break;
			case 4: m.SetColour( at, t, p, v, a ); break;
			default: m.SetColour( at, v, p, q, a ); break;
		}

		return true;
	}

	bool VectorMaths( int id, int at )
	{
		var m = _m;
		if ( !m.IsKind( at, PicassoFxOps.KindVector, "Its first value" ) || !m.IsKind( at + 1, PicassoFxOps.KindVector, "Its second value" ) ) return false;
		var ax = m.X[at];
		var ay = m.Y[at];
		var az = m.Z[at];
		var bx = m.X[at + 1];
		var by = m.Y[at + 1];
		var bz = m.Z[at + 1];
		if ( id == PicassoFxLibrary.VectorDot ) m.SetNumber( at, ax * bx + ay * by + az * bz );
		else if ( id == PicassoFxLibrary.VectorCross ) m.SetVector( at, ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx );
		else m.SetNumber( at, Math.Sqrt( (ax - bx) * (ax - bx) + (ay - by) * (ay - by) + (az - bz) * (az - bz) ) );
		return true;
	}
}
