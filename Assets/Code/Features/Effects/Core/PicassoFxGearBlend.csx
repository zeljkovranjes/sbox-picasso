/// <summary>
/// Two of the wearer's saved effects mixed by an amount (<c>Effect.Blend( "calm", "rage", amount )</c>, a script's
/// <c>Blend</c>): each is compiled and built once, in its own machine, and its layers are paired by order. Each pair of
/// the same kind becomes one layer of the effect whose numbers (size, speed, amount, offset, ...) go between the two and
/// whose colours mix; what can't go between (picture, shader, shape, joint, the layer's added settings) is the first's
/// below half and the second's from half on. A layer without a partner of its kind fades out (the first's) or in (the
/// second's). Only the amount changes later: <see cref="Mix"/> sets the layers again when it does, and nothing of the
/// two scripts runs while the effect plays (their functions, timers and knobs stay at their tops' work).
/// </summary>
public sealed class PicassoFxGearBlend
{
	PicassoFxEffect _a;
	PicassoFxEffect _b;
	// Per made layer: the first's and second's layer (null when it has no partner), and which extras it shows
	List<PicassoFxLayer> _made = new List<PicassoFxLayer>();
	List<PicassoFxLayer> _from = new List<PicassoFxLayer>();
	List<PicassoFxLayer> _to = new List<PicassoFxLayer>();
	bool _mixed;

	/// <summary>The two names as the script gave them.</summary>
	public string From { get; private set; } = "";
	public string To { get; private set; } = "";

	/// <summary>How far from the first (0) to the second (1) it is.</summary>
	public float Amount { get; private set; }

	/// <summary>The layers it made in the effect.</summary>
	public int LayerCount => _made.Count;

	public PicassoFxGearBlend( string from, string to )
	{
		From = from ?? "";
		To = to ?? "";
	}

	/// <summary>Whether it blends <paramref name="from"/> into <paramref name="to"/> (case and spaces aside).</summary>
	public bool Is( string from, string to ) => PicassoFxGearMatch.Clean( from ) == PicassoFxGearMatch.Clean( From ) && PicassoFxGearMatch.Clean( to ) == PicassoFxGearMatch.Clean( To );

	/// <summary>
	/// Compiles and builds <paramref name="sourceA"/> and <paramref name="sourceB"/> (within
	/// <see cref="PicassoFxCaps.BlendBuildInstructions"/> together) and adds the mixed layers to <paramref name="host"/>,
	/// at <paramref name="amount"/>. Returns why it couldn't, or null. <paramref name="gear"/> is the host's own weapon-part
	/// and cosmetic anchors, which the two scripts' anchors are named again in.
	/// </summary>
	public string Make( PicassoFxLibrary library, string sourceA, string sourceB, PicassoFxEffect host, PicassoFxGearCalls gear, float amount )
	{
		var compiler = new PicassoFxCompiler( library );
		var budget = PicassoFxCaps.BlendBuildInstructions;
		var ma = Build( library, compiler, sourceA, From, budget );
		if ( ma is null ) return _why;
		var mb = Build( library, compiler, sourceB, To, budget - ma.Used );
		if ( mb is null ) return _why;
		_a = ma.Effect;
		_b = mb.Effect;

		var count = Math.Max( _a.Layers.Count, _b.Layers.Count );
		var needed = 0;
		for ( int i = 0; i < count; i++ )
		{
			var a = i < _a.Layers.Count ? _a.Layers[i] : null;
			var b = i < _b.Layers.Count ? _b.Layers[i] : null;
			needed += a is not null && b is not null && a.Kind != b.Kind ? 2 : 1;
		}
		var room = PicassoFxEffect.MaxLayers - host.Layers.Count;
		if ( needed > room ) return $"Blending \"{From}\" and \"{To}\" takes {needed} layers: this effect has room for {room} ({PicassoFxEffect.MaxLayers} at most)";

		for ( int i = 0; i < count; i++ )
		{
			var a = i < _a.Layers.Count ? _a.Layers[i] : null;
			var b = i < _b.Layers.Count ? _b.Layers[i] : null;
			Prepare( a, _a, ma, gear );
			Prepare( b, _b, mb, gear );
			if ( a is not null && b is not null && a.Kind == b.Kind ) Add( host, a, b );
			else
			{
				if ( a is not null ) Add( host, a, null );
				if ( b is not null ) Add( host, null, b );
			}
		}
		Mix( amount );
		return null;
	}

	string _why;

