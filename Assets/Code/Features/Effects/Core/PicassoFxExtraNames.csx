/// <summary>
/// The names the effect-code additions bring to the library (<see cref="PicassoFxLibrary"/>): curves and gradients,
/// decals, collision, forces, mesh particles, sub-emitters and the <c>Player</c> input. Function, member and input
/// ids start at <see cref="FirstId"/> (the machine hands those to <see cref="PicassoFxExtras"/>); choice kinds at 10.
/// </summary>
public sealed class PicassoFxExtraNames
{
	public const int FirstId = 150;

	// Library functions
	public const int Gradient = 150;
	public const int Curve = 151;
	public const int CurveKeys = 152;
	public const int Decal = 153;

	// Members
	public const int Collide = 150;
	public const int Bounce = 151;
	public const int Friction = 152;
	public const int StickOnHit = 153;
	public const int DieOnHit = 154;
	public const int DecalOnHit = 155;
	public const int DecalSize = 156;
	public const int DecalSeconds = 157;
	public const int ColorOverLife = 158;
	public const int SizeOverLife = 159;
	public const int AlphaOverLife = 160;
	public const int SpeedOverLife = 161;
	public const int EaseField = 162;
	public const int At = 163;
	public const int Swirl = 164;
	public const int SwirlAxis = 165;
	public const int AttractTo = 166;
	public const int RepelFrom = 167;
	public const int Turbulence = 168;
	public const int TurbulenceScale = 169;
	public const int Wind = 170;
	public const int Drag = 171;
	public const int ModelField = 172;
	public const int Tumble = 173;
	public const int OnDie = 174;
	public const int OnHit = 175;
	public const int OnSpawn = 176;
	public const int SubEmit = 177;
	public const int InheritVelocity = 178;
	public const int InheritColor = 179;
	public const int Velocity = 180;
	public const int Depth = 181;
	public const int OnGround = 182;
	public const int Crouching = 183;
	public const int Sprinting = 184;
	/// <summary><c>Player.InWater</c> is the library's own member (the events' <c>InWater</c>), read from the effect.</summary>
	public const int InWater = 136;
	public const int LookDirection = 186;
	public const int Health = 187;
	public const int IsLocal = 188;
	public const int Voice = 189;
	public const int Hits = 190;
	public const int MaxHealth = 191;
	public const int IdleTime = 192;
	public const int WaterDepth = 193;

	// ---- Batch 2: trails, lines, paths, chains, texts, timers, synced random, surfaces, nearby players
	public const int TextFunction = 154;
	public const int ChainFunction = 155;
	public const int After = 156;
	public const int EveryFunction = 157;
	public const int SequenceFunction = 158;
	public const int RandomRange = 159;
	public const int RandomNext = 160;
	public const int RandomSeed = 161;

	public const int TrailField = 194;
	public const int Connect = 195;
	public const int PathField = 196;
	public const int PathSpeed = 197;
	public const int PathOffset = 198;
	public const int TextField = 199;
	public const int Cancel = 200;
	public const int Then = 201;
	public const int Start = 202;
	public const int Loop = 203;
	public const int Running = 204;
	public const int Near = 205;
	public const int Nearest = 206;
	public const int NearestDirection = 207;
	public const int Tip = 208;
	public const int End = 209;
	public const int Stiffness = 210;
	public const int Damping = 211;
	public const int WidthEnd = 212;
	public const int Segments = 213;
	/// <summary><c>Player.Surface</c> and <c>shot.Surface</c>: the library's own member (a step's surface).</summary>
	public const int Surface = 133;

	public const int InputPlayers = 151;

	/// <summary>The ComesFrom values past the library's own: the wearer's skin, worn cosmetics, held weapon.</summary>
	public const int ComesFromBody = 9;
	public const int ComesFromCosmetics = 10;
	public const int ComesFromWeapon = 11;

	// ---- Batch 3: beat clock, pixel pictures, mirror and radial copies, blending, emotes, aim, morphing, sprite lights, dissolving
	public const int BeatTempo = 162;
	public const int BeatPhase = 163;
	public const int BeatCount = 164;
	public const int PixelsFunction = 165;

