/// <summary>
/// What the Effects workspace's no-code editor offers: the controls for each kind of layer and for the effect itself
/// (<see cref="PicassoEffectControl"/>: a few plain ones first, the rest under Advanced), and the layers you can add
/// (<see cref="LayerPresets"/>: sparks, embers, smoke, a light, a trail, a ring, a beam … each a few plain lines the
/// controls read back). Ranges and defaults are the language's (<see cref="PicassoFxLayer"/>). Engine-free; statics are
/// methods, never kept lists.
/// </summary>
public sealed class PicassoEffectControls
{
	/// <summary>The layer kinds, as made in the script.</summary>
	public static List<string> Kinds() => new List<string> { "Sprite", "Light", "Trail", "Draw", "Beam", "Ghost" };

	/// <summary>A layer kind in words: "Sparks", "Light", "Trail", "Shape", "Beam", "Afterimage".</summary>
	public static string KindWords( string kind )
	{
		if ( kind == "Sprite" ) return "Sparks";
		if ( kind == "Draw" ) return "Shape";
		if ( kind == "Ghost" ) return "Afterimage";
		return kind;
	}

	/// <summary>The action icon for a layer kind (<c>Assets/ui/actions</c>).</summary>
	public static string KindIcon( string kind )
	{
		if ( kind == "Sprite" ) return "spray";
		if ( kind == "Light" ) return "sun";
		if ( kind == "Trail" ) return "paint-curve";
		if ( kind == "Draw" ) return "shapes";
		if ( kind == "Beam" ) return "paint-line";
		return "person";
	}

	/// <summary>The stock shapes a drawn layer can be (<c>Shapes.X</c>).</summary>
	public static List<string> Shapes() => new List<string> { "Circle", "Square", "Triangle", "Diamond", "Hexagon", "Star5", "Heart", "Cross", "Spiral", "Moon", "Lightning", "Arrow", "Wave", "Line" };

	/// <summary>A stock shape in words ("Star5" "Star").</summary>
	public static string ShapeWords( string shape ) => shape == "Star5" ? "Star" : shape;

	/// <summary>The joints by their script names (<c>Joint.X</c>), as <see cref="PicassoFxJoints"/> numbers them.</summary>
	public static List<string> Joints() => new PicassoFxJoints().Names;

	/// <summary>A joint in words: "LeftHand" "Left hand", "Crown" "Above the head".</summary>
	public static string JointWords( string joint )
	{
		if ( joint == "Crown" ) return "Above the head";
		if ( joint == "Ground" ) return "Ground";
		if ( joint == "Muzzle" ) return "Weapon muzzle";
		return PicassoEffectRecipe.Words( joint );
	}

	/// <summary>The effect's own controls: where every layer starts.</summary>
	public static List<PicassoEffectControl> ForEffect()
	{
		var list = new List<PicassoEffectControl>();
		list.Add( JointControl( "Joint", "Joint", "Where every layer sits unless it has its own joint. Click a joint on your character to pick it.", "Chest" ) );
		list.Add( OffsetControl( "Where every layer sits from that joint, in inches. Drag the gizmo on your character to move it." ) );
		list.Add( ToggleControl( "Bolted", "Locked to the joint", "Every layer turns with its joint and its sprites stay in the joint's space.", false, true ) );
		return list;
	}

