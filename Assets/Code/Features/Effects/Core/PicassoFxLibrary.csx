/// <summary>
/// Everything an effect script can name besides its own variables: library functions (<c>Math.Sin</c>,
/// <c>Sprite()</c>), constants (<c>Math.PI</c>, <c>Color.Red</c>, <c>Vector3.Up</c>), named choices (<c>Joint.Head</c>),
/// stock shapes (<c>Shapes.Heart</c>), members of values (<c>layer.Size</c>, <c>shape.Point</c>), inputs (<c>t</c>,
/// <c>speed</c>) and events (<c>OnUpdate</c>). The compiler checks names against it; the machine dispatches on its ids.
/// </summary>
public sealed class PicassoFxLibrary
{
	// Library functions
	public const int SpriteLayer = 1;
	public const int LightLayer = 2;
	public const int TrailLayer = 3;
	public const int DrawLayer = 4;
	public const int NewShape = 5;
	public const int MakeColor = 6;
	public const int MakeVector = 7;
	public const int Print = 8;
	public const int Abs = 10;
	public const int Sign = 11;
	public const int Floor = 12;
	public const int Ceiling = 13;
	public const int Round = 14;
	public const int Frac = 15;
	public const int Min = 16;
	public const int Max = 17;
	public const int Clamp = 18;
	public const int Lerp = 19;
	public const int Sin = 20;
	public const int Cos = 21;
	public const int Tan = 22;
	public const int Atan2 = 23;
	public const int Sqrt = 24;
	public const int Pow = 25;
	public const int Exp = 26;
	public const int SmoothStep = 27;
	public const int Noise = 28;
	public const int RandomNumber = 29;
	public const int ColorParse = 30;
	public const int ColorFromHsv = 31;
	public const int ColorLerp = 32;
	public const int VectorLerp = 35;
	public const int VectorDot = 36;
	public const int VectorCross = 37;
	public const int VectorDistance = 38;
	public const int ListCreate = 40;
	public const int ShapesPolygon = 41;
	public const int ShapesStar = 42;
	public const int Tracer = 43;
	public const int SkinPart = 44;
	public const int SkinRevert = 45;
	public const int JointOf = 46;
	// Stickers.Flash, Glow, Run, Material, Colour, Border (ids in the gaps below the stock shapes)
	public const int StickersFlash = 33;
	public const int StickersGlow = 34;
	public const int StickersRun = 39;
	public const int StickersMaterial = 47;
	public const int StickersColour = 48;
	public const int StickersBorder = 49;
	// Beam(), Ghost() / Afterimage(), Shapes.Slash( arc, width ): past the stock shapes' ids (StockShape + their count)
	public const int BeamLayer = 110;
	public const int GhostLayer = 111;
	public const int ShapesSlash = 112;
	public const int KeyHeld = 113;
	public const int KeyHeldFor = 114;
	public const int FaceSet = 115;
	public const int FaceGet = 116;
	public const int FaceReset = 117;
	/// <summary><c>Part( "Front" )</c>: a part of the held weapon to change the look of (the skin part "weapon/front").</summary>
	public const int WeaponPart = 118;
	/// <summary><c>Skin.Color = …</c>: the whole held weapon (the skin part "weapon"); no name of its own, the compiler emits it.</summary>
	public const int WeaponWhole = 119;
	// Stock shapes: StockShape + their place in StockNames
	public const int StockShape = 50;