	// One of the two built in a machine of its own (no blends inside a blend); null with _why on a fault
	PicassoFxMachine Build( PicassoFxLibrary library, PicassoFxCompiler compiler, string source, string name, int budget )
	{
		var program = compiler.Compile( source ?? "" );
		if ( !program.IsGood )
		{
			_why = $"\"{name}\" has a mistake on line {program.Errors[0].Line}: {program.Errors[0].Message}";
			return null;
		}
		var m = new PicassoFxMachine( library, program, new PicassoFxEffect() );
		m.Extras.Gears.Nested = true;
		if ( budget <= 0 || !m.Build( budget ) )
		{
			_why = budget <= 0 || (m.Fault ?? "").StartsWith( "Ran out" )
				? $"\"{From}\" and \"{To}\" take more than {PicassoFxCaps.BlendBuildInstructions} instructions to build together"
				: $"\"{name}\" stops on line {m.FaultLine}: {m.Fault}";
			return null;
		}
		return m;
	}

	// A layer of the two made ready to be shown in the host: its joint and offset its effect's when it has none of its
	// own, anchors named again in the host, and nothing that points into its own script (functions, sub-emits, chains)
	static void Prepare( PicassoFxLayer l, PicassoFxEffect effect, PicassoFxMachine m, PicassoFxGearCalls gear )
	{
		if ( l is null ) return;
		var joint = effect.JointOf( l );
		l.JointId = gear.Rename( joint, m.Extras.Gears, effect.JointId );
		if ( l.ToJointId >= 0 ) l.ToJointId = gear.Rename( l.ToJointId, m.Extras.Gears, effect.JointId );
		l.Offset = effect.Offset + l.Offset;
		l.Bolted = effect.BoltedOf( l );
		l.ParticleFunction = -1;
		var x = l.Extras;
		x.OnDie = -1;
		x.OnHit = -1;
		x.OnSpawn = -1;
		x.SubCount = 0;
		if ( x.AttractKind == PicassoFxLayerExtras.AttractJointTarget ) x.AttractJoint = gear.Rename( x.AttractJoint, m.Extras.Gears, effect.JointId );
	}

	void Add( PicassoFxEffect host, PicassoFxLayer a, PicassoFxLayer b )
	{
		var first = a ?? b;
		var made = new PicassoFxLayer( first.Kind );
		host.Layers.Add( made );
		_made.Add( made );
		_from.Add( a );
		_to.Add( b );
	}

	/// <summary>Sets every made layer for <paramref name="amount"/> (0 the first, 1 the second; held to 0..1, not a number is 0). Nothing is done when it hasn't changed.</summary>
	public void Mix( float amount )
	{
		var t = float.IsFinite( amount ) ? Math.Clamp( amount, 0f, 1f ) : 0f;
		if ( _mixed && t == Amount ) return;
		_mixed = true;
		Amount = t;
		for ( int i = 0; i < _made.Count; i++ )
		{
			var a = _from[i];
			var b = _to[i];
			var made = _made[i];
			if ( a is not null && b is not null ) Between( made, a, b, t );
			else if ( a is not null ) Faded( made, a, 1f - t );
			else Faded( made, b, t );
		}
	}

	// A pair of one kind: numbers and colours between, the rest from the nearer
	static void Between( PicassoFxLayer o, PicassoFxLayer a, PicassoFxLayer b, float t )
	{
		var near = t < 0.5f ? a : b;
		Take( o, near );
		o.Offset = Toward( a.Offset, b.Offset, t );
		o.Turn = Toward( a.Turn, b.Turn, t );
		o.Colour = Tint( a.Colour, b.Colour, t );
		o.HasColourEnd = a.HasColourEnd || b.HasColourEnd;
		o.ColourEnd = Tint( a.HasColourEnd ? a.ColourEnd : a.Colour, b.HasColourEnd ? b.ColourEnd : b.Colour, t );
		o.Size = Lerp( a.Size, b.Size, t );
		o.SizeEnd = a.SizeEnd < 0f && b.SizeEnd < 0f ? -1f : Lerp( a.SizeEnd < 0f ? a.Size : a.SizeEnd, b.SizeEnd < 0f ? b.Size : b.SizeEnd, t );
		o.Speed = Lerp( a.Speed, b.Speed, t );
		o.Gravity = Lerp( a.Gravity, b.Gravity, t );
		o.Lifetime = Lerp( a.Lifetime, b.Lifetime, t );
		o.Amount = Lerp( a.Amount, b.Amount, t );
		o.Spread = Lerp( a.Spread, b.Spread, t );
		o.ShaderAmount = Lerp( a.ShaderAmount, b.ShaderAmount, t );
		o.Width = Lerp( a.Width, b.Width, t );
		o.Spin = Lerp( a.Spin, b.Spin, t );
		o.Scale = Lerp( a.Scale, b.Scale, t );
		o.RhythmSpeed = Lerp( a.RhythmSpeed, b.RhythmSpeed, t );
		o.RhythmAmount = Lerp( a.RhythmAmount, b.RhythmAmount, t );
		o.Sweep = Lerp( a.Sweep, b.Sweep, t );
		o.Angle = Lerp( a.Angle, b.Angle, t );
		o.Every = Lerp( a.Every, b.Every, t );
		o.SlashArc = Lerp( a.SlashArc, b.SlashArc, t );
		o.SlashWidth = Lerp( a.SlashWidth, b.SlashWidth, t );
	}