	/// <summary>The controls of a layer of <paramref name="kind"/>, basic ones first.</summary>
	public static List<PicassoEffectControl> For( string kind )
	{
		var list = new List<PicassoEffectControl>();
		if ( kind == "Sprite" )
		{
			list.Add( ColourControl( "Color", "Colour", "The colour sprites start with.", "#ffffff", false ) );
			list.Add( NumberControl( "Size", "Size", "How big each sprite is.", 0.1f, 16f, 2f, 0f, 1, "in", false ) );
			list.Add( NumberControl( "Amount", "Amount", "Sprites made each second.", 0f, 100f, 20f, 1f, 0, "/s", false ) );
			list.Add( NumberControl( "Speed", "Speed", "How fast sprites leave where they start.", 0f, 200f, 10f, 0f, 0, "in/s", false ) );
			list.Add( NumberControl( "Lifetime", "Lifetime", "How long each sprite lives.", 0.1f, 5f, 1f, 0f, 1, "s", false ) );
			list.Add( NumberControl( "Spread", "Spread", "How far round its place sprites start.", 0f, 48f, 4f, 0f, 1, "in", false ) );
			list.Add( NumberControl( "Gravity", "Gravity", "Pull on sprites: down when above 0, up when below.", -200f, 200f, 0f, 0f, 0, "", true ) );
			var end = ColourControl( "ColorEnd", "Fade to", "The colour sprites fade to by the end of their life.", "#ffffff", true );
			end.DefaultFrom = "Color";
			list.Add( end );
			var endSize = NumberControl( "SizeEnd", "End size", "The size sprites grow or shrink to by the end of their life.", 0f, 16f, 2f, 0f, 1, "in", true );
			endSize.DefaultFrom = "Size";
			list.Add( endSize );
			list.Add( ChoiceControl( "ComesFrom", "Comes from", "Where sprites start.", "ComesFrom", new List<string> { "Point", "Sphere", "Ring", "AroundBody", "Box", "Cone", "Line" }, new List<string> { "A point", "A ball", "A ring", "Round the body", "A box", "A cone", "A line" }, "Point", true ) );
			list.Add( ChoiceControl( "Picture", "Picture", "What each sprite looks like.", "Picture", new List<string> { "Glow", "Ember", "Soft", "Heart", "Snowflake", "Droplet", "Slash" }, new List<string> { "Glow", "Ember", "Soft", "Heart", "Snowflake", "Droplet", "Slash" }, "Glow", true ) );
			list.Add( ShaderControl( false ) );
			list.Add( NumberControl( "Keep", "Kept out", "Keeps this many sprites out at once, spread evenly, instead of making them over time (0: off).", 0f, 64f, 0f, 1f, 0, "", true ) );
			list.Add( NumberControl( "Spin", "Spin", "Turns the layer round its joint.", -720f, 720f, 0f, 0f, 0, "deg/s", true ) );
			list.Add( ToggleControl( "Follow", "Follow the body", "Sprites move with the joint instead of staying where they were made.", false, true ) );
			list.Add( ToggleControl( "Solid", "Solid", "Sprites cover what is behind them instead of glowing.", false, true ) );
			list.Add( RhythmControl() );
		}
		else if ( kind == "Light" )
		{
			list.Add( ColourControl( "Color", "Colour", "The light's colour.", "#ffffff", false ) );
			list.Add( NumberControl( "Amount", "Brightness", "How bright the light is.", 0f, 4f, 1f, 0f, 2, "", false ) );
			list.Add( NumberControl( "Size", "Reach", "How far the light reaches.", 1f, 400f, 60f, 1f, 0, "in", false ) );
			list.Add( RhythmControl() );
		}
		else if ( kind == "Trail" )
		{
			list.Add( ColourControl( "Color", "Colour", "The trail's colour.", "#ffffff", false ) );
			list.Add( NumberControl( "Size", "Width", "How wide the trail is.", 0.1f, 12f, 2f, 0f, 1, "in", false ) );
			list.Add( NumberControl( "Lifetime", "Length", "How long the trail stays behind the joint.", 0.1f, 5f, 0.6f, 0f, 1, "s", false ) );
			var end = ColourControl( "ColorEnd", "Fade to", "The colour at the trail's tail.", "#ffffff", true );
			end.DefaultFrom = "Color";
			list.Add( end );
			var endSize = NumberControl( "SizeEnd", "Tail width", "How wide the trail is at its tail.", 0f, 12f, 2f, 0f, 1, "in", true );
			endSize.DefaultFrom = "Size";
			list.Add( endSize );
			list.Add( ShaderControl( false ) );
		}
		else if ( kind == "Draw" )
		{
			var shape = new PicassoEffectControl();
			shape.Field = "Shape";
			shape.Label = "Shape";
			shape.Kind = PicassoEffectControl.Shape;
			shape.Tip = "The shape it draws.";
			shape.Space = "Shapes";
			shape.Choices = Shapes();
			foreach ( var s in shape.Choices ) shape.ChoiceWords.Add( ShapeWords( s ) );
			shape.DefaultText = "Circle";
			list.Add( shape );
			list.Add( ColourControl( "Color", "Colour", "The shape's colour.", "#ffffff", false ) );
			list.Add( NumberControl( "Scale", "Size", "How big the shape is.", 0.1f, 48f, 8f, 0f, 1, "in", false ) );
			list.Add( NumberControl( "Width", "Line width", "How thick its lines are.", 0.05f, 8f, 0.4f, 0f, 2, "in", false ) );
			list.Add( NumberControl( "Spin", "Spin", "Turns the shape in its plane.", -720f, 720f, 0f, 0f, 0, "deg/s", false ) );
			list.Add( ChoiceControl( "Facing", "Facing", "Which way the shape faces.", "Facing", new List<string> { "Forward", "Back", "Left", "Right", "Flat", "Camera", "Up", "Down" }, new List<string> { "Forward", "Back", "Left", "Right", "Flat on the ground", "The camera", "Up", "Down" }, "Forward", true ) );
			list.Add( RhythmControl() );
		}
		else if ( kind == "Beam" )
		{
			list.Add( ColourControl( "Color", "Colour", "The beam's colour at its start.", "#ffffff", false ) );
			var end = ColourControl( "ColorEnd", "End colour", "The beam's colour at its end.", "#ffffff", false );
			end.DefaultFrom = "Color";
			list.Add( end );
			list.Add( NumberControl( "Size", "Width", "How wide the beam is.", 0.1f, 8f, 1f, 0f, 1, "in", false ) );
			var to = JointControl( "ToJoint", "To joint", "Where the beam runs to.", "" );
			list.Add( to );
			var endSize = NumberControl( "SizeEnd", "End width", "How wide the beam is at its end.", 0f, 8f, 1f, 0f, 1, "in", true );
			endSize.DefaultFrom = "Size";
			list.Add( endSize );
			list.Add( NumberControl( "Keep", "Points", "How many points the beam bends through.", 2f, 33f, 16f, 1f, 0, "", true ) );
			list.Add( NumberControl( "Spread", "Length", "How far it runs either way without a joint to run to.", 0f, 48f, 12f, 0f, 1, "in", true ) );
		}
		else if ( kind == "Ghost" )
		{
			list.Add( ColourControl( "Color", "Colour", "The afterimages' colour.", "#99d9ff", false ) );
			list.Add( NumberControl( "Every", "Every", "How often a copy is left behind.", 0.05f, 2f, 0.1f, 0f, 2, "s", false ) );
			list.Add( NumberControl( "Lifetime", "Fade time", "How long each copy takes to fade.", 0.1f, 2f, 0.5f, 0f, 1, "s", false ) );
			list.Add( NumberControl( "Copies", "Copies", "How many copies show at once.", 1f, 4f, 4f, 1f, 0, "", true ) );
			list.Add( ToggleControl( "OnlyWhenMoving", "Only while moving", "Leaves copies only while you move.", true, true ) );
			list.Add( ToggleControl( "WithWeapon", "With the weapon", "The copies hold your weapon too.", false, true ) );
			list.Add( ShaderControl( true ) );
		}

		// Every kind plays a sound as it starts showing (with Plays: at each moment), in the basic controls
		list.Add( SoundControl() );
		// An afterimage copies the whole body: no joint or place of its own
		if ( kind == "Ghost" ) return list;
		list.Add( JointControl( "Joint", "Joint", "Where this layer sits (the effect's joint unless set). Click a joint on your character to pick it.", "" ) );
		list.Add( OffsetControl( "Where this layer sits from its joint, in inches. Drag the gizmo on your character to move it." ) );
		list.Add( ToggleControl( "Bolted", "Locked to the joint", "Turns with its joint, its sprites in the joint's space.", false, true ) );
		return list;
	}