	// Members of values
	public const int X = 1;
	public const int Y = 2;
	public const int Z = 3;
	public const int Length = 4;
	public const int Normal = 5;
	public const int R = 6;
	public const int G = 7;
	public const int B = 8;
	public const int A = 9;
	public const int Count = 10;
	public const int Kind = 20;
	public const int Off = 21;
	public const int JointField = 22;
	public const int Offset = 23;
	public const int ColorField = 24;
	public const int ColorEnd = 25;
	public const int Size = 26;
	public const int SizeEnd = 27;
	public const int Speed = 28;
	public const int Gravity = 29;
	public const int Lifetime = 30;
	public const int Amount = 31;
	public const int Spread = 32;
	public const int ComesFrom = 33;
	public const int Formation = 34;
	public const int Fill = 35;
	public const int Keep = 36;
	public const int Follow = 37;
	public const int Solid = 38;
	public const int Picture = 39;
	public const int ParticleField = 40;
	public const int ShapeMember = 41;
	public const int Width = 42;
	public const int RotationField = 43;
	public const int Spin = 44;
	public const int Facing = 45;
	public const int Emit = 46;
	public const int Scale = 47;
	public const int Index = 60;
	public const int Age = 61;
	public const int Life = 62;
	public const int Seed = 63;
	public const int Position = 64;
	public const int Alpha = 65;
	public const int Point = 70;
	public const int EndLine = 71;
	public const int EndLoop = 72;
	public const int EndFill = 73;
	public const int LineMethod = 74;
	public const int Circle = 75;
	public const int Polygon = 76;
	public const int Star = 77;
	public const int Arc = 78;
	public const int Rect = 79;
	public const int AddShape = 80;
	public const int Box = 81;
	public const int Ball = 82;
	public const int Tube = 83;
	public const int Clear = 84;
	public const int Mirror = 85;
	public const int PointCount = 86;
	public const int StrokeCount = 87;
	public const int Name = 90;
	public const int From = 91;
	public const int To = 92;
	public const int Direction = 93;
	public const int Hit = 94;
	public const int Part = 95;
	public const int Muzzle = 96;
	public const int Ammo = 97;
	public const int Finish = 98;
	public const int WeaponField = 99;
	public const int Hidden = 100;
	public const int EmitAt = 101;
	public const int Is = 102;
	public const int ShowMethod = 103;
	public const int HideMethod = 104;
	public const int PlayOnce = 105;
	public const int Toggle = 106;
	public const int ShaderField = 107;
	public const int ShaderAmount = 108;
	public const int Bolted = 109;
	public const int Rhythm = 110;
	public const int RhythmSpeed = 111;
	public const int RhythmAmount = 112;
	public const int ColorMode = 113;
	public const int Palette = 114;
	public const int Align = 115;
	public const int When = 116;
	public const int Burst = 117;
	public const int ShowFor = 118;
	public const int FadeWithSpeed = 119;
	public const int Sweep = 120;
	public const int ToJoint = 121;
	public const int Angle = 122;
	public const int Every = 123;
	public const int OnlyWhenMoving = 124;
	public const int Copies = 125;
	public const int WithWeapon = 126;
	public const int SlashArc = 127;
	public const int SlashWidth = 128;
	// Members of the events' objects: Step (Foot, Speed, Surface, Place, InWater), Land (Force, Surface, Place, InWater), Hurt (Amount, Direction, Part)
	public const int Foot = 132;
	public const int Surface = 133;
	public const int Place = 134;
	public const int Force = 135;
	public const int InWater = 136;
	// Body.Overlay, OverlayColor, OverlayAmount, OverlayCosmetics
	public const int Overlay = 137;
	public const int OverlayColor = 138;
	public const int OverlayAmount = 139;
	public const int OverlayCosmetics = 140;

	// Inputs
	public const int InputT = 1;
	public const int InputTime = 2;
	public const int InputDt = 3;
	public const int InputSpeed = 4;
	public const int InputVelocity = 5;
	public const int InputGrounded = 6;
	public const int InputCrouching = 7;
	public const int InputMoving = 8;
	public const int InputEffect = 9;
	public const int InputHealth = 10;
	public const int InputAlive = 11;
	public const int InputSprinting = 12;
	public const int InputWeapon = 13;
	/// <summary><c>Body</c>: the wearer's own body (its overlay).</summary>
	public const int InputBody = 20;

	// Named choices
	public const int ChoiceJoint = 1;
	public const int ChoiceComesFrom = 2;
	public const int ChoiceFacing = 3;
	public const int ChoicePicture = 4;
	public const int ChoiceShader = 5;
	public const int ChoiceRhythm = 6;
	public const int ChoiceColorMode = 7;
	public const int ChoiceAlign = 8;
	public const int ChoiceWhen = 9;

