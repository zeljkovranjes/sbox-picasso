/// <summary>
/// The effect-code additions of batch 5 on the machine's registers, for <see cref="PicassoFxExtras"/>: anchors on the
/// wearer's gear (<c>Weapon.Part( "Magazine" )</c>, <c>Wear.Anchor( "beanie" )</c> or <c>Wear.Anchor( 0 )</c>,
/// <c>Wear.Count()</c>), what a shot hit (<c>shot.Normal</c>, <c>shot.HitKind</c>) and two of the wearer's saved
/// effects mixed by an amount (<c>Effect.Blend( "calm", "rage", amount )</c>). An anchor is a joint value: the part
/// or cosmetic it names gets a slot (<see cref="FirstPart"/>, <see cref="FirstWorn"/> on), and whoever runs the effect
/// finds the slot's thing on the wearer each frame. Each member call returns 1 done, 0 failed (the machine's fault is
/// set) or -1 not one of these.
/// </summary>
public sealed class PicassoFxGearCalls
{
	/// <summary>Joint values of weapon parts (<c>Weapon.Part</c>): this plus the part's slot, 8 of them.</summary>
	public const int FirstPart = 68;
	/// <summary>Joint values of worn cosmetics (<c>Wear.Anchor</c>): this plus the anchor's slot, 8 of them.</summary>
	public const int FirstWorn = 76;

	PicassoFxMachine _m;
	PicassoFxExtras _x;
	bool _saidSealed;
	bool _saidOther;
	bool _saidNested;
	// The last shot resolved for Normal and HitKind (one look a shot when its event didn't say)
	bool _shotKnown;
	Vector3 _shotFrom;
	Vector3 _shotTo;
	int _shotKind;
	Vector3 _shotNormal;

	public PicassoFxGearCalls( PicassoFxMachine machine, PicassoFxExtras extras )
	{
		_m = machine;
		_x = extras;
	}

	/// <summary>The weapon parts the effect named, by slot (cleaned names).</summary>
	public string[] PartNames { get; private set; } = new string[PicassoFxCaps.GearPartsPerEffect];
	public int PartCount { get; private set; }

	/// <summary>The worn cosmetics the effect named, by slot: a cleaned name, or null and the worn index.</summary>
	public string[] WornNames { get; private set; } = new string[PicassoFxCaps.GearWornPerEffect];
	public int[] WornIndex { get; private set; } = new int[PicassoFxCaps.GearWornPerEffect];
	public int WornCount { get; private set; }

	/// <summary>How many cosmetics the wearer wears (<c>Wear.Count()</c>), set by whoever runs the effect.</summary>
	public int Worn { get; set; }

	/// <summary>The effect's blend of two saved effects, null until <c>Effect.Blend</c>.</summary>
	public PicassoFxGearBlend Blend { get; private set; }

	/// <summary>The saved effects it may blend, set by whoever builds it (null: none).</summary>
	public PicassoFxGearSources Sources { get; set; }

	/// <summary>Set once the effect is built: a blend can no longer add layers.</summary>
	public bool Sealed { get; set; }

	/// <summary>Whether this script runs inside another's blend (it can't blend in turn).</summary>
	public bool Nested { get; set; }

	/// <summary>What a value of these is called in messages and <c>Print</c>; null when it isn't one.</summary>
	public static string Show( object o ) => o is PicassoFxGearBlend ? "Blend" : null;

	/// <summary>The joint value of a weapon part's or a worn cosmetic's slot, or whether a joint is one.</summary>
	public static bool IsPart( int joint ) => joint >= FirstPart && joint < FirstPart + PicassoFxCaps.GearPartsPerEffect;
	public static bool IsWorn( int joint ) => joint >= FirstWorn && joint < FirstWorn + PicassoFxCaps.GearWornPerEffect;