	// ---- Layers to add

	/// <summary>The layers the Add layer menu offers, by name ("Sparks", "Embers" …).</summary>
	public static List<string> LayerPresets() => new List<string> { "Sparks", "Embers", "Smoke", "Orbit", "Light", "Trail", "Ring", "Star", "Beam", "Afterimage" };

	/// <summary>The kind of layer a preset makes.</summary>
	public static string PresetKind( string preset )
	{
		if ( preset == "Light" ) return "Light";
		if ( preset == "Trail" ) return "Trail";
		if ( preset == "Ring" || preset == "Star" ) return "Draw";
		if ( preset == "Beam" ) return "Beam";
		if ( preset == "Afterimage" ) return "Ghost";
		return "Sprite";
	}

	/// <summary>A preset's lines with its layer called <paramref name="name"/> (a declaration and plain settings, nothing else).</summary>
	public static string PresetBlock( string preset, string name )
	{
		var n = name;
		if ( preset == "Embers" ) return Lines( n, "Sprite()", "Color = Color.Parse( \"#ff7a1f\" )|ColorEnd = Color.Parse( \"#ff2200\" )|Picture = Picture.Ember|Size = 1.2|SizeEnd = 0.2|Amount = 15|Speed = 4|Gravity = -30|Lifetime = 1.5|Spread = 6" );
		if ( preset == "Smoke" ) return Lines( n, "Sprite()", "Color = Color.Parse( \"#6b6b6b\" )|Picture = Picture.Soft|Solid = true|Size = 4|SizeEnd = 10|Amount = 8|Speed = 6|Gravity = -20|Lifetime = 2.5|Spread = 4" );
		if ( preset == "Orbit" ) return Lines( n, "Sprite()", "Color = Color.Parse( \"#9ad7ff\" )|ComesFrom = ComesFrom.Ring|Spread = 10|Keep = 12|Size = 1|Spin = 60" );
		if ( preset == "Light" ) return Lines( n, "Light()", "Color = Color.Parse( \"#ffaa33\" )|Size = 60|Amount = 1.2" );
		if ( preset == "Trail" ) return Lines( n, "Trail()", "Joint = Joint.RightHand|Color = Color.Parse( \"#66ccff\" )|Size = 2|Lifetime = 0.5" );
		if ( preset == "Ring" ) return Lines( n, "Draw( Shapes.Circle )", "Joint = Joint.Crown|Facing = Facing.Flat|Scale = 6|Width = 0.3|Color = Color.Parse( \"#ffd84a\" )|Spin = 30" );
		if ( preset == "Star" ) return Lines( n, "Draw( Shapes.Star5 )", "Offset = new Vector3( 10, 0, 0 )|Scale = 5|Color = Color.Parse( \"#ffffff\" )|Spin = 45" );
		if ( preset == "Beam" ) return Lines( n, "Beam()", "Joint = Joint.LeftHand|ToJoint = Joint.RightHand|Color = Color.Parse( \"#33e0ff\" )|ColorEnd = Color.Parse( \"#ff40ff\" )|Size = 1" );
		if ( preset == "Afterimage" ) return Lines( n, "Ghost()", "Every = 0.1|Lifetime = 0.4|Color = Color.Parse( \"#66ccff\" )" );
		return Lines( n, "Sprite()", "Color = Color.Parse( \"#ffcc33\" )|ComesFrom = ComesFrom.Sphere|Size = 1|Amount = 30|Speed = 30|Gravity = 60|Lifetime = 0.6|Spread = 3" );
	}