	public const int ComesFromPoint = 0;
	public const int ComesFromSphere = 1;
	public const int ComesFromRing = 2;
	public const int ComesFromShape = 3;
	public const int ComesFromAroundBody = 4;
	public const int ComesFromBox = 5;
	public const int ComesFromCone = 6;
	public const int ComesFromLine = 7;
	public const int ComesFromShot = 8;

	public const int FacingForward = 0;
	public const int FacingBack = 1;
	public const int FacingLeft = 2;
	public const int FacingRight = 3;
	public const int FacingFlat = 4;
	public const int FacingCamera = 5;
	public const int FacingUp = 6;
	public const int FacingDown = 7;

	public const int PictureGlow = 0;
	public const int PictureEmber = 1;
	public const int PictureSoft = 2;
	public const int PictureHeart = 3;
	public const int PictureSnowflake = 4;
	public const int PictureDroplet = 5;
	public const int PictureSlash = 6;
	/// <summary>A sprite layer whose picture is a shape (<c>layer.Picture = Shapes.Star5;</c>, see <see cref="PicassoFxLayer.PictureShape"/>).</summary>
	public const int PictureOfShape = 7;

	public const int RhythmSteady = 0;
	public const int RhythmPulse = 1;
	public const int RhythmFlicker = 2;
	public const int RhythmRainbow = 3;
	public const int RhythmSpin = 4;
	public const int RhythmJiggle = 5;

	public const int ColorModeFixed = 0;
	public const int ColorModeRain = 1;
	public const int ColorModeCycle = 2;
	public const int ColorModeScan = 3;
	public const int ColorModeMix = 4;

	public const int AlignCamera = 0;
	public const int AlignSwing = 1;
	public const int AlignGround = 2;
	public const int AlignFacing = 3;
	public const int AlignOutward = 4;

	/// <summary>Library functions by full name (<c>Math.Sin</c>, <c>Sprite</c>): id, and the fewest and most arguments.</summary>
	public Dictionary<string, int> Functions { get; set; } = new Dictionary<string, int>();
	public Dictionary<int, int> FewestArguments { get; set; } = new Dictionary<int, int>();
	public Dictionary<int, int> MostArguments { get; set; } = new Dictionary<int, int>();

	/// <summary>Numbers, colours (r, g, b, a) and vectors by full name (<c>Math.PI</c>, <c>Color.Red</c>, <c>Vector3.Up</c>).</summary>
	public Dictionary<string, double> Numbers { get; set; } = new Dictionary<string, double>();
	public Dictionary<string, Color> Colours { get; set; } = new Dictionary<string, Color>();
	public Dictionary<string, Vector3> Vectors { get; set; } = new Dictionary<string, Vector3>();

	/// <summary>Named choices by full name (<c>Joint.Head</c>): which choice it is (<see cref="ChoiceJoint"/>, ...) and its value.</summary>
	public Dictionary<string, int> ChoiceKinds { get; set; } = new Dictionary<string, int>();
	public Dictionary<string, int> ChoiceValues { get; set; } = new Dictionary<string, int>();

	/// <summary>The names of each kind of choice's values, for showing them: <c>ChoiceNames[kind][value]</c>.</summary>
	public Dictionary<int, List<string>> ChoiceNames { get; set; } = new Dictionary<int, List<string>>();

	/// <summary>Members by name: properties read and written as <c>x.Name</c>; methods called as <c>x.Name( ... )</c>.</summary>
	public Dictionary<string, int> Properties { get; set; } = new Dictionary<string, int>();
	public Dictionary<string, int> Methods { get; set; } = new Dictionary<string, int>();

	/// <summary>Names a script reads but never sets (<c>t</c>, <c>speed</c>, <c>Effect</c>).</summary>
	public Dictionary<string, int> Inputs { get; set; } = new Dictionary<string, int>();

	/// <summary>The namespaces a name before a dot can be (<c>Math</c>, <c>Color</c>, ...).</summary>
	public HashSet<string> Namespaces { get; set; } = new HashSet<string>();

	/// <summary>The stock shapes, in id order after <see cref="StockShape"/>.</summary>
	public List<string> StockNames { get; set; } = new List<string>();