	public const int MirrorField = 214;
	public const int Radial = 215;
	public const int BlendField = 216;
	public const int Lights = 217;
	public const int Emote = 218;
	public const int AimPoint = 219;
	public const int AimDirection = 220;
	public const int Morph = 221;
	public const int Dissolve = 222;
	public const int Materialise = 223;

	/// <summary><c>Blend.*</c>: how a layer's sprites add to what is behind them.</summary>
	public const int ChoiceBlend = 13;
	public const int BlendAdditive = 0;
	public const int BlendAlpha = 1;
	public const int BlendOpaque = 2;

	// ---- Batch 4: signals, wearer params, outfit palette, fades, light level, occlusion, the authoring overlay
	public const int SignalFunction = 166;
	public const int ParamFunction = 167;

	public const int PaletteMethod = 224;
	public const int PaletteCount = 225;
	public const int LightLevel = 226;
	public const int DebugShow = 227;
	public const int FadeNear = 228;
	public const int FadeFar = 229;
	public const int Occlude = 230;

	public const int InputLook = 152;
	public const int InputWorld = 153;
	public const int InputDebug = 154;

	// ---- Batch 5: weapon-part and cosmetic anchors, what a shot hit, blending two saved effects
	public const int WearAnchor = 168;
	public const int WearCount = 169;

	public const int PartMethod = 231;
	public const int BlendMethod = 232;
	public const int HitKindField = 233;

	/// <summary><c>HitKind.*</c>: what a shot hit (values <see cref="PicassoFxShot.HitNone"/> to <see cref="PicassoFxShot.HitPlayer"/>).</summary>
	public const int ChoiceHitKind = 14;
	// ---- Batch 6: lightning, physgun and toolgun state, recorded trails, dates, team colour, seats
	public const int LightningFunction = 172;
	public const int TrailRecord = 173;

	public const int Branches = 245;
	public const int Jitter = 246;
	public const int Grabbing = 247;
	public const int BeamEnd = 248;
	public const int GrabbedSize = 249;
	public const int ToolMode = 250;
	public const int Month = 251;
	public const int Day = 252;
	public const int Weekday = 253;
	public const int Hour = 254;
	public const int TeamColor = 255;
	public const int HasTeam = 256;
	public const int Seated = 257;
	public const int InVehicle = 258;
	public const int Along = 259;

	public const int InputDate = 157;

	// Inputs
	public const int InputPlayer = 150;

	// Choice kinds
	public const int ChoiceEase = 10;
	public const int ChoiceDecal = 11;
	public const int ChoiceOn = 12;

	// ---- Batch 7: pixel flipbooks, projected light patterns, the weapon skin palette
	public const int PixelsFrames = 180;

	public const int Fps = 265;
	public const int Pattern = 266;
	public const int PatternAngle = 267;
	public const int PatternAim = 268;
	public const int PatternSpin = 269;
	public const int SkinPaletteMethod = 270;
	public const int SkinPaletteCount = 271;

	// ---- Batch 8: a weapon skin's fields on a skin part (Skin.Glow, Part( "Front" ).Motion); Color, Finish, Pattern,
	// Speed, Palette and Hidden are the names already there
	public const int PatternColor = 272;
	public const int PatternScale = 273;
	public const int PatternScroll = 274;
	public const int Motion = 275;
	public const int Bands = 276;
	public const int Metalness = 277;
	public const int Roughness = 278;
	public const int Glow = 279;

	// A scene object's prop (PicassoFxProp): the input Prop and its members (Color, Glow, Offset and Size are shared names)
	public const int InputProp = 158;
	public const int Visible = 280;
	public const int Tint = 281;
	public const int Turn = 282;