	/// <summary>The script a new effect starts with: sparks round the chest and a soft light, all plain lines.</summary>
	public static string NewEffect( string name )
	{
		return "// " + name + ": change it with the controls, or here\n"
			+ "Effect.Name = " + PicassoEffectRecipe.Text( name ) + ";\n"
			+ "Effect.Joint = Joint.Chest;\n\n"
			+ PresetBlock( "Sparks", "sparks" ) + "\n\n"
			+ PresetBlock( "Light", "glow" ) + "\n";
	}

	// The declaration, then each "|"-separated setting as its own line
	static string Lines( string name, string maker, string settings )
	{
		var text = "var " + name + " = " + maker + ";";
		foreach ( var line in settings.Split( '|' ) )
			if ( line != "" ) text += "\n" + name + "." + line + ";";
		return text;
	}

	// ---- Makers

	static PicassoEffectControl NumberControl( string field, string label, string tip, float min, float max, float value, float step, int decimals, string unit, bool advanced )
	{
		var c = new PicassoEffectControl();
		c.Field = field;
		c.Label = label;
		c.Kind = PicassoEffectControl.Number;
		c.Tip = tip;
		c.Min = min;
		c.Max = max;
		c.Default = value;
		c.Step = step;
		c.Decimals = decimals;
		c.Unit = unit;
		c.Advanced = advanced;
		return c;
	}