	/// <summary>The slot of weapon part <paramref name="name"/>, given one when new; -1 when the slots are full or the name is empty.</summary>
	public int PartSlot( string name )
	{
		var clean = PicassoFxGearMatch.Clean( name );
		if ( clean == "" ) return -1;
		for ( int i = 0; i < PartCount; i++ )
			if ( PartNames[i] == clean ) return i;
		if ( PartCount >= PicassoFxCaps.GearPartsPerEffect ) return -1;
		PartNames[PartCount] = clean;
		return PartCount++;
	}

	/// <summary>The slot of the worn cosmetic called <paramref name="name"/> (or, with null, the one worn at <paramref name="index"/>), given one when new; -1 when full.</summary>
	public int WornSlot( string name, int index )
	{
		var clean = name is null ? null : PicassoFxGearMatch.Clean( name );
		if ( clean == "" ) return -1;
		for ( int i = 0; i < WornCount; i++ )
			if ( clean is null ? WornNames[i] is null && WornIndex[i] == index : WornNames[i] == clean ) return i;
		if ( WornCount >= PicassoFxCaps.GearWornPerEffect ) return -1;
		WornNames[WornCount] = clean;
		WornIndex[WornCount] = clean is null ? index : -1;
		return WornCount++;
	}

	/// <summary>
	/// <paramref name="joint"/> of a script blended in, whose gear slots are <paramref name="other"/>'s, as a joint of
	/// this effect: its weapon parts and cosmetics named again here, its own chains' tips at its effect's joint
	/// (<paramref name="fallback"/>, the chest when that is an anchor too).
	/// </summary>
	public int Rename( int joint, PicassoFxGearCalls other, int fallback )
	{
		if ( !PicassoFxAnchors.Is( joint ) ) return joint;
		if ( IsPart( joint ) && joint - FirstPart < other.PartCount )
		{
			var slot = PartSlot( other.PartNames[joint - FirstPart] );
			return slot >= 0 ? FirstPart + slot : PicassoFxJoints.Muzzle;
		}
		if ( IsWorn( joint ) && joint - FirstWorn < other.WornCount )
		{
			var at = joint - FirstWorn;
			var slot = WornSlot( other.WornNames[at], other.WornIndex[at] );
			return slot >= 0 ? FirstWorn + slot : PicassoFxJoints.Head;
		}
		return fallback < 0 || PicassoFxAnchors.Is( fallback ) ? PicassoFxJoints.Chest : fallback;
	}

	// ---- Library functions

	/// <summary><c>Wear.Anchor( name | index )</c>, <c>Wear.Count()</c>; -1 when <paramref name="id"/> isn't one.</summary>
	public int Call( int id, int first, int count )
	{
		var m = _m;
		if ( id == PicassoFxExtraNames.WearCount )
		{
			m.SetNumber( first, Worn );
			return 1;
		}
		if ( id != PicassoFxExtraNames.WearAnchor ) return -1;

		int slot;
		if ( m.K[first] == PicassoFxOps.KindText )
		{
			var name = (string)m.O[first];
			if ( PicassoFxGearMatch.Clean( name ) == "" ) return m.Fail( "Wear.Anchor takes a cosmetic's name (\"beanie\", \"hat\", \"head\") or its place in what you wear (0 the first)" ) ? 1 : 0;
			slot = WornSlot( name, -1 );
		}
		else if ( m.K[first] == PicassoFxOps.KindNumber )
		{
			var x = m.X[first];
			if ( !double.IsFinite( x ) || x < 0 ) return m.Fail( "Wear.Anchor's place in what you wear is 0 or more (0 the first)" ) ? 1 : 0;
			slot = WornSlot( null, (int)Math.Min( Math.Floor( x ), PicassoFxCaps.GearWornMost - 1 ) );
		}
		else return m.Fail( "Wear.Anchor takes a cosmetic's name or its place in what you wear" ) ? 1 : 0;

		if ( slot < 0 )
		{
			_x.Say( $"An effect has {PicassoFxCaps.GearWornPerEffect} cosmetic anchors at most: this one sits at the head." );
			m.SetChoice( first, PicassoFxJoints.Head, PicassoFxLibrary.ChoiceJoint );
			return 1;
		}
		m.SetChoice( first, FirstWorn + slot, PicassoFxLibrary.ChoiceJoint );
		return 1;
	}