	/// <summary>Adds every name to <paramref name="library"/>.</summary>
	public static void Add( PicassoFxLibrary library )
	{
		library.Function( "Gradient", Gradient, 1, 16 );
		library.Function( "Curve", Curve, 1, 16 );
		library.Function( "Curve.Keys", CurveKeys, 2, 16 );
		library.Function( "Decal", Decal, 3, 6 );

		library.Choices( "Ease", ChoiceEase, PicassoFxEase.Names() );
		library.Choices( "Decal", ChoiceDecal, PicassoFxDecalKinds.Names() );
		library.Choices( "On", ChoiceOn, new List<string> { "Die", "Hit", "Spawn" } );
		library.Namespaces.Add( "Ease" );
		library.Namespaces.Add( "Decal" );
		library.Namespaces.Add( "On" );
		library.Namespaces.Add( "Curve" );

		library.Property( "Collide", Collide );
		library.Property( "Bounce", Bounce );
		library.Property( "Friction", Friction );
		library.Property( "StickOnHit", StickOnHit );
		library.Property( "DieOnHit", DieOnHit );
		library.Property( "DecalOnHit", DecalOnHit );
		library.Property( "DecalSize", DecalSize );
		library.Property( "DecalSeconds", DecalSeconds );
		library.Property( "ColorOverLife", ColorOverLife );
		library.Property( "SizeOverLife", SizeOverLife );
		library.Property( "AlphaOverLife", AlphaOverLife );
		library.Property( "SpeedOverLife", SpeedOverLife );
		library.Property( "Ease", EaseField );
		library.Property( "Swirl", Swirl );
		library.Property( "SwirlAxis", SwirlAxis );
		library.Property( "Turbulence", Turbulence );
		library.Property( "TurbulenceScale", TurbulenceScale );
		library.Property( "Wind", Wind );
		library.Property( "Drag", Drag );
		library.Property( "Model", ModelField );
		library.Property( "Tumble", Tumble );
		library.Property( "OnDie", OnDie );
		library.Property( "OnHit", OnHit );
		library.Property( "OnSpawn", OnSpawn );
		library.Property( "InheritVelocity", InheritVelocity );
		library.Property( "InheritColor", InheritColor );
		library.Property( "Velocity", Velocity );
		library.Property( "Depth", Depth );
		library.Property( "OnGround", OnGround );
		library.Property( "Crouching", Crouching );
		library.Property( "Sprinting", Sprinting );
		library.Property( "IdleTime", IdleTime );
		library.Property( "WaterDepth", WaterDepth );
		library.Property( "LookDirection", LookDirection );
		library.Property( "Health", Health );
		library.Property( "IsLocal", IsLocal );
		library.Property( "Voice", Voice );
		library.Property( "Hits", Hits );
		library.Property( "MaxHealth", MaxHealth );

		library.Method( "At", At, 1, 1 );
		library.Method( "AttractTo", AttractTo, 2, 2 );
		library.Method( "RepelFrom", RepelFrom, 2, 2 );
		library.Method( "SubEmit", SubEmit, 3, 3 );

		library.Inputs["Player"] = InputPlayer;
		AddMotion( library );
		AddTiming( library );
		AddSenses( library );
		AddShow( library );
		AddReact( library );
		AddBatch5( library );
	}

	// Weapon-part and cosmetic anchors, what a shot hit (shot.Normal is the library's own Normal) and blends of two saved
	// effects (a blend's Amount is the library's own Amount)
	static void AddBatch5( PicassoFxLibrary library )
	{
		library.Function( "Wear.Anchor", WearAnchor, 1, 1 );
		library.Function( "Wear.Count", WearCount, 0, 0 );
		library.Namespaces.Add( "Wear" );
		library.Method( "Part", PartMethod, 1, 1 );
		library.Method( "Blend", BlendMethod, 3, 3 );
		library.Property( "HitKind", HitKindField );
		library.Choices( "HitKind", ChoiceHitKind, new List<string> { "None", "World", "Prop", "Player" } );
		library.Namespaces.Add( "HitKind" );
		AddBatch6( library );
	}