	/// <summary>The functions a script can define that run while it is worn, with how many arguments each is given.</summary>
	public Dictionary<string, int> Events { get; set; } = new Dictionary<string, int>();
	/// <summary>Events that also take another number of arguments (<c>OnHurt( Hurt h )</c> beside <c>OnHurt( string part, float damage )</c>).</summary>
	public Dictionary<string, int> EventAlternatives { get; set; } = new Dictionary<string, int>();

	public PicassoFxLibrary()
	{
		Function( "Sprite", SpriteLayer, 0, 0 );
		Function( "Light", LightLayer, 0, 0 );
		Function( "Trail", TrailLayer, 0, 0 );
		Function( "Draw", DrawLayer, 1, 1 );
		Function( "Shape", NewShape, 0, 0 );
		Function( "Color", MakeColor, 3, 4 );
		Function( "Vector3", MakeVector, 3, 3 );
		Function( "Print", Print, 1, 1 );

		Function( "Math.Abs", Abs, 1, 1 );
		Function( "Math.Sign", Sign, 1, 1 );
		Function( "Math.Floor", Floor, 1, 1 );
		Function( "Math.Ceiling", Ceiling, 1, 1 );
		Function( "Math.Round", Round, 1, 1 );
		Function( "Math.Frac", Frac, 1, 1 );
		Function( "Math.Min", Min, 2, 2 );
		Function( "Math.Max", Max, 2, 2 );
		Function( "Math.Clamp", Clamp, 3, 3 );
		Function( "Math.Lerp", Lerp, 3, 3 );
		Function( "Math.Sin", Sin, 1, 1 );
		Function( "Math.Cos", Cos, 1, 1 );
		Function( "Math.Tan", Tan, 1, 1 );
		Function( "Math.Atan2", Atan2, 2, 2 );
		Function( "Math.Sqrt", Sqrt, 1, 1 );
		Function( "Math.Pow", Pow, 2, 2 );
		Function( "Math.Exp", Exp, 1, 1 );
		Function( "Math.SmoothStep", SmoothStep, 3, 3 );
		Function( "Math.Noise", Noise, 1, 2 );
		Function( "Math.Random", RandomNumber, 1, 1 );
		Numbers["Math.PI"] = Math.PI;

		Function( "Color.Parse", ColorParse, 1, 1 );
		Function( "Color.FromHsv", ColorFromHsv, 3, 4 );
		Function( "Color.Lerp", ColorLerp, 3, 3 );
		Colours["Color.White"] = new Color( 1f, 1f, 1f, 1f );
		Colours["Color.Black"] = new Color( 0f, 0f, 0f, 1f );
		Colours["Color.Red"] = new Color( 1f, 0f, 0f, 1f );
		Colours["Color.Green"] = new Color( 0f, 1f, 0f, 1f );
		Colours["Color.Blue"] = new Color( 0f, 0f, 1f, 1f );
		Colours["Color.Yellow"] = new Color( 1f, 1f, 0f, 1f );
		Colours["Color.Cyan"] = new Color( 0f, 1f, 1f, 1f );
		Colours["Color.Magenta"] = new Color( 1f, 0f, 1f, 1f );
		Colours["Color.Orange"] = new Color( 1f, 0.5f, 0f, 1f );
		Colours["Color.Gray"] = new Color( 0.5f, 0.5f, 0.5f, 1f );
		Colours["Color.Transparent"] = new Color( 0f, 0f, 0f, 0f );

		Function( "Vector3.Lerp", VectorLerp, 3, 3 );
		Function( "Vector3.Dot", VectorDot, 2, 2 );
		Function( "Vector3.Cross", VectorCross, 2, 2 );
		Function( "Vector3.Distance", VectorDistance, 2, 2 );
		Vectors["Vector3.Zero"] = new Vector3( 0f, 0f, 0f );
		Vectors["Vector3.One"] = new Vector3( 1f, 1f, 1f );
		Vectors["Vector3.Forward"] = new Vector3( 1f, 0f, 0f );
		Vectors["Vector3.Backward"] = new Vector3( -1f, 0f, 0f );
		Vectors["Vector3.Left"] = new Vector3( 0f, 1f, 0f );
		Vectors["Vector3.Right"] = new Vector3( 0f, -1f, 0f );
		Vectors["Vector3.Up"] = new Vector3( 0f, 0f, 1f );
		Vectors["Vector3.Down"] = new Vector3( 0f, 0f, -1f );

		Function( "List.Create", ListCreate, 2, 2 );

		Function( "Shapes.Polygon", ShapesPolygon, 1, 1 );
		Function( "Shapes.Star", ShapesStar, 2, 2 );
		StockNames = new List<string> { "Circle", "Square", "Triangle", "Diamond", "Hexagon", "Star5", "Heart", "Cross", "Spiral", "Moon", "Lightning", "Arrow", "Wave", "Line" };
		StockNames.Add( "Snowflake" );
		StockNames.Add( "Droplet" );
		for ( int i = 0; i < StockNames.Count; i++ ) Function( "Shapes." + StockNames[i], StockShape + i, 0, 0 );
		Function( "Shapes.Slash", ShapesSlash, 2, 2 );
		Function( "Beam", BeamLayer, 0, 0 );
		Function( "Ghost", GhostLayer, 0, 0 );
		Function( "Afterimage", GhostLayer, 0, 0 );
		Function( "Key.Held", KeyHeld, 1, 1 );
		Function( "Key.HeldFor", KeyHeldFor, 1, 1 );

		Function( "Tracer", Tracer, 2, 4 );
		Function( "Skin.Part", SkinPart, 1, 1 );
		Function( "Skin.Revert", SkinRevert, 0, 1 );
		Function( "Part", WeaponPart, 1, 1 );
		FewestArguments[WeaponWhole] = 0;
		MostArguments[WeaponWhole] = 0;
		Function( "Joint.Of", JointOf, 1, 1 );
		Function( "Stickers.Flash", StickersFlash, 1, 2 );
		Function( "Stickers.Glow", StickersGlow, 1, 2 );
		Function( "Stickers.Run", StickersRun, 1, 2 );
		Function( "Stickers.Material", StickersMaterial, 2, 3 );
		Function( "Stickers.Colour", StickersColour, 2, 3 );
		Function( "Stickers.Border", StickersBorder, 2, 3 );
		Function( "Face.Set", FaceSet, 2, 2 );
		Function( "Face.Get", FaceGet, 1, 1 );
		Function( "Face.Reset", FaceReset, 0, 0 );

		var joints = new PicassoFxJoints();
		Choices( "Joint", ChoiceJoint, joints.Names );
		Choices( "ComesFrom", ChoiceComesFrom, new List<string> { "Point", "Sphere", "Ring", "Shape", "AroundBody", "Box", "Cone", "Line", "Shot" } );
		Choices( "Facing", ChoiceFacing, new List<string> { "Forward", "Back", "Left", "Right", "Flat", "Camera", "Up", "Down" } );
		Choices( "Picture", ChoicePicture, new List<string> { "Glow", "Ember", "Soft", "Heart", "Snowflake", "Droplet", "Slash" } );
		Choices( "Shader", ChoiceShader, PicassoFxShaders.Names() );
		Choices( "Rhythm", ChoiceRhythm, new List<string> { "Steady", "Pulse", "Flicker", "Rainbow", "Spin", "Jiggle" } );
		Choices( "ColorMode", ChoiceColorMode, new List<string> { "Fixed", "Rain", "Cycle", "Scan", "Mix" } );
		Choices( "Align", ChoiceAlign, new List<string> { "Camera", "Swing", "Ground", "Facing", "Outward" } );
		Choices( "When", ChoiceWhen, PicassoFxWhen.Names() );
		foreach ( var space in new List<string> { "Math", "Color", "Vector3", "List", "Shapes", "Joint", "ComesFrom", "Facing", "Picture", "Shader", "Rhythm", "ColorMode", "Align", "When", "Key", "Face", "Skin", "Stickers" } ) Namespaces.Add( space );

		Property( "X", X );
		Property( "Y", Y );
		Property( "Z", Z );
		Property( "Length", Length );
		Property( "Normal", Normal );
		Property( "R", R );
		Property( "G", G );
		Property( "B", B );
		Property( "A", A );
		Property( "Count", Count );
		Property( "Kind", Kind );
		Property( "Off", Off );
		Property( "Joint", JointField );
		Property( "Offset", Offset );
		Property( "Color", ColorField );
		Property( "ColorEnd", ColorEnd );
		Property( "Size", Size );
		Property( "SizeEnd", SizeEnd );
		Property( "Speed", Speed );
		Property( "Gravity", Gravity );
		Property( "Lifetime", Lifetime );
		Property( "Amount", Amount );
		Property( "Spread", Spread );
		Property( "ComesFrom", ComesFrom );
		Property( "Formation", Formation );
		Property( "Fill", Fill );
		Property( "Keep", Keep );
		Property( "Follow", Follow );
		Property( "Solid", Solid );
		Property( "Picture", Picture );
		Property( "Particle", ParticleField );
		Property( "Shape", ShapeMember );
		Property( "Width", Width );
		Property( "Rotation", RotationField );
		Property( "Spin", Spin );
		Property( "Facing", Facing );
		Property( "Scale", Scale );
		Property( "Index", Index );
		Property( "Age", Age );
		Property( "Life", Life );
		Property( "Seed", Seed );
		Property( "Position", Position );
		Property( "Alpha", Alpha );
		Property( "PointCount", PointCount );
		Property( "StrokeCount", StrokeCount );
		Property( "Name", Name );
		Property( "From", From );
		Property( "To", To );
		Property( "Direction", Direction );
		Property( "Hit", Hit );
		Property( "Part", Part );
		Property( "Muzzle", Muzzle );
		Property( "Ammo", Ammo );
		Property( "Finish", Finish );
		Property( "Weapon", WeaponField );
		Property( "Hidden", Hidden );
		Property( "Shader", ShaderField );
		Property( "ShaderAmount", ShaderAmount );
		Property( "Bolted", Bolted );
		Property( "Rhythm", Rhythm );
		Property( "RhythmSpeed", RhythmSpeed );
		Property( "RhythmAmount", RhythmAmount );
		Property( "ColorMode", ColorMode );
		Property( "Palette", Palette );
		Property( "Align", Align );
		Property( "When", When );
		Property( "Burst", Burst );
		Property( "ShowFor", ShowFor );
		Property( "FadeWithSpeed", FadeWithSpeed );
		Property( "Sweep", Sweep );
		Property( "ToJoint", ToJoint );
		Property( "Angle", Angle );
		Property( "Every", Every );
		Property( "OnlyWhenMoving", OnlyWhenMoving );
		Property( "Copies", Copies );
		Property( "WithWeapon", WithWeapon );
		Property( "SlashArc", SlashArc );
		Property( "SlashWidth", SlashWidth );
		Property( "Foot", Foot );
		Property( "Surface", Surface );
		Property( "Place", Place );
		Property( "Force", Force );
		Property( "InWater", InWater );
		Property( "Overlay", Overlay );
		Property( "OverlayColor", OverlayColor );
		Property( "OverlayAmount", OverlayAmount );
		Property( "OverlayCosmetics", OverlayCosmetics );

		Method( "Emit", Emit, 1, 1 );
		Method( "Point", Point, 2, 3 );
		Method( "EndLine", EndLine, 0, 0 );
		Method( "EndLoop", EndLoop, 0, 0 );
		Method( "EndFill", EndFill, 0, 0 );
		Method( "Line", LineMethod, 2, 2 );
		Method( "Circle", Circle, 1, 2 );
		Method( "Polygon", Polygon, 2, 2 );
		Method( "Star", Star, 3, 3 );
		Method( "Arc", Arc, 3, 4 );
		Method( "Rect", Rect, 2, 2 );
		Method( "Add", AddShape, 3, 5 );
		Method( "Box", Box, 2, 2 );
		Method( "Ball", Ball, 2, 2 );
		Method( "Tube", Tube, 3, 3 );
		Method( "Clear", Clear, 0, 0 );
		Method( "Mirror", Mirror, 0, 0 );
		Method( "EmitAt", EmitAt, 2, 2 );
		Method( "Is", Is, 1, 1 );
		Method( "Show", ShowMethod, 0, 1 );
		Method( "Hide", HideMethod, 0, 0 );
		Method( "PlayOnce", PlayOnce, 0, 0 );
		Method( "Toggle", Toggle, 0, 0 );

		Inputs["t"] = InputT;
		Inputs["time"] = InputTime;
		Inputs["dt"] = InputDt;
		Inputs["speed"] = InputSpeed;
		Inputs["velocity"] = InputVelocity;
		Inputs["grounded"] = InputGrounded;
		Inputs["crouching"] = InputCrouching;
		Inputs["moving"] = InputMoving;
		Inputs["Effect"] = InputEffect;
		Inputs["health"] = InputHealth;
		Inputs["alive"] = InputAlive;
		Inputs["sprinting"] = InputSprinting;
		Inputs["Weapon"] = InputWeapon;
		Inputs["Body"] = InputBody;

		Events["OnUpdate"] = 1;
		Events["OnJump"] = 0;
		Events["OnLand"] = 1;
		Events["OnStartMoving"] = 0;
		Events["OnStopMoving"] = 0;
		Events["OnCrouch"] = 0;
		Events["OnUncrouch"] = 0;
		Events["OnSprint"] = 0;
		Events["OnStopSprint"] = 0;
		Events["OnDeath"] = 0;
		Events["OnRespawn"] = 0;
		Events["OnShoot"] = 1;
		Events["OnReload"] = 0;
		Events["OnWeaponChange"] = 1;
		Events["OnHit"] = 1;
		Events["OnHurt"] = 2;
		Events["OnKill"] = 0;
		Events["OnKey"] = 1;
		Events["OnKeyDown"] = 1;
		Events["OnKeyUp"] = 1;
		Events["OnFootstep"] = 1;
		Events["OnImpact"] = 1;
		Events["OnEquip"] = 1;
		Events["OnHolster"] = 0;
		Events["OnIdle"] = 1;
		Events["OnWake"] = 0;
		EventAlternatives["OnHurt"] = 1;
		PicassoFxExtraNames.Add( this );
	}