	// ---- Methods

	/// <summary><c>Weapon.Part( name )</c>, <c>Effect.Blend( from, to, amount )</c>.</summary>
	public int Method( int at, object o, int method, int count )
	{
		if ( method == PicassoFxExtraNames.PartMethod ) return Part( at, o ) ? 1 : 0;
		if ( method == PicassoFxExtraNames.BlendMethod ) return MakeBlend( at, o ) ? 1 : 0;
		return -1;
	}

	// Weapon.Part( "Magazine" ): the part's slot as a joint; past the slots, the muzzle
	bool Part( int at, object o )
	{
		var m = _m;
		if ( !(o is PicassoFxWeapon) ) return m.Fail( $"A {m.Show( at )} has no Part( name ): Weapon has" );
		if ( !m.IsKind( at + 1, PicassoFxOps.KindText, "Part's name" ) ) return false;
		var name = (string)m.O[at + 1];
		if ( PicassoFxGearMatch.Clean( name ) == "" ) return m.Fail( "Weapon.Part takes a part's name, as the Weapons page shows it (\"Body\", \"Magazine\", \"Grip\")" );
		var slot = PartSlot( name );
		if ( slot < 0 )
		{
			_x.Say( $"An effect has {PicassoFxCaps.GearPartsPerEffect} weapon parts at most: \"{Short( name )}\" sits at the muzzle." );
			m.SetChoice( at, PicassoFxJoints.Muzzle, PicassoFxLibrary.ChoiceJoint );
			return true;
		}
		m.SetChoice( at, FirstPart + slot, PicassoFxLibrary.ChoiceJoint );
		return true;
	}

	// Effect.Blend( "calm", "rage", amount ): made once at the top (both built once), its amount set on every call
	bool MakeBlend( int at, object o )
	{
		var m = _m;
		if ( !(o is PicassoFxEffect) ) return m.Fail( $"A {m.Show( at )} has no Blend( from, to, amount ): Effect has" );
		if ( !m.IsKind( at + 1, PicassoFxOps.KindText, "Blend's first effect" ) || !m.IsKind( at + 2, PicassoFxOps.KindText, "Blend's second effect" ) || !m.IsNumber( at + 3, "Blend's amount" ) ) return false;
		var from = (string)m.O[at + 1];
		var to = (string)m.O[at + 2];
		var x = m.X[at + 3];
		var amount = double.IsFinite( x ) ? (float)Math.Clamp( x, 0.0, 1.0 ) : 0f;

		if ( Blend is not null )
		{
			if ( !Blend.Is( from, to ) && !_saidOther )
			{
				_saidOther = true;
				_x.Say( $"An effect blends {PicassoFxCaps.BlendsPerEffect} pair at most: \"{Short( from )}\" and \"{Short( to )}\" are left out, \"{Blend.From}\" and \"{Blend.To}\" go on." );
			}
			Blend.Mix( amount );
			m.SetObject( at, PicassoFxOps.KindObject, Blend );
			return true;
		}

		Blend = new PicassoFxGearBlend( from, to );
		m.SetObject( at, PicassoFxOps.KindObject, Blend );
		var why = Why( from, to );
		if ( why is null ) why = Blend.Make( m.Library, Sources.Of( from ), Sources.Of( to ), m.Effect, this, amount );
		else Blend.Mix( amount );
		if ( why is not null ) _x.Say( why + "." );
		return true;
	}