	// Lightning, the physgun's and toolgun's state, recorded trails, the date, the team colour and the seat anchors
	static void AddBatch6( PicassoFxLibrary library )
	{
		library.Function( "Lightning", LightningFunction, 2, 3 );
		library.Function( "Trail.Record", TrailRecord, 1, 2 );
		library.Namespaces.Add( "Trail" );
		library.Property( "Branches", Branches );
		library.Property( "Jitter", Jitter );
		library.Property( "Grabbing", Grabbing );
		library.Property( "BeamEnd", BeamEnd );
		library.Property( "GrabbedSize", GrabbedSize );
		library.Property( "ToolMode", ToolMode );
		library.Property( "Month", Month );
		library.Property( "Day", Day );
		library.Property( "Weekday", Weekday );
		library.Property( "Hour", Hour );
		library.Property( "TeamColor", TeamColor );
		library.Property( "HasTeam", HasTeam );
		library.Property( "Seated", Seated );
		library.Property( "InVehicle", InVehicle );
		library.Method( "Along", Along, 1, 1 );
		library.Inputs["Date"] = InputDate;
		// Joint.Seat and Joint.Vehicle: anchors past the body's joints (PicassoFxRigSeat)
		library.ChoiceKinds["Joint.Seat"] = PicassoFxLibrary.ChoiceJoint;
		library.ChoiceValues["Joint.Seat"] = PicassoFxRigSeat.SeatJoint;
		library.ChoiceKinds["Joint.Vehicle"] = PicassoFxLibrary.ChoiceJoint;
		library.ChoiceValues["Joint.Vehicle"] = PicassoFxRigSeat.VehicleJoint;
		library.Events["OnGrab"] = 0;
		library.Events["OnDrop"] = 0;
		library.Events["OnToolUse"] = 0;
		AddBatch7( library );
	}

	// Signals, wearer params, the outfit palette, fades, the light level, occlusion and the authoring overlay
	static void AddReact( PicassoFxLibrary library )
	{
		library.Function( "Signal", SignalFunction, 1, 1 );
		library.Function( "Param", ParamFunction, 2, 2 + PicassoFxCaps.ParamChoicesMost );
		library.Method( "Palette", PaletteMethod, 1, 1 );
		library.Property( "PaletteCount", PaletteCount );
		library.Property( "Light", LightLevel );
		library.Property( "Show", DebugShow );
		library.Property( "FadeNear", FadeNear );
		library.Property( "FadeFar", FadeFar );
		library.Property( "Occlude", Occlude );
		library.Inputs["Look"] = InputLook;
		library.Inputs["World"] = InputWorld;
		library.Inputs["Debug"] = InputDebug;
		library.Events["OnSignal"] = 1;
	}

	// The beat, pixel pictures, copies, blending, emotes, aim, morphing, sprite lights and the body's dissolve
	static void AddShow( PicassoFxLibrary library )
	{
		library.Function( "Beat.Tempo", BeatTempo, 1, 1 );
		library.Function( "Beat.Phase", BeatPhase, 0, 0 );
		library.Function( "Beat.Count", BeatCount, 0, 0 );
		library.Namespaces.Add( "Beat" );
		library.Function( "Pixels", PixelsFunction, 1, PicassoFxPixels.MostSide );
		library.Choices( "Blend", ChoiceBlend, new List<string> { "Additive", "Alpha", "Opaque" } );
		library.Namespaces.Add( "Blend" );
		library.Property( "Mirror", MirrorField );
		library.Property( "Radial", Radial );
		library.Property( "Blend", BlendField );
		library.Property( "Lights", Lights );
		library.Property( "Emote", Emote );
		library.Property( "AimPoint", AimPoint );
		library.Property( "AimDirection", AimDirection );
		library.Method( "Morph", Morph, 3, 3 );
		library.Method( "Dissolve", Dissolve, 0, 1 );
		library.Method( "Materialise", Materialise, 0, 1 );
		library.Method( "Materialize", Materialise, 0, 1 );
		library.Events["OnBeat"] = 1;
		library.Events["OnEmote"] = 1;
	}