	// A layer without a partner: as it is, its amount and colours' alpha by weight w, off at nothing
	static void Faded( PicassoFxLayer o, PicassoFxLayer l, float w )
	{
		Take( o, l );
		o.Offset = l.Offset;
		o.Turn = l.Turn;
		o.Colour = new Color( l.Colour.r, l.Colour.g, l.Colour.b, l.Colour.a * w );
		o.HasColourEnd = l.HasColourEnd;
		o.ColourEnd = new Color( l.ColourEnd.r, l.ColourEnd.g, l.ColourEnd.b, l.ColourEnd.a * w );
		o.Size = l.Size;
		o.SizeEnd = l.SizeEnd;
		o.Speed = l.Speed;
		o.Gravity = l.Gravity;
		o.Lifetime = l.Lifetime;
		o.Amount = l.Amount * w;
		o.Spread = l.Spread;
		o.ShaderAmount = l.ShaderAmount;
		o.Width = l.Width;
		o.Spin = l.Spin;
		o.Scale = l.Scale;
		o.RhythmSpeed = l.RhythmSpeed;
		o.RhythmAmount = l.RhythmAmount;
		o.Sweep = l.Sweep;
		o.Angle = l.Angle;
		o.Every = l.Every;
		o.SlashArc = l.SlashArc;
		o.SlashWidth = l.SlashWidth;
		o.Off = l.Off || w <= 0.001f;
	}

	// What can't go between: from l, as it is
	static void Take( PicassoFxLayer o, PicassoFxLayer l )
	{
		o.Off = l.Off;
		o.JointId = l.JointId;
		o.ComesFrom = l.ComesFrom;
		o.Formation = l.Formation;
		o.Fill = l.Fill;
		o.Keep = l.Keep;
		o.Follow = l.Follow;
		o.Bolted = l.Bolted;
		o.Solid = l.Solid;
		o.Picture = l.Picture;
		o.PictureShape = l.PictureShape;
		o.ShaderId = l.ShaderId;
		o.Shape = l.Shape;
		o.Facing = l.Facing;
		o.RhythmId = l.RhythmId;
		o.ColourMode = l.ColourMode;
		o.AlignId = l.AlignId;
		o.WhenId = l.WhenId;
		o.Burst = l.Burst;
		o.ShowFor = l.ShowFor;
		o.FadeWithSpeed = l.FadeWithSpeed;
		o.ToJointId = l.ToJointId;
		o.OnlyWhenMoving = l.OnlyWhenMoving;
		o.Copies = l.Copies;
		o.WithWeapon = l.WithWeapon;
		o.PaletteCount = l.PaletteCount;
		for ( int i = 0; i < l.PaletteCount; i++ )
		{
			o.PaletteR[i] = l.PaletteR[i];
			o.PaletteG[i] = l.PaletteG[i];
			o.PaletteB[i] = l.PaletteB[i];
		}
		o.Extras = l.Extras;
	}

	static float Lerp( float a, float b, float t ) => a + (b - a) * t;

	static Vector3 Toward( Vector3 a, Vector3 b, float t ) => new Vector3( Lerp( a.x, b.x, t ), Lerp( a.y, b.y, t ), Lerp( a.z, b.z, t ) );

	static Color Tint( Color a, Color b, float t ) => new Color( Lerp( a.r, b.r, t ), Lerp( a.g, b.g, t ), Lerp( a.b, b.b, t ), Lerp( a.a, b.a, t ) );
}