	// Why the pair can't blend here, or null when it can
	string Why( string from, string to )
	{
		if ( Nested )
		{
			if ( _saidNested ) return null;
			_saidNested = true;
			return "A blended effect doesn't blend others in turn: its Effect.Blend is left out";
		}
		if ( Sealed )
		{
			if ( _saidSealed ) return null;
			_saidSealed = true;
			return "Effect.Blend makes its layers as the effect is built: call it at the top of the script, then set its Amount";
		}
		if ( Sources is null || Sources.Of( from ) is null ) return $"No saved effect of yours called \"{Short( from )}\": Effect.Blend takes names from your Effects library";
		if ( Sources.Of( to ) is null ) return $"No saved effect of yours called \"{Short( to )}\": Effect.Blend takes names from your Effects library";
		if ( Sources.TooLong ) return $"This effect and the two it blends are {Sources.Length} characters together, {PicassoFxCompiler.MaxSourceLength} at most: nothing blends";
		return null;
	}

	// ---- Members

	/// <summary><c>shot.HitKind</c>, <c>shot.Normal</c>, <c>blend.Amount</c>.</summary>
	public int Get( int at, object o, int member )
	{
		var m = _m;
		var shot = o as PicassoFxShot;
		if ( shot is not null && (member == PicassoFxExtraNames.HitKindField || member == PicassoFxLibrary.Normal) )
		{
			Resolve( shot );
			if ( member == PicassoFxExtraNames.HitKindField ) m.SetChoice( at, _shotKind, PicassoFxExtraNames.ChoiceHitKind );
			else m.SetVector( at, _shotNormal.x, _shotNormal.y, _shotNormal.z );
			return 1;
		}
		var blend = o as PicassoFxGearBlend;
		if ( blend is not null && member == PicassoFxLibrary.Amount )
		{
			m.SetNumber( at, blend.Amount );
			return 1;
		}
		return -1;
	}

	/// <summary><c>blend.Amount = 0.5;</c></summary>
	public int Set( object o, int member, int v )
	{
		var blend = o as PicassoFxGearBlend;
		if ( blend is null || member != PicassoFxLibrary.Amount ) return -1;
		if ( !_m.IsNumber( v, "A blend's Amount" ) ) return 0;
		blend.Mix( (float)_m.X[v] );
		return 1;
	}

	// What a shot hit and the surface's way out there: from its event when it says (shots traced here), else one look at
	// the static world at its end (a shot heard from its player): a world surface there is the world, else a prop
	void Resolve( PicassoFxShot shot )
	{
		if ( _shotKnown && _shotFrom == shot.From && _shotTo == shot.To ) return;
		_shotKnown = true;
		_shotFrom = shot.From;
		_shotTo = shot.To;
		var way = shot.To - shot.From;
		var length = way.Length;
		var back = length > 0.001f && PicassoFxCaps.Finite( way ) ? -way / length : new Vector3( 0f, 0f, 1f );
		if ( !shot.Hit )
		{
			_shotKind = PicassoFxShot.HitNone;
			_shotNormal = Vector3.Zero;
			return;
		}
		if ( shot.HitKind != PicassoFxShot.HitNone )
		{
			_shotKind = shot.HitKind;
			_shotNormal = shot.Normal.LengthSquared > 0.0001f && PicassoFxCaps.Finite( shot.Normal ) ? shot.Normal.Normal : back;
			return;
		}
		var w = _x.World;
		var start = shot.To + back * 4f;
		var end = shot.To - back * 4f;
		if ( w is not null && PicassoFxCaps.Finite( start ) && w.Probe( start.x, start.y, start.z, end.x, end.y, end.z ) )
		{
			_shotKind = PicassoFxShot.HitWorld;
			var n = new Vector3( w.NormalX, w.NormalY, w.NormalZ );
			_shotNormal = n.LengthSquared > 0.0001f && PicassoFxCaps.Finite( n ) ? n.Normal : back;
			return;
		}
		_shotKind = PicassoFxShot.HitProp;
		_shotNormal = back;
	}

	static string Short( string text ) => text is null ? "" : text.Length > 32 ? text.Substring( 0, 32 ) : text;
}