	static PicassoEffectControl ColourControl( string field, string label, string tip, string hex, bool advanced )
	{
		var c = new PicassoEffectControl();
		c.Field = field;
		c.Label = label;
		c.Kind = PicassoEffectControl.Colour;
		c.Tip = tip;
		c.DefaultText = hex;
		c.Advanced = advanced;
		return c;
	}

	static PicassoEffectControl ToggleControl( string field, string label, string tip, bool on, bool advanced )
	{
		var c = new PicassoEffectControl();
		c.Field = field;
		c.Label = label;
		c.Kind = PicassoEffectControl.Toggle;
		c.Tip = tip;
		c.DefaultText = on ? "true" : "false";
		c.Advanced = advanced;
		return c;
	}

	static PicassoEffectControl ChoiceControl( string field, string label, string tip, string space, List<string> choices, List<string> words, string first, bool advanced )
	{
		var c = new PicassoEffectControl();
		c.Field = field;
		c.Label = label;
		c.Kind = PicassoEffectControl.Choice;
		c.Tip = tip;
		c.Space = space;
		c.Choices = choices;
		c.ChoiceWords = words;
		c.DefaultText = first;
		c.Advanced = advanced;
		return c;
	}

	static PicassoEffectControl JointControl( string field, string label, string tip, string first )
	{
		var c = new PicassoEffectControl();
		c.Field = field;
		c.Label = label;
		c.Kind = PicassoEffectControl.Joint;
		c.Tip = tip;
		c.Space = "Joint";
		c.Choices = Joints();
		foreach ( var j in c.Choices ) c.ChoiceWords.Add( JointWords( j ) );
		c.DefaultText = first;
		return c;
	}

	static PicassoEffectControl OffsetControl( string tip )
	{
		var c = new PicassoEffectControl();
		c.Field = "Offset";
		c.Label = "Offset";
		c.Kind = PicassoEffectControl.Offset;
		c.Tip = tip;
		c.Min = -PicassoFxLayer.MaxOffset;
		c.Max = PicassoFxLayer.MaxOffset;
		c.Decimals = 1;
		c.Unit = "in";
		c.Advanced = true;
		return c;
	}

	static PicassoEffectControl ShaderControl( bool ghost )
	{
		var c = new PicassoEffectControl();
		c.Field = "Shader";
		c.Label = "Shader";
		c.Kind = PicassoEffectControl.Choice;
		c.Tip = "How it is drawn: Default, or one of the stock shaders.";
		c.Space = "Shader";
		var ids = ghost ? new List<int> { PicassoFxShaders.Default, PicassoFxShaders.Rim, PicassoFxShaders.Dissolve, PicassoFxShaders.Glitter, PicassoFxShaders.Fire } : new List<int>();
		if ( !ghost ) for ( int id = 0; id < PicassoFxShaders.Count; id++ ) ids.Add( id );
		foreach ( var id in ids )
		{
			c.Choices.Add( PicassoFxShaders.Name( id ) );
			c.ChoiceWords.Add( PicassoFxShaders.ShortName( id ) );
		}
		c.DefaultText = "Default";
		c.Advanced = true;
		return c;
	}

	static PicassoEffectControl SoundControl()
	{
		var c = new PicassoEffectControl();
		c.Field = "Sound";
		c.Label = "Sound";
		c.Kind = PicassoEffectControl.Sound;
		c.Tip = "A sound it plays each time it starts showing (with Plays set: each time that happens).";
		c.Choices.Add( "" );
		c.ChoiceWords.Add( "None" );
		foreach ( var name in PicassoFxSounds.Names() )
		{
			c.Choices.Add( name );
			c.ChoiceWords.Add( PicassoFxSounds.ShortName( name ) );
		}
		c.DefaultText = "";
		return c;
	}

	static PicassoEffectControl RhythmControl()
	{
		return ChoiceControl( "Rhythm", "Animation", "How it changes by itself over time.", "Rhythm", new List<string> { "Steady", "Pulse", "Flicker", "Rainbow", "Spin", "Jiggle" }, new List<string> { "Steady", "Pulse", "Flicker", "Rainbow", "Spin", "Jiggle" }, "Steady", true );
	}
}