	// Trails, connecting lines, paths, chains, and sprites from the wearer's surfaces
	static void AddMotion( PicassoFxLibrary library )
	{
		library.Function( "Chain", ChainFunction, 3, 3 );
		library.Property( "Trail", TrailField );
		library.Property( "Connect", Connect );
		library.Property( "Path", PathField );
		library.Property( "PathSpeed", PathSpeed );
		library.Property( "PathOffset", PathOffset );
		library.Property( "Tip", Tip );
		library.Property( "End", End );
		library.Property( "Stiffness", Stiffness );
		library.Property( "Damping", Damping );
		library.Property( "WidthEnd", WidthEnd );
		library.Property( "Segments", Segments );

		// ComesFrom.Body, Cosmetics, Weapon after the library's own values
		List<string> places = library.ChoiceNames[PicassoFxLibrary.ChoiceComesFrom];
		List<string> added = new List<string> { "Body", "Cosmetics", "Weapon" };
		for ( int i = 0; i < added.Count; i++ )
		{
			int value = ComesFromBody + i;
			while ( places.Count < value ) places.Add( "?" );
			if ( places.Count == value ) places.Add( added[i] );
			library.ChoiceKinds["ComesFrom." + added[i]] = PicassoFxLibrary.ChoiceComesFrom;
			library.ChoiceValues["ComesFrom." + added[i]] = value;
		}
	}

	// Timers, sequences and the synced random numbers
	static void AddTiming( PicassoFxLibrary library )
	{
		library.Function( "After", After, 2, 2 );
		library.Function( "Every", EveryFunction, 2, 2 );
		library.Function( "Sequence", SequenceFunction, 0, 0 );
		library.Function( "Random.Range", RandomRange, 2, 2 );
		library.Function( "Random.Next", RandomNext, 0, 0 );
		library.Function( "Random.Seed", RandomSeed, 1, 1 );
		library.Namespaces.Add( "Random" );
		library.Method( "Cancel", Cancel, 0, 0 );
		library.Method( "Then", Then, 2, 2 );
		library.Method( "Start", Start, 0, 0 );
		library.Property( "Loop", Loop );
		library.Property( "Running", Running );
	}

	// The ground's surface, nearby players and 3D text
	static void AddSenses( PicassoFxLibrary library )
	{
		library.Function( "Text", TextFunction, 2, 5 );
		library.Property( "Text", TextField );
		library.Method( "Near", Near, 1, 1 );
		library.Property( "Nearest", Nearest );
		library.Property( "NearestDirection", NearestDirection );
		library.Inputs["Players"] = InputPlayers;
	}

	// Pixel flipbooks, a light's projected pattern and the held weapon's skin colours
	static void AddBatch7( PicassoFxLibrary library )
	{
		library.Function( "Pixels.Frames", PixelsFrames, 1, PicassoFxCaps.FramesMost );
		library.Namespaces.Add( "Pixels" );
		library.Property( "Fps", Fps );
		library.Property( "Pattern", Pattern );
		library.Property( "PatternAngle", PatternAngle );
		library.Property( "PatternAim", PatternAim );
		library.Property( "PatternSpin", PatternSpin );
		library.Method( "SkinPalette", SkinPaletteMethod, 1, 1 );
		library.Property( "SkinPaletteCount", SkinPaletteCount );
		AddBatch8( library );
	}

	// A weapon skin's fields on a skin part
	static void AddBatch8( PicassoFxLibrary library )
	{
		library.Property( "PatternColor", PatternColor );
		library.Property( "PatternColour", PatternColor );
		library.Property( "PatternScale", PatternScale );
		library.Property( "PatternScroll", PatternScroll );
		library.Property( "Motion", Motion );
		library.Property( "Bands", Bands );
		library.Property( "Metalness", Metalness );
		library.Property( "Roughness", Roughness );
		library.Property( "Glow", Glow );
		AddProp( library );
	}

	// A scene object's prop and its events (who used, touched or shot it)
	static void AddProp( PicassoFxLibrary library )
	{
		library.Inputs["Prop"] = InputProp;
		library.Property( "Visible", Visible );
		library.Property( "Tint", Tint );
		library.Property( "Turn", Turn );
		library.Events["OnUse"] = 1;
		library.Events["OnTouch"] = 1;
		library.Events["OnShot"] = 1;
		PicassoFxSoundCalls.Add( library );
		PicassoFxThingCalls.Add( library );
	}
}