	/// <summary>The name of <paramref name="value"/> of choice <paramref name="kind"/>, like <c>Joint.Head</c>.</summary>
	public string ChoiceName( int kind, int value )
	{
		if ( !ChoiceNames.ContainsKey( kind ) ) return "?";
		var names = ChoiceNames[kind];
		return value >= 0 && value < names.Count ? names[value] : "?";
	}

	/// <summary>The names that can follow <c>space.</c> (<c>Math</c> → Sin, Cos, PI, ...): functions, constants and choices.</summary>
	public List<string> MembersOf( string space )
	{
		var names = new List<string>();
		var prefix = space + ".";
		foreach ( var key in Functions.Keys ) if ( key.StartsWith( prefix ) ) names.Add( key.Substring( prefix.Length ) );
		foreach ( var key in Numbers.Keys ) if ( key.StartsWith( prefix ) ) names.Add( key.Substring( prefix.Length ) );
		foreach ( var key in Colours.Keys ) if ( key.StartsWith( prefix ) ) names.Add( key.Substring( prefix.Length ) );
		foreach ( var key in Vectors.Keys ) if ( key.StartsWith( prefix ) ) names.Add( key.Substring( prefix.Length ) );
		foreach ( var key in ChoiceKinds.Keys ) if ( key.StartsWith( prefix ) ) names.Add( key.Substring( prefix.Length ) );
		return names;
	}

	public void Function( string name, int id, int fewest, int most )
	{
		Functions[name] = id;
		FewestArguments[id] = fewest;
		MostArguments[id] = most;
	}

	public void Choices( string space, int kind, List<string> names )
	{
		ChoiceNames[kind] = names;
		for ( int i = 0; i < names.Count; i++ )
		{
			ChoiceKinds[space + "." + names[i]] = kind;
			ChoiceValues[space + "." + names[i]] = i;
		}
	}

	public void Property( string name, int id ) => Properties[name] = id;

	public void Method( string name, int id, int fewest, int most )
	{
		Methods[name] = id;
		FewestArguments[1000 + id] = fewest;
		MostArguments[1000 + id] = most;
	}
}
