/// <summary>
/// The effects language's reference: an entry (<see cref="PicassoFxDoc"/>) for every name the library has (functions,
/// constants, choices, stock shapes, members, inputs, events), every keyword, and a few guide pages to start from, each
/// with a description and a whole small script as its example. The code editor's completion, hover help and reference
/// panel read it. Entries for colours, vectors, joints, choices and stock shapes are made from the library's own lists,
/// so nothing the library has is missing.
/// </summary>
public sealed class PicassoFxDocs
{
	public List<PicassoFxDoc> Entries { get; set; } = new List<PicassoFxDoc>();

	/// <summary>The known values texts take, by call argument or member (completion inside quotes, "did you mean").</summary>
	public PicassoFxValueSets Values { get; set; } = new PicassoFxValueSets();
	Dictionary<string, PicassoFxDoc> _byKey = new Dictionary<string, PicassoFxDoc>();

	/// <summary>The categories, in the reference's order.</summary>
	public List<string> Categories { get; set; } = new List<string>();

	public PicassoFxDocs( PicassoFxLibrary library )
	{
		Guides();
		Keywords();
		Layers();
		LayerFields();
		Shapes( library );
		Maths( library );
		Colours( library );
		Vectors( library );
		Choices( library );
		Effect();
		Particles();
		Inputs();
		Events();
		Weapons();
		PicassoFxExtraDocs.Add( this, library );
		PicassoFxParityDocs.Add( this );
	}

	// A document's own entries (see PicassoCodeDocument.Docs), added while it is open after the language's own: their
	// keys, new categories, and the language's entries they stand in for (a document's Wear( item ) is not the effects'
	// Wear) to put back. Script objects can't be compared, so entries are found again by key and place
	List<string> _extraKeys = new List<string>();
	List<string> _extraCategories = new List<string>();
	Dictionary<string, PicassoFxDoc> _shadowed = new Dictionary<string, PicassoFxDoc>();
	int _ownCount = -1;

	/// <summary>Adds <paramref name="docs"/> to the reference (in place of the last ones added; null or none: back to the language's own). A document's entry stands in for the language's of the same key while it is set.</summary>
	public void SetExtra( List<PicassoFxDoc> docs )
	{
		if ( _ownCount >= 0 && _ownCount <= Entries.Count ) Entries.RemoveRange( _ownCount, Entries.Count - _ownCount );
		foreach ( var key in _extraKeys )
		{
			if ( _shadowed.ContainsKey( key ) ) _byKey[key] = _shadowed[key];
			else _byKey.Remove( key );
		}
		foreach ( var category in _extraCategories ) Categories.Remove( category );
		_shadowed.Clear();
		_extraKeys.Clear();
		_extraCategories.Clear();
		_ownCount = Entries.Count;
		if ( docs is null ) return;

		foreach ( var entry in docs )
		{
			if ( entry is null || entry.Key == "" || _extraKeys.Contains( entry.Key ) ) continue;
			if ( _byKey.ContainsKey( entry.Key ) ) _shadowed[entry.Key] = _byKey[entry.Key];
			_extraKeys.Add( entry.Key );
			_byKey[entry.Key] = entry;
			Entries.Add( entry );
			if ( Categories.Contains( entry.Category ) ) continue;
			Categories.Add( entry.Category );
			_extraCategories.Add( entry.Category );
		}
	}

	/// <summary>The entry for <paramref name="key"/> (<c>Math.Sin</c>, <c>.Size</c>, <c>t</c>, ...), or null.</summary>
	public PicassoFxDoc Find( string key ) => key is not null && _byKey.ContainsKey( key ) ? _byKey[key] : null;

	/// <summary>The entries under <c>space.</c> (<c>Math</c> → Sin, PI, ...).</summary>
	public List<PicassoFxDoc> In( string space )
	{
		var found = new List<PicassoFxDoc>();
		var prefix = space + ".";
		foreach ( var entry in Entries ) if ( entry.Key.StartsWith( prefix ) ) found.Add( entry );
		return found;
	}

	/// <summary>Every member entry (<c>.Size</c>, <c>.Circle</c>, ...).</summary>
	public List<PicassoFxDoc> Members()
	{
		var found = new List<PicassoFxDoc>();
		foreach ( var entry in Entries ) if ( entry.Key.StartsWith( "." ) ) found.Add( entry );
		return found;
	}

	public void Add( int kind, string category, string key, string name, string signature, string summary, string example )
	{
		var entry = new PicassoFxDoc();
		entry.Kind = kind;
		entry.Category = category;
		entry.Key = key;
		entry.Name = name;
		entry.Signature = signature;
		entry.Summary = summary;
		entry.Example = example;
		if ( _byKey.ContainsKey( key ) ) return;
		_byKey[key] = entry;
		Entries.Add( entry );
		if ( !Categories.Contains( category ) ) Categories.Add( category );
	}

	// ---- Guide pages

	void Guides()
	{
		var start = "Start here";
		Add( PicassoFxDoc.KindGuide, start, "Scripts", "Scripts", "An effect is a script",
			"Every effect is a short script written like C#: statements end with ;, blocks are in { }. Its top runs once and makes the layers (sprites, lights, trails, drawn shapes) on a joint of your body; functions named after events (OnUpdate, OnJump, ...) run while you wear it. Every name is checked as you type, mistakes are underlined with what is wrong, and a script that compiles shows on your character at once. A script runs in its own budget and can only reach its effect.",
			"Effect.Name = \"Glow\";\nEffect.Joint = Joint.RightHand;\n\nvar glow = Sprite();\nglow.Color = Color.Parse( \"#7af0ff\" );\nglow.Amount = 20;\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 2 + Math.Sin( t * 4 );\n}" );
		Add( PicassoFxDoc.KindGuide, start, "Editor keys", "Editor keys", "The code window's keys",
			"Ctrl+S save, Esc go back (what isn't saved is put back). Ctrl+Z undo, Ctrl+Y or Ctrl+Shift+Z redo, Ctrl+A select all, Ctrl+C / Ctrl+X / Ctrl+V copy, cut and paste (with nothing selected: the whole line). Ctrl+D duplicate the line, Ctrl+Shift+K delete it, Alt+Up / Alt+Down move it, Ctrl+Enter / Ctrl+Shift+Enter a new line below / above. Tab / Shift+Tab indent and outdent, Ctrl+/ comment. Ctrl+F find, Ctrl+H replace, F3 / Shift+F3 next and previous, Ctrl+G go to line. Ctrl+Space completion, F12 go to definition, F1 this reference, Alt+Shift+F format. Ctrl+= / Ctrl+- / Ctrl+0 make the code bigger, smaller, or its usual size. Ctrl+Shift+[ / Ctrl+Shift+] fold and unfold here, Ctrl+K then Ctrl+0 fold all data, Ctrl+K then Ctrl+J unfold everything; the chevrons beside the line numbers, a click on a folded chip and the right-click menu do the same (long data starts folded; saving, find and copy always use the whole text). Home the line's first character (again: its start), End its end, Ctrl+Left / Ctrl+Right by word, Ctrl+Backspace / Ctrl+Delete delete by word. The window: drag its title bar to move it, its edges or corner to size it, double-click the title bar to maximise.",
			"// Ctrl+D under this line makes a second sprite line; Alt+Up moves it back over\nvar glow = Sprite();\nglow.Size = 2;" );
		Add( PicassoFxDoc.KindGuide, start, "Variables", "Variables", "var name = value;",
			"var x = 1; makes a variable (a type instead of var is checked loosely: float, bool, string, Vector3, Color, Shape, Layer, List). Set it with =, +=, -=, *=, /=, %=, and count with ++ and --. A variable at the top of the script can be used by every function, even one written above it.",
			"var count = 3;\ncount += 2;\ncount++;\nfloat size = 1.5;\nbool on = true;\nvar glow = Sprite();\nglow.Size = on ? size * count : 1;" );
		Add( PicassoFxDoc.KindGuide, start, "Functions and events", "Functions and events", "void Name( float a ) { ... }",
			"Functions are written at the top of the script, outside other blocks: a type (void when it returns nothing), its name and its arguments (types optional). return gives back a value. A function named after an event runs when it happens: OnUpdate( float dt ) every frame, OnJump(), OnLand( float fallSpeed ), OnStartMoving(), OnStopMoving(), OnCrouch(), OnUncrouch().",
			"var glow = Sprite();\n\nfloat Pulse( float speed )\n{\n\treturn 2 + Math.Sin( t * speed );\n}\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = Pulse( 6 );\n}\n\nvoid OnJump()\n{\n\tglow.Emit( 10 );\n}" );
		Add( PicassoFxDoc.KindGuide, start, "Particle functions", "Particle functions", "layer.Particle = p => { ... };",
			"A sprite layer's Particle is a function run for every sprite each frame, with the sprite as its argument: read p.Index, p.Count, p.Age, p.Life, p.Seed, p.Position and set p.Color, p.Alpha, p.Size, p.Rotation, p.Offset. Write it as a lambda (p => { ... }) at the top of the script, or give it a function's name.",
			"var dots = Sprite();\ndots.Keep = 16;\ndots.ComesFrom = ComesFrom.Ring;\ndots.Spread = 10;\ndots.Particle = p =>\n{\n\tp.Color = Color.FromHsv( p.Index * 22 + t * 90, 1, 1 );\n\tp.Size = 1 + p.Life;\n};" );
		Add( PicassoFxDoc.KindGuide, start, "Lists", "Lists", "new[] { a, b, c }",
			"A list is written new[] { a, b, c } (64 values at most; List.Create( n, value ) for more) and counted from 0: list[0] is the first, list.Count how many. Go through one with foreach ( var x in list ) { } or a for loop.",
			"var colours = new[] { Color.Red, Color.Orange, Color.Yellow };\nvar glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tvar i = Math.Floor( t ) % colours.Count;\n\tglow.Color = colours[i];\n}" );
		Add( PicassoFxDoc.KindGuide, start, "Shaders", "Shaders", "layer.Shader = Shader.LitSmoke;",
			"A sprite or trail layer draws with Default, the standard particle sprite, unless you give it one of the stock shaders: Soft, LitSmoke, Dissolve, Sparks, Ribbon, Rim, Glitter, Fire, Heat or Flag. Write layer.Shader = Shader.Sparks; or by name, layer.Shader = \"lit smoke\"; (a name no shader has draws with Default and says so). layer.ShaderAmount (0 to 1) is the shader's one knob. On a trail, Ribbon draws a band along its path and the others a particle at each point of it. Slow machines and far effects draw them with less detail on their own. The Effects page picks them without code.",
			"var smoke = Sprite();\nsmoke.Shader = Shader.LitSmoke;\nsmoke.ShaderAmount = 0.7;\nsmoke.Color = Color.Gray;\nsmoke.Size = 6;\nsmoke.Gravity = -10;\n\nvar sparks = Sprite();\nsparks.Shader = \"sparks\";\nsparks.Speed = 60;\nsparks.ComesFrom = ComesFrom.Sphere;" );
		Add( PicassoFxDoc.KindGuide, start, "Bolted effects", "Bolted effects", "Effect.Bolted = true;",
			"Every layer sits on its joint in the frame you see, with no delay. On its own a layer follows where the joint is and turns the way the body faces, so a halo stays level while the head nods. Effect.Bolted = true; locks the whole effect to its joint: it leans, nods and turns with the joint itself, its offsets turn with it, and its sprites are made and kept in the joint's space (as Follow, so they never trail behind). layer.Bolted = true; locks one layer. Trails still trail: a trail is the path its joint draws. Leave Bolted off for smoke, sparks and embers you want left behind as you move.",
			"// A halo locked to the head, with dust left behind it as you move\nEffect.Name = \"Locked halo\";\nEffect.Joint = Joint.Crown;\n\nvar ring = Draw( Shapes.Circle );\nring.Facing = Facing.Flat;\nring.Scale = 5;\nring.Color = Color.Parse( \"#ffd84a\" );\nring.Bolted = true;\n\nvar dust = Sprite();\ndust.Amount = 10;\ndust.Size = 0.6;" );
		Add( PicassoFxDoc.KindGuide, start, "Limits", "Limits", "Budgets and caps",
			"Building gets 30,000 instructions and each effect 2,000 a frame for its events and particle functions together: a run over budget stops where it is and keeps what it set. Calls go 32 deep, a script has at most 64 functions, 128 top-level names, 64 locals a function, 8 layers, 32 shapes and 16 KB of text. Dividing by 0 gives 0.",
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\t// A small loop is cheap; an endless one stops at the budget\n\tvar total = 0;\n\tfor ( var i = 0; i < 10; i++ ) total += i;\n\tglow.Size = total / 20;\n}" );
	}

	// ---- Keywords

	void Keywords()
	{
		var words = "Keywords";
		Keyword( words, "var", "var name = value;", "Declares a variable whose type is its value's.", "var glow = Sprite();\nvar size = 2;\nglow.Size = size;" );
		Keyword( words, "void", "void Name( args ) { }", "A function that returns nothing (events are void functions).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 1 + t % 2;\n}" );
		Keyword( words, "float", "float name = 1.5;", "A number (all numbers are the same kind; int and double are taken too). A float declared without a value starts at 0.", "float size = 1.5;\nvar glow = Sprite();\nglow.Size = size * 2;" );
		Keyword( words, "int", "int count = 3;", "A number, read as whole by nothing but you: the language has one kind of number.", "int count = 3;\nvar glow = Sprite();\nglow.Amount = count * 10;" );
		Keyword( words, "double", "double x = 0.25;", "A number, the same as float.", "double half = 0.5;\nvar glow = Sprite();\nglow.Size = half;" );
		Keyword( words, "bool", "bool on = true;", "true or false. Conditions must be bools.", "bool on = true;\nvar glow = Sprite();\nglow.Off = !on;" );
		Keyword( words, "string", "string text = \"hi\";", "Text in double quotes; + joins texts with anything.", "string name = \"Glow\";\nEffect.Name = name + \" 2\";\nvar glow = Sprite();" );
		Keyword( words, "object", "object x;", "Any value; declared without one, it is empty until set.", "object shape;\nshape = Shapes.Heart;\nvar drawn = Draw( shape );" );
		Keyword( words, "true", "true", "The bool that is on.", "var glow = Sprite();\nglow.Follow = true;" );
		Keyword( words, "false", "false", "The bool that is off.", "var glow = Sprite();\nglow.Solid = false;" );
		Keyword( words, "new", "new[] { a, b }  new Vector3( x, y, z )  new Color( r, g, b )", "Makes a list, a vector or a colour (Vector3( ... ) and Color( ... ) work without new too).", "var sizes = new[] { 1, 2, 3 };\nvar glow = Sprite();\nglow.Offset = new Vector3( 0, 0, sizes[2] );" );
		Keyword( words, "if", "if ( condition ) { } else if ( condition ) { } else { }", "Runs a block when the condition is true; else if and else try the next ones. A single statement needs no braces.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tif ( moving ) glow.Amount = 40;\n\telse if ( crouching ) glow.Amount = 5;\n\telse glow.Amount = 15;\n}" );
		Keyword( words, "else", "else { }", "What runs when the if before it (and every else if) was false.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tif ( grounded ) { glow.Size = 2; }\n\telse { glow.Size = 4; }\n}" );
		Keyword( words, "for", "for ( var i = 0; i < n; i++ ) { }", "Repeats a block: the start runs once, the block runs while the condition is true, the step after each time.", "var ring = Shape();\nfor ( var i = 0; i < 6; i++ )\n{\n\tring.Circle( 0.2 + i * 0.15, 32 );\n}\n\nvar drawn = Draw( ring );" );
		Keyword( words, "foreach", "foreach ( var x in list ) { }", "Runs a block once for each value of a list, in order.", "var total = 0;\nforeach ( var n in new[] { 1, 2, 3 } )\n{\n\ttotal += n;\n}\n\nvar glow = Sprite();\nglow.Size = total;" );
		Keyword( words, "in", "foreach ( var x in list )", "Separates a foreach's name from its list.", "var glow = Sprite();\nforeach ( var size in new[] { 1, 2 } ) glow.Size = size;" );
		Keyword( words, "while", "while ( condition ) { }", "Repeats a block while the condition is true.", "var n = 1;\nwhile ( n < 100 ) n *= 2;\nvar glow = Sprite();\nglow.Amount = n / 2;" );
		Keyword( words, "break", "break;", "Leaves the loop it is in.", "var found = 0;\nfor ( var i = 0; i < 100; i++ )\n{\n\tif ( i * i > 50 ) { found = i; break; }\n}\n\nvar glow = Sprite();\nglow.Size = found;" );
		Keyword( words, "continue", "continue;", "Skips to the loop's next turn.", "var ring = Shape();\nfor ( var i = 0; i < 8; i++ )\n{\n\tif ( i % 2 == 0 ) continue;\n\tring.Circle( i * 0.1, 24 );\n}\n\nvar drawn = Draw( ring );" );
		Keyword( words, "return", "return value;", "Ends a function, giving back a value (or nothing: return;).", "float Twice( float x )\n{\n\treturn x * 2;\n}\n\nvar glow = Sprite();\nglow.Size = Twice( 1.5 );" );
		Keyword( words, "=>", "p => { ... }  float Twice( float x ) => x * 2;", "A lambda: a function written where a value goes (a particle function), or the short body of a function.", "float Twice( float x ) => x * 2;\nvar glow = Sprite();\nglow.Particle = p => p.Size = Twice( 1 );" );
		Keyword( words, "Operators", "+ - * / %  == != < <= > >=  && || !  c ? a : b", "Arithmetic (on numbers, and + - on vectors and colours, * / by numbers; / and % by 0 give 0; + joins text), comparison, logic (&& and || stop early), and the conditional value c ? a : b.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = moving && grounded ? 3 : 1;\n\tglow.Off = !(speed >= 0);\n}" );
		Keyword( words, "Comments", "// a line   /* a block */", "Text the script skips: // to the end of the line, /* ... */ anywhere.", "// A glow on the chest\nvar glow = Sprite(); /* made once */" );
	}

	void Keyword( string category, string word, string signature, string summary, string example ) =>
		Add( PicassoFxDoc.KindKeyword, category, word, word, signature, summary, example );

	// ---- Layers

	void Layers()
	{
		var layers = "Layers";
		Add( PicassoFxDoc.KindFunction, layers, "Sprite", "Sprite", "Sprite()", "A layer of sprites (glowing particles) on the effect's joint. Set its look with its fields; at most 8 layers an effect.", "var sparks = Sprite();\nsparks.Color = Color.Orange;\nsparks.Amount = 30;\nsparks.Speed = 20;" );
		Add( PicassoFxDoc.KindFunction, layers, "Light", "Light", "Light()", "A point light: Color is its colour, Size its reach in inches, Amount its brightness (0 to 4).", "var glow = Light();\nglow.Color = Color.Parse( \"#ff7a1f\" );\nglow.Size = 60;\nglow.Amount = 1.5;" );
		Add( PicassoFxDoc.KindFunction, layers, "Trail", "Trail", "Trail()", "A trail drawn behind the joint as it moves: Size is its width, Lifetime how long it stays.", "Effect.Joint = Joint.RightHand;\nvar trail = Trail();\ntrail.Color = Color.Cyan;\ntrail.Size = 1;\ntrail.Lifetime = 0.4;" );
		Add( PicassoFxDoc.KindFunction, layers, "Draw", "Draw", "Draw( shape )", "Shows a shape in 3D: its strokes as lines Width thick, fills hatched, solids tinted. Scale is inches per shape unit, Facing which way it faces.", "var star = Shape();\nstar.Star( 5, 1, 0.45 );\nvar drawn = Draw( star );\ndrawn.Scale = 6;\ndrawn.Color = Color.Yellow;" );
		Add( PicassoFxDoc.KindFunction, layers, "Shape", "Shape", "Shape()", "A new empty shape to draw into: x right, y up, z out of its plane; stock shapes span -1 to 1. At most 32 shapes an effect.", "var s = Shape();\ns.Point( -1, 0 );\ns.Point( 0, 1 );\ns.Point( 1, 0 );\ns.EndLoop();\nvar drawn = Draw( s );" );
		Add( PicassoFxDoc.KindFunction, layers, "Print", "Print", "Print( value )", "Shows a value under the code (the last few printed): for finding out what a script sees.", "Print( \"Hello\" );\nPrint( 2 + 3 );\nvar glow = Sprite();" );
		Add( PicassoFxDoc.KindFunction, layers, "List.Create", "Create", "List.Create( count, value )", "A list of count copies of value (up to 1024): for lists longer than 64 written out.", "var sizes = List.Create( 100, 1 );\nsizes[3] = 4;\nvar glow = Sprite();\nglow.Size = sizes[3];" );
		Add( PicassoFxDoc.KindType, layers, "List", "List", "List", "Lists: new[] { a, b }, List.Create( n, v ), list[i] (from 0), list.Count.", "var list = List.Create( 3, 0 );\nlist[0] = 2;\nvar glow = Sprite();\nglow.Size = list[0] + list.Count;" );
		Add( PicassoFxDoc.KindType, layers, "Layer", "Layer", "Layer x = Sprite();", "A layer (what Sprite(), Light(), Trail() and Draw() make), as a declared type.", "Layer glow = Sprite();\nglow.Size = 2;" );
	}

	void LayerFields()
	{
		var fields = "Layer fields";
		Member( PicassoFxDoc.KindProperty, fields, "Off", "layer.Off = true;", "Hides the layer while true.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !moving;\n}" );
		Member( PicassoFxDoc.KindProperty, fields, "Joint", "layer.Joint = Joint.Head;", "The joint this layer is on (the effect's own by default). On Effect: the joint every layer starts on.", "var a = Sprite();\na.Joint = Joint.LeftHand;\nvar b = Sprite();\nb.Joint = Joint.RightHand;" );
		Member( PicassoFxDoc.KindProperty, fields, "Offset", "layer.Offset = new Vector3( forward, left, up );", "Where the layer sits from its joint, in inches (24 at most each way). On a sprite in a particle function: that sprite's offset.", "var glow = Sprite();\nglow.Offset = new Vector3( 6, 0, 2 );" );
		Member( PicassoFxDoc.KindProperty, fields, "Color", "layer.Color = Color.Red;", "The layer's colour (a sprite's colour as it starts; a light's colour). In a particle function: that sprite's colour.", "var glow = Sprite();\nglow.Color = Color.Parse( \"#ffcc33\" );" );
		Member( PicassoFxDoc.KindProperty, fields, "ColorEnd", "layer.ColorEnd = Color.Blue;", "The colour a sprite fades to by the end of its life.", "var glow = Sprite();\nglow.Color = Color.Yellow;\nglow.ColorEnd = Color.Red;" );
		Member( PicassoFxDoc.KindProperty, fields, "Size", "layer.Size = 2;", "A sprite's size (0.1 to 48), a light's reach (up to 400), a trail's width. In a particle function: that sprite's size.", "var glow = Sprite();\nglow.Size = 3;" );
		Member( PicassoFxDoc.KindProperty, fields, "SizeEnd", "layer.SizeEnd = 0.5;", "The size a sprite shrinks or grows to by the end of its life.", "var glow = Sprite();\nglow.Size = 3;\nglow.SizeEnd = 0.2;" );
		Member( PicassoFxDoc.KindProperty, fields, "Speed", "layer.Speed = 20;", "How fast sprites leave where they come from, inches a second (up to 200).", "var sparks = Sprite();\nsparks.Speed = 40;\nsparks.ComesFrom = ComesFrom.Sphere;" );
		Member( PicassoFxDoc.KindProperty, fields, "Gravity", "layer.Gravity = -30;", "Pull on sprites, inches a second squared: down when positive, up when negative.", "var embers = Sprite();\nembers.Gravity = -30;\nembers.Speed = 4;" );
		Member( PicassoFxDoc.KindProperty, fields, "Lifetime", "layer.Lifetime = 1.5;", "How long each sprite lives, seconds (0.1 to 5); how long a trail stays.", "var glow = Sprite();\nglow.Lifetime = 2.5;" );
		Member( PicassoFxDoc.KindProperty, fields, "Amount", "layer.Amount = 30;", "Sprites made a second (up to 100); a light's brightness (0 to 4).", "var glow = Sprite();\nglow.Amount = 50;" );
		Member( PicassoFxDoc.KindProperty, fields, "Spread", "layer.Spread = 5;", "How far round its place sprites come from, inches (up to 48).", "var glow = Sprite();\nglow.Spread = 8;\nglow.ComesFrom = ComesFrom.Ring;" );
		Member( PicassoFxDoc.KindProperty, fields, "ComesFrom", "layer.ComesFrom = ComesFrom.Sphere;", "Where sprites start: a Point, inside a Sphere, round a Ring, or along a Shape (see Formation).", "var glow = Sprite();\nglow.ComesFrom = ComesFrom.Ring;\nglow.Spread = 10;" );
		Member( PicassoFxDoc.KindProperty, fields, "Formation", "layer.Formation = shape;", "A shape sprites come from along (inside its fills with Fill); sets ComesFrom to Shape.", "var glow = Sprite();\nglow.Formation = Shapes.Heart;\nglow.Spread = 6;\nglow.Keep = 24;" );
		Member( PicassoFxDoc.KindProperty, fields, "Fill", "layer.Fill = true;", "Sprites come from inside the formation's filled strokes, not along their edges.", "var glow = Sprite();\nglow.Formation = Shapes.Heart;\nglow.Fill = true;\nglow.Spread = 6;" );
		Member( PicassoFxDoc.KindProperty, fields, "Keep", "layer.Keep = 12;", "Keeps that many sprites out at once, spread evenly (64 at most) instead of making them over time.", "var dots = Sprite();\ndots.ComesFrom = ComesFrom.Ring;\ndots.Spread = 8;\ndots.Keep = 12;" );
		Member( PicassoFxDoc.KindProperty, fields, "Follow", "layer.Follow = true;", "Sprites move with the joint instead of staying where they were made.", "var glow = Sprite();\nglow.Follow = true;" );
		Member( PicassoFxDoc.KindProperty, fields, "Bolted", "Effect.Bolted = true;  layer.Bolted = true;", "Locks a layer to its joint (false unless set): it sits and turns with the joint itself, its offset turns with it, and its sprites stay in the joint's space as with Follow. Effect.Bolted locks every layer, whatever each says. Trails still trail. See the Bolted effects guide.",
			"Effect.Joint = Joint.Crown;\n\nvar halo = Draw( Shapes.Circle );\nhalo.Facing = Facing.Flat;\nhalo.Scale = 5;\nhalo.Bolted = true;\n\nvar embers = Sprite();\nembers.Gravity = -20;" );
		Member( PicassoFxDoc.KindProperty, fields, "Solid", "layer.Solid = true;", "Draws sprites solid instead of glowing (added light).", "var smoke = Sprite();\nsmoke.Solid = true;\nsmoke.Color = Color.Gray;" );
		Member( PicassoFxDoc.KindProperty, fields, "Picture", "layer.Picture = Picture.Ember;", "The sprite's picture: Glow, Ember or Soft.", "var embers = Sprite();\nembers.Picture = Picture.Ember;" );
		Member( PicassoFxDoc.KindProperty, fields, "Shader", "layer.Shader = Shader.LitSmoke;", "What a sprite or trail layer draws with: Shader.Default (the standard sprite) or a stock shader; also by name, layer.Shader = \"lit smoke\". See the Shaders guide.", "var sparks = Sprite();\nsparks.Shader = Shader.Sparks;\nsparks.Speed = 60;\nsparks.ComesFrom = ComesFrom.Sphere;" );
		Member( PicassoFxDoc.KindProperty, fields, "ShaderAmount", "layer.ShaderAmount = 0.5;", "The layer's shader's one knob, 0 to 1 (0.5 unless set): smoke density, streak length, how fast ribbons flow, ... (each Shader.* entry says).", "var smoke = Sprite();\nsmoke.Shader = Shader.LitSmoke;\nsmoke.ShaderAmount = 0.9;" );
		Member( PicassoFxDoc.KindProperty, fields, "Particle", "layer.Particle = p => { ... };", "The layer's particle function: run for every sprite each frame, with the sprite (see the Particle entries).", "var dots = Sprite();\ndots.Keep = 8;\ndots.Particle = p =>\n{\n\tp.Alpha = p.Index / p.Count;\n};" );
		Member( PicassoFxDoc.KindProperty, fields, "Shape", "layer.Shape", "The shape a Draw layer shows (read only; change the shape itself).", "var drawn = Draw( Shapes.Star5 );\ndrawn.Shape.Circle( 0.3, 24 );" );
		Member( PicassoFxDoc.KindProperty, fields, "Width", "layer.Width = 0.5;", "How thick a drawn shape's lines are, inches (0.05 to 8).", "var drawn = Draw( Shapes.Circle );\ndrawn.Width = 1;" );
		Member( PicassoFxDoc.KindProperty, fields, "Rotation", "layer.Rotation = new Vector3( pitch, yaw, roll );", "Turns a layer, degrees. In a particle function: the sprite's roll (a number).", "var drawn = Draw( Shapes.Square );\ndrawn.Rotation = new Vector3( 0, 0, 45 );" );
		Member( PicassoFxDoc.KindProperty, fields, "Spin", "layer.Spin = 30;", "Turns the layer in its plane, degrees a second (720 at most).", "var drawn = Draw( Shapes.Star5 );\ndrawn.Spin = 45;" );
		Member( PicassoFxDoc.KindProperty, fields, "Facing", "layer.Facing = Facing.Flat;", "Which way a layer's plane faces: Forward, Back, Left, Right, Flat (on the ground) or Camera.", "var drawn = Draw( Shapes.Circle );\ndrawn.Facing = Facing.Flat;" );
		Member( PicassoFxDoc.KindProperty, fields, "Scale", "layer.Scale = 6;", "Inches per shape unit for a drawn shape or a formation (0.1 to 48).", "var drawn = Draw( Shapes.Heart );\ndrawn.Scale = 10;" );
		Member( PicassoFxDoc.KindProperty, fields, "Kind", "layer.Kind", "What the layer is, as text: Sprite, Light, Trail or Draw (read only).", "var glow = Sprite();\nPrint( glow.Kind );" );
		Member( PicassoFxDoc.KindMethod, fields, "Emit", "layer.Emit( count );", "Makes that many sprites at once (a burst), on top of Amount.", "var pop = Sprite();\npop.Amount = 0;\n\nvoid OnJump()\n{\n\tpop.Emit( 20 );\n}" );
		Member( PicassoFxDoc.KindProperty, fields, "Count", "list.Count  layer.Count  shape.Count", "How many: a list's values, a layer's sprites out now, a shape's points, the effect's layers, a particle function's sprites.", "var list = new[] { 1, 2, 3 };\nvar glow = Sprite();\nglow.Size = list.Count;" );
		Member( PicassoFxDoc.KindProperty, fields, "Name", "Effect.Name = \"Halo\";", "The effect's name.", "Effect.Name = \"Halo\";\nvar glow = Sprite();" );
	}

	public void Member( int kind, string category, string name, string signature, string summary, string example ) =>
		Add( kind, category, "." + name, name, signature, summary, example );

	// ---- Shapes

	void Shapes( PicassoFxLibrary library )
	{
		var methods = "Shape methods";
		Member( PicassoFxDoc.KindMethod, methods, "Point", "shape.Point( x, y[, z] );", "Adds a point to the stroke being drawn; finish it with EndLine, EndLoop or EndFill (500 points a shape at most).", "var s = Shape();\ns.Point( 0, 0 );\ns.Point( 1, 1 );\ns.EndLine();\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "EndLine", "shape.EndLine();", "Finishes the points as an open line.", "var s = Shape();\ns.Point( -1, 0 );\ns.Point( 1, 0 );\ns.EndLine();\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "EndLoop", "shape.EndLoop();", "Finishes the points as a closed outline.", "var s = Shape();\ns.Point( -1, -1 );\ns.Point( 1, -1 );\ns.Point( 0, 1 );\ns.EndLoop();\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "EndFill", "shape.EndFill();", "Finishes the points as a closed, filled outline (drawn hatched; sprites can come from inside it).", "var s = Shape();\ns.Point( -1, -1 );\ns.Point( 1, -1 );\ns.Point( 0, 1 );\ns.EndFill();\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Line", "shape.Line( from, to );", "A straight stroke between two vectors (x, y, z).", "var s = Shape();\ns.Line( new Vector3( -1, 0, 0 ), new Vector3( 1, 0, 0 ) );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Circle", "shape.Circle( radius[, segments] );", "A circle round the middle (48 segments unless given).", "var s = Shape();\ns.Circle( 1, 40 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Polygon", "shape.Polygon( sides, radius );", "A regular polygon round the middle.", "var s = Shape();\ns.Polygon( 6, 1 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Star", "shape.Star( tips, outer, inner );", "A star with that many tips, its tips at outer and its notches at inner radius.", "var s = Shape();\ns.Star( 5, 1, 0.45 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Arc", "shape.Arc( radius, fromDegrees, toDegrees[, segments] );", "Part of a circle, from one angle to another (0 is right, 90 up).", "var s = Shape();\ns.Arc( 1, 0, 180 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Rect", "shape.Rect( width, height );", "A rectangle round the middle.", "var s = Shape();\ns.Rect( 2, 1 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Add", "shape.Add( other, x, y[, scale[, turnDegrees]] );", "Stamps another shape in at x, y, scaled and turned.", "var s = Shape();\nfor ( var i = 0; i < 4; i++ ) s.Add( Shapes.Heart, i - 1.5, 0, 0.4, i * 20 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Box", "shape.Box( centre, size );", "A solid box (vectors in shape units), drawn tinted; 32 solids a shape at most.", "var s = Shape();\ns.Box( Vector3.Zero, new Vector3( 1, 1, 1 ) );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Ball", "shape.Ball( centre, radius );", "A solid ball.", "var s = Shape();\ns.Ball( Vector3.Zero, 0.5 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Tube", "shape.Tube( from, to, radius );", "A solid round tube between two points.", "var s = Shape();\ns.Tube( new Vector3( -1, 0, 0 ), new Vector3( 1, 0, 0 ), 0.1 );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindMethod, methods, "Clear", "shape.Clear();", "Empties the shape (what draws it is rebuilt).", "var s = Shape();\nvar drawn = Draw( s );\n\nvoid OnUpdate( float dt )\n{\n\ts.Clear();\n\ts.Circle( 0.5 + 0.5 * Math.Frac( t ), 32 );\n}" );
		Member( PicassoFxDoc.KindMethod, methods, "Mirror", "shape.Mirror();", "Adds the mirror image across x = 0.", "var s = Shape();\ns.Point( 0.2, 0 );\ns.Point( 1, 0.6 );\ns.Point( 0.6, -0.4 );\ns.EndFill();\ns.Mirror();\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindProperty, methods, "PointCount", "shape.PointCount", "How many points the shape has.", "var s = Shapes.Star5;\nPrint( s.PointCount );\nvar drawn = Draw( s );" );
		Member( PicassoFxDoc.KindProperty, methods, "StrokeCount", "shape.StrokeCount", "How many strokes (lines, loops, fills) the shape has.", "var s = Shape();\ns.Circle( 1 );\ns.Circle( 0.5 );\nPrint( s.StrokeCount );\nvar drawn = Draw( s );" );

		var stock = "Stock shapes";
		Add( PicassoFxDoc.KindType, stock, "Shapes", "Shapes", "Shapes.Heart", "The stock shapes, each spanning -1 to 1 (the effect's own copy).", "var drawn = Draw( Shapes.Heart );\ndrawn.Scale = 6;" );
		foreach ( var name in library.StockNames )
		{
			Add( PicassoFxDoc.KindShape, stock, "Shapes." + name, name, "Shapes." + name, $"The stock {Spaced( name ).ToLowerInvariant()} shape, spanning -1 to 1.",
				$"var drawn = Draw( Shapes.{name} );\ndrawn.Scale = 6;\ndrawn.Color = Color.Yellow;" );
		}

		Add( PicassoFxDoc.KindFunction, stock, "Shapes.Polygon", "Polygon", "Shapes.Polygon( sides )", "A regular polygon with that many sides, radius 1.", "var drawn = Draw( Shapes.Polygon( 7 ) );\ndrawn.Scale = 6;" );
		Add( PicassoFxDoc.KindFunction, stock, "Shapes.Star", "Star", "Shapes.Star( tips, inner )", "A star with that many tips, its notches at inner (tips at 1).", "var drawn = Draw( Shapes.Star( 8, 0.5 ) );\ndrawn.Scale = 6;" );
	}

	// ---- Maths

	void Maths( PicassoFxLibrary library )
	{
		var maths = "Math";
		Add( PicassoFxDoc.KindType, maths, "Math", "Math", "Math.Sin( x )", "Maths on numbers. Angles are radians (Math.PI is half a turn).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 2 + Math.Sin( t * 3 );\n}" );
		MathFunction( "Abs", "Math.Abs( x )", "x without its sign.", "Math.Abs( Math.Sin( t ) ) * 3" );
		MathFunction( "Sign", "Math.Sign( x )", "-1, 0 or 1: the sign of x.", "1 + Math.Sign( Math.Sin( t ) )" );
		MathFunction( "Floor", "Math.Floor( x )", "x rounded down to a whole number.", "1 + Math.Floor( t % 3 )" );
		MathFunction( "Ceiling", "Math.Ceiling( x )", "x rounded up to a whole number.", "Math.Ceiling( t % 3 )" );
		MathFunction( "Round", "Math.Round( x )", "x rounded to the nearest whole number.", "1 + Math.Round( Math.Sin( t ) )" );
		MathFunction( "Frac", "Math.Frac( x )", "The part of x after the point (0 to 1): x - Math.Floor( x ).", "1 + Math.Frac( t ) * 2" );
		MathFunction( "Min", "Math.Min( a, b )", "The smaller of two numbers.", "Math.Min( speed / 50, 4 )" );
		MathFunction( "Max", "Math.Max( a, b )", "The larger of two numbers.", "Math.Max( speed / 50, 1 )" );
		MathFunction( "Clamp", "Math.Clamp( x, min, max )", "x held between min and max.", "Math.Clamp( speed / 40, 0.5, 4 )" );
		MathFunction( "Lerp", "Math.Lerp( a, b, amount )", "From a to b by amount (0 gives a, 1 gives b).", "Math.Lerp( 1, 4, Math.Frac( t ) )" );
		MathFunction( "Sin", "Math.Sin( radians )", "The sine: a smooth wave from -1 to 1, a whole turn every 2 PI.", "2 + Math.Sin( t * 4 )" );
		MathFunction( "Cos", "Math.Cos( radians )", "The cosine: the sine a quarter turn on.", "2 + Math.Cos( t * 4 )" );
		MathFunction( "Tan", "Math.Tan( radians )", "The tangent.", "1 + Math.Clamp( Math.Tan( t ), 0, 2 )" );
		MathFunction( "Atan2", "Math.Atan2( y, x )", "The angle (radians) of the point x, y from the middle.", "1 + Math.Abs( Math.Atan2( 1, 1 ) )" );
		MathFunction( "Sqrt", "Math.Sqrt( x )", "The square root (0 for negative x).", "Math.Sqrt( 9 )" );
		MathFunction( "Pow", "Math.Pow( x, power )", "x to the power.", "Math.Pow( 2, 1 + Math.Frac( t ) )" );
		MathFunction( "Exp", "Math.Exp( x )", "e to the power x.", "Math.Exp( Math.Sin( t ) )" );
		MathFunction( "SmoothStep", "Math.SmoothStep( from, to, x )", "0 before from, 1 after to, easing smoothly between.", "1 + 2 * Math.SmoothStep( 0, 1, Math.Frac( t ) )" );
		MathFunction( "Noise", "Math.Noise( x[, y] )", "Smooth noise from -1 to 1 that wanders as x (and y) change.", "2 + Math.Noise( t * 2 )" );
		MathFunction( "Random", "Math.Random( seed )", "A number from 0 to 1 that is always the same for the same seed.", "1 + 3 * Math.Random( Math.Floor( t ) )" );
		Add( PicassoFxDoc.KindConstant, maths, "Math.PI", "PI", "Math.PI", "Half a turn in radians: 3.14159...", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 2 + Math.Sin( t * Math.PI );\n}" );
	}

	void MathFunction( string name, string signature, string summary, string use ) =>
		Add( PicassoFxDoc.KindFunction, "Math", "Math." + name, name, signature, summary,
			"var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = " + use + ";\n}" );

	// ---- Colours

	void Colours( PicassoFxLibrary library )
	{
		var colours = "Color";
		Add( PicassoFxDoc.KindType, colours, "Color", "Color", "Color( r, g, b[, a] )  new Color( r, g, b, a )",
			"A colour from red, green, blue (and alpha, how opaque) each 0 to 1; also the Color.* names and functions. .R .G .B .A read its parts.",
			"var glow = Sprite();\nglow.Color = new Color( 1, 0.5, 0 );" );
		Add( PicassoFxDoc.KindFunction, colours, "Color.Parse", "Parse", "Color.Parse( \"#rrggbb\" )", "A colour from hex: \"#rgb\", \"#rrggbb\" or \"#rrggbbaa\". The editor shows a swatch beside it; click it to pick another.", "var glow = Sprite();\nglow.Color = Color.Parse( \"#ffcc33\" );" );
		Add( PicassoFxDoc.KindFunction, colours, "Color.FromHsv", "FromHsv", "Color.FromHsv( hueDegrees, saturation, value[, alpha] )", "A colour from a hue (0 to 360 degrees round the rainbow), how strong (0 to 1) and how bright (0 to 1).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Color = Color.FromHsv( t * 60 % 360, 1, 1 );\n}" );
		Add( PicassoFxDoc.KindFunction, colours, "Color.Lerp", "Lerp", "Color.Lerp( a, b, amount )", "From colour a to b by amount (0 to 1).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Color = Color.Lerp( Color.Blue, Color.Red, Math.Frac( t ) );\n}" );
		// By key: the engine refuses KeyValuePair's members over engine structs
		foreach ( var key in library.Colours.Keys )
		{
			var c = library.Colours[key];
			var name = key.Substring( "Color.".Length );
			Add( PicassoFxDoc.KindConstant, colours, key, name, key, $"{name}: red {Number( c.r )}, green {Number( c.g )}, blue {Number( c.b )}, alpha {Number( c.a )}.",
				$"var glow = Sprite();\nglow.Color = {key};" );
		}

		Member( PicassoFxDoc.KindProperty, colours, "R", "colour.R", "A colour's red, 0 to 1 (read only: make a new colour to change it).", "var c = Color.Orange;\nvar glow = Sprite();\nglow.Size = 1 + c.R;" );
		Member( PicassoFxDoc.KindProperty, colours, "G", "colour.G", "A colour's green, 0 to 1.", "var c = Color.Orange;\nvar glow = Sprite();\nglow.Size = 1 + c.G;" );
		Member( PicassoFxDoc.KindProperty, colours, "B", "colour.B", "A colour's blue, 0 to 1.", "var c = Color.Cyan;\nvar glow = Sprite();\nglow.Size = 1 + c.B;" );
		Member( PicassoFxDoc.KindProperty, colours, "A", "colour.A", "A colour's alpha (how opaque), 0 to 1.", "var c = new Color( 1, 1, 1, 0.5 );\nvar glow = Sprite();\nglow.Size = 1 + c.A;" );
	}

	// ---- Vectors

	void Vectors( PicassoFxLibrary library )
	{
		var vectors = "Vector3";
		Add( PicassoFxDoc.KindType, vectors, "Vector3", "Vector3", "Vector3( x, y, z )  new Vector3( x, y, z )",
			"A point or direction: x forward, y left, z up (inches on the body). + and - with vectors, * and / by numbers.",
			"var glow = Sprite();\nglow.Offset = new Vector3( 4, 0, 2 ) * 2;" );
		Add( PicassoFxDoc.KindFunction, vectors, "Vector3.Lerp", "Lerp", "Vector3.Lerp( a, b, amount )", "From a to b by amount (0 to 1).", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Offset = Vector3.Lerp( Vector3.Zero, new Vector3( 0, 0, 10 ), Math.Frac( t ) );\n}" );
		Add( PicassoFxDoc.KindFunction, vectors, "Vector3.Dot", "Dot", "Vector3.Dot( a, b )", "The dot product: how much two directions agree.", "var glow = Sprite();\nglow.Size = 1 + Vector3.Dot( Vector3.Up, new Vector3( 0, 0, 2 ) );" );
		Add( PicassoFxDoc.KindFunction, vectors, "Vector3.Cross", "Cross", "Vector3.Cross( a, b )", "The cross product: a direction square to both.", "var glow = Sprite();\nglow.Offset = Vector3.Cross( Vector3.Forward, Vector3.Left ) * 5;" );
		Add( PicassoFxDoc.KindFunction, vectors, "Vector3.Distance", "Distance", "Vector3.Distance( a, b )", "How far apart two points are.", "var glow = Sprite();\nglow.Size = Vector3.Distance( Vector3.Zero, new Vector3( 3, 4, 0 ) ) / 2;" );
		foreach ( var key in library.Vectors.Keys )
		{
			var v = library.Vectors[key];
			var name = key.Substring( "Vector3.".Length );
			Add( PicassoFxDoc.KindConstant, vectors, key, name, key, $"The vector ( {Number( v.x )}, {Number( v.y )}, {Number( v.z )} ).",
				$"var glow = Sprite();\nglow.Offset = {key} * 6;" );
		}

		Member( PicassoFxDoc.KindProperty, vectors, "X", "vector.X", "A vector's x (forward).", "var v = new Vector3( 3, 0, 0 );\nvar glow = Sprite();\nglow.Size = v.X;" );
		Member( PicassoFxDoc.KindProperty, vectors, "Y", "vector.Y", "A vector's y (left).", "var v = new Vector3( 0, 2, 0 );\nvar glow = Sprite();\nglow.Size = v.Y;" );
		Member( PicassoFxDoc.KindProperty, vectors, "Z", "vector.Z", "A vector's z (up).", "var v = new Vector3( 0, 0, 2 );\nvar glow = Sprite();\nglow.Size = v.Z;" );
		Member( PicassoFxDoc.KindProperty, vectors, "Length", "vector.Length", "How long a vector is.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Size = 1 + velocity.Length / 100;\n}" );
		Member( PicassoFxDoc.KindProperty, vectors, "Normal", "vector.Normal", "The vector made 1 long, same direction.", "var glow = Sprite();\nglow.Offset = new Vector3( 3, 4, 0 ).Normal * 6;" );
	}

	// ---- Choices

	void Choices( PicassoFxLibrary library )
	{
		var joints = library.ChoiceNames[PicassoFxLibrary.ChoiceJoint];
		var parts = new PicassoFxJoints();
		Add( PicassoFxDoc.KindType, "Joint", "Joint", "Joint", "Joint.Head", "The places on the body a layer or the effect can be on.", "Effect.Joint = Joint.Head;\nvar glow = Sprite();" );
		for ( int i = 0; i < joints.Count; i++ )
		{
			var name = joints[i];
			var where = name == "Crown" ? "a little above the head" : name == "Ground" ? "on the ground under the body" : "the " + Spaced( name ).ToLowerInvariant();
			Add( PicassoFxDoc.KindChoice, "Joint", "Joint." + name, name, "Joint." + name, $"On {where} (part: {parts.Part( i ).ToLowerInvariant()}).",
				$"var glow = Sprite();\nglow.Joint = Joint.{name};" );
		}

		Choice( library, PicassoFxLibrary.ChoiceComesFrom, "ComesFrom", "Where a sprite layer's sprites start (layer.ComesFrom).",
			new List<string> { "at one point", "anywhere inside a sphere Spread across", "round a ring Spread across", "along the layer's Formation shape" }, "glow.ComesFrom" );
		Choice( library, PicassoFxLibrary.ChoiceFacing, "Facing", "Which way a layer's plane faces (layer.Facing).",
			new List<string> { "forward, like the body", "back, behind the body", "to the body's left", "to the body's right", "flat on the ground, y forward", "always towards the camera" }, "glow.Facing" );
		Choice( library, PicassoFxLibrary.ChoicePicture, "Picture", "The picture each sprite of a layer is (layer.Picture).",
			new List<string> { "a soft round glow", "a flickering ember", "a soft blurred puff" }, "glow.Picture" );
		var meanings = new List<string>();
		for ( int i = 0; i < PicassoFxShaders.Count; i++ )
		{
			var summary = PicassoFxShaders.Summary( i );
			var meaning = summary.Substring( 0, 1 ).ToLowerInvariant() + summary.Substring( 1, summary.Length - 2 );
			meanings.Add( i == 0 ? meaning : meaning + " (ShaderAmount: " + PicassoFxShaders.AmountMeaning( i ) + ")" );
		}
		Choice( library, PicassoFxLibrary.ChoiceShader, "Shader", "What a sprite or trail layer draws with (layer.Shader): the standard sprite or a stock shader.", meanings, "glow.Shader" );
	}

	void Choice( PicassoFxLibrary library, int kind, string space, string summary, List<string> meanings, string field )
	{
		var names = library.ChoiceNames[kind];
		Add( PicassoFxDoc.KindType, space, space, space, space + "." + names[0], summary, $"var glow = Sprite();\n{field} = {space}.{names[0]};" );
		for ( int i = 0; i < names.Count; i++ )
		{
			var meaning = i < meanings.Count ? meanings[i] : names[i];
			Add( PicassoFxDoc.KindChoice, space, space + "." + names[i], names[i], space + "." + names[i], $"{space}: {meaning}.",
				$"var glow = Sprite();\n{field} = {space}.{names[i]};" );
		}
	}

	// ---- The effect, particles, inputs and events

	void Effect()
	{
		Add( PicassoFxDoc.KindInput, "Effect", "Effect", "Effect", "Effect.Name  Effect.Joint  Effect.Offset  Effect.Bolted", "The effect itself: its Name, the Joint every layer starts on (Joint.Chest unless set) and its Offset from it (forward, left, up inches). Effect.Bolted = true locks every layer to its joint. Effect.Count is how many layers it has.",
			"Effect.Name = \"Crown glow\";\nEffect.Joint = Joint.Crown;\nEffect.Offset = new Vector3( 0, 0, 2 );\nvar glow = Sprite();" );
	}

	void Particles()
	{
		var particle = "Particle";
		Add( PicassoFxDoc.KindType, particle, "Particle", "Particle", "layer.Particle = ( Particle p ) => { ... };", "A sprite, as a particle function gets it.", "var dots = Sprite();\ndots.Keep = 6;\ndots.Particle = ( Particle p ) =>\n{\n\tp.Size = 1 + p.Index;\n};" );
		Member( PicassoFxDoc.KindProperty, particle, "Index", "p.Index", "Which sprite this is, from 0 (read only).", "var dots = Sprite();\ndots.Keep = 8;\ndots.Particle = p => p.Size = 1 + p.Index * 0.3;" );
		Member( PicassoFxDoc.KindProperty, particle, "Age", "p.Age", "How long the sprite has lived, seconds (read only).", "var dots = Sprite();\ndots.Particle = p => p.Alpha = 1 - p.Age;" );
		Member( PicassoFxDoc.KindProperty, particle, "Life", "p.Life", "How far through its life the sprite is, 0 to 1 (read only).", "var dots = Sprite();\ndots.Particle = p => p.Size = 3 * (1 - p.Life);" );
		Member( PicassoFxDoc.KindProperty, particle, "Seed", "p.Seed", "A number of the sprite's own, 0 to 1, for telling sprites apart (read only).", "var dots = Sprite();\ndots.Particle = p => p.Color = Color.FromHsv( p.Seed * 360, 1, 1 );" );
		Member( PicassoFxDoc.KindProperty, particle, "Position", "p.Position", "Where the sprite is in the world (read only).", "var dots = Sprite();\ndots.Particle = p => p.Alpha = Math.Clamp( p.Position.Z / 50, 0, 1 );" );
		Member( PicassoFxDoc.KindProperty, particle, "Alpha", "p.Alpha = 0.5;", "How opaque the sprite is, 0 to 1.", "var dots = Sprite();\ndots.Particle = p => p.Alpha = 0.5 + 0.5 * Math.Sin( t * 4 + p.Index );" );
	}

	void Inputs()
	{
		var inputs = "Inputs";
		Input( inputs, "t", "t", "Seconds since the effect was put on.", "glow.Size = 2 + Math.Sin( t * 3 );" );
		Input( inputs, "time", "time", "Milliseconds since the effect was put on (t * 1000).", "glow.Size = 1 + time % 1000 / 500;" );
		Input( inputs, "dt", "dt", "Seconds since the last frame (OnUpdate's argument too).", "glow.Size += dt;" );
		Input( inputs, "speed", "speed", "How fast you move, inches a second.", "glow.Amount = 5 + speed / 4;" );
		Input( inputs, "velocity", "velocity", "Your movement as a vector (inches a second).", "glow.Offset = velocity * -0.02;" );
		Input( inputs, "grounded", "grounded", "Whether you stand on the ground.", "glow.Off = !grounded;" );
		Input( inputs, "crouching", "crouching", "Whether you crouch.", "glow.Size = crouching ? 1 : 3;" );
		Input( inputs, "moving", "moving", "Whether you move.", "glow.Amount = moving ? 40 : 10;" );
		Input( inputs, "sprinting", "sprinting", "Whether you run (faster than walking, on the ground).", "glow.Amount = sprinting ? 60 : 10;" );
		Input( inputs, "health", "health", "Your health (100 when well, 0 dead).", "glow.Color = Color.Lerp( Color.Red, Color.Green, health / 100 );" );
		Input( inputs, "alive", "alive", "Whether you are alive.", "glow.Off = !alive;" );
		Add( PicassoFxDoc.KindInput, inputs, "Weapon", "Weapon", "Weapon.Name  Weapon.Is( \"physgun\" )  Weapon.Muzzle  Weapon.Direction  Weapon.Ammo",
			"The weapon you hold: its Name (\"\" for none), Is( name ) (any case, part of the name will do: \"m4\" is the m4a1), where its Muzzle is (in the world) and the Direction it aims, and the Ammo in its clip (-1 when it has none).",
			"var glow = Sprite();\nglow.Joint = Joint.Muzzle;\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !Weapon.Is( \"physgun\" );\n\tglow.Size = Weapon.Ammo == 0 ? 4 : 1;\n}" );
	}

	void Input( string category, string key, string signature, string summary, string use ) =>
		Add( PicassoFxDoc.KindInput, category, key, key, signature, summary, "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\t" + use + "\n}" );

	void Events()
	{
		var events = "Events";
		Event( events, "OnUpdate", "void OnUpdate( float dt ) { }", "Runs every frame while worn; dt is the seconds since the last.", "\tglow.Size = 2 + Math.Sin( t * 4 );" );
		Event( events, "OnJump", "void OnJump() { }", "Runs when you jump.", "\tglow.Emit( 20 );" );
		Event( events, "OnLand", "void OnLand( float fallSpeed ) { }", "Runs when you land, with how fast you fell (inches a second).", "\tglow.Emit( Math.Min( fallSpeed / 10, 40 ) );" );
		Event( events, "OnStartMoving", "void OnStartMoving() { }", "Runs when you start moving.", "\tglow.Amount = 40;" );
		Event( events, "OnStopMoving", "void OnStopMoving() { }", "Runs when you stop moving.", "\tglow.Amount = 5;" );
		Event( events, "OnCrouch", "void OnCrouch() { }", "Runs when you crouch.", "\tglow.Off = true;" );
		Event( events, "OnUncrouch", "void OnUncrouch() { }", "Runs when you stand up from a crouch.", "\tglow.Off = false;" );
		Event( events, "OnSprint", "void OnSprint() { }", "Runs when you start running.", "\tglow.Amount = 60;" );
		Event( events, "OnStopSprint", "void OnStopSprint() { }", "Runs when you stop running.", "\tglow.Amount = 10;" );
		Event( events, "OnDeath", "void OnDeath() { }", "Runs when you die. The effect stays where you fell for a few seconds, so a burst here plays out.", "\tglow.Emit( 40 );" );
		Event( events, "OnRespawn", "void OnRespawn() { }", "Runs when you come back after dying.", "\tglow.Emit( 30 );" );
		Event( events, "OnShoot", "void OnShoot( Shot shot ) { }", "Runs for each shot you fire (a physgun or toolgun click counts), with the shot: shot.From (the muzzle), shot.To (where it ended), shot.Direction, shot.Hit, shot.Part, shot.Weapon and shot.Is( name ).", "\tTracer( shot.From, shot.To );" );
		Event( events, "OnReload", "void OnReload() { }", "Runs when you start reloading.", "\tglow.Emit( 10 );" );
		Event( events, "OnWeaponChange", "void OnWeaponChange( string weapon ) { }", "Runs when you take another weapon in hand, with its name.", "\tglow.Off = weapon == \"\";" );
		Event( events, "OnHit", "void OnHit( string part ) { }", "Runs when your shot or swing hits something: part is the body part of a player hit (head, torso, arms, hands, legs, feet), \"\" for anything else.", "\tglow.Emit( part == \"head\" ? 40 : 10 );" );
		Event( events, "OnHurt", "void OnHurt( string part, float damage ) { }", "Runs when you are hurt, with the part hit (head, torso, arms, hands, legs, feet) and the damage.", "\tSkin.Part( part ).Color = Color.Red;\n\tSkin.Revert( 0.3 );" );
		Event( events, "OnKill", "void OnKill() { }", "Runs when you kill another player.", "\tglow.Emit( 60 );" );
		Event( events, "OnKey", "void OnKey( string key ) { }", "Runs when you press a letter or number key (menus closed), with the key in lower case: \"g\", \"5\".", "\tif ( key == \"g\" ) glow.Emit( 20 );" );
	}

	// ---- Weapons, one-off helpers, showing and the skin

	void Weapons()
	{
		var weapons = "Weapons and hits";
		Add( PicassoFxDoc.KindType, weapons, "Shot", "Shot", "void OnShoot( Shot shot ) { }", "A shot, as OnShoot gets it: From, To, Direction, Hit, Part, Weapon (its name, also Name) and Is( name ).",
			"var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.Hit ) sparks.EmitAt( shot.To, 12 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "From", "shot.From", "Where a shot started: the weapon's muzzle (the world).", "void OnShoot( Shot shot )\n{\n\tTracer( shot.From, shot.To );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "To", "shot.To", "Where a shot ended: what it hit, or as far as it went.", "var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tsparks.EmitAt( shot.To, 8 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Direction", "shot.Direction  Weapon.Direction", "The way a shot went, or the way the weapon aims (1 long).", "void OnShoot( Shot shot )\n{\n\tTracer( shot.From, shot.From + shot.Direction * 200 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Hit", "shot.Hit", "Whether the shot hit something.", "var sparks = Sprite();\nsparks.Amount = 0;\n\nvoid OnShoot( Shot shot )\n{\n\tif ( shot.Hit ) sparks.EmitAt( shot.To, 10 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Part", "shot.Part", "The body part a shot hit (head, torso, arms, hands, legs, feet), \"\" for anything else.", "void OnShoot( Shot shot )\n{\n\tif ( shot.Part == \"head\" ) Tracer( shot.From, shot.To, Color.Red, 3 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Weapon", "shot.Weapon", "The name of the weapon that fired a shot.", "void OnShoot( Shot shot )\n{\n\tif ( shot.Weapon != \"physgun\" ) Tracer( shot.From, shot.To );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Muzzle", "Weapon.Muzzle", "Where the held weapon's muzzle is now (the world).", "var glow = Sprite();\nglow.Amount = 0;\n\nvoid OnReload()\n{\n\tglow.EmitAt( Weapon.Muzzle, 6 );\n}" );
		Member( PicassoFxDoc.KindProperty, weapons, "Ammo", "Weapon.Ammo", "How many shots are left in the held weapon's clip (-1 when it has none).", "var glow = Sprite();\nglow.Joint = Joint.Weapon;\n\nvoid OnUpdate( float dt )\n{\n\tglow.Color = Weapon.Ammo == 0 ? Color.Red : Color.White;\n}" );
		Member( PicassoFxDoc.KindMethod, weapons, "Is", "Weapon.Is( \"physgun\" )  shot.Is( \"m4\" )", "Whether the weapon (or a shot's) is the one named: any case, part of the name will do.", "var glow = Sprite();\n\nvoid OnUpdate( float dt )\n{\n\tglow.Off = !Weapon.Is( \"crowbar\" );\n}" );
		Add( PicassoFxDoc.KindFunction, weapons, "Tracer", "Tracer", "Tracer( from, to[, color[, width]] )", "A streak of light flying from one point to another in a blink, then fading (8 at once at most): a bullet's path from shot.From to shot.To.",
			"void OnShoot( Shot shot )\n{\n\tTracer( shot.From, shot.To, Color.Parse( \"#fff2b0\" ), 1.5 );\n}" );
		Member( PicassoFxDoc.KindMethod, weapons, "EmitAt", "layer.EmitAt( place, count );", "Makes that many sprites at once at a place in the world (where a shot hit); a following layer makes them at its own place.",
			"var sparks = Sprite();\nsparks.Amount = 0;\nsparks.Gravity = 200;\n\nvoid OnShoot( Shot shot )\n{\n\tsparks.EmitAt( shot.To, 16 );\n}" );
		Add( PicassoFxDoc.KindFunction, weapons, "Joint.Of", "Of", "Joint.Of( part )", "The joint a body part is shown on (\"head\" → Joint.Head, \"hands\" → Joint.RightHand, \"feet\" → Joint.Ground, ...): to put a layer on the part OnHurt names.",
			"var flash = Sprite();\nflash.Amount = 0;\n\nvoid OnHurt( string part, float damage )\n{\n\tflash.Joint = Joint.Of( part );\n\tflash.Emit( 12 );\n}" );

		var showing = "Showing";
		Member( PicassoFxDoc.KindProperty, showing, "Hidden", "Effect.Hidden = true;", "Hides the whole effect: its lights, trails, drawn shapes and kept sprites go and its sprites stop flowing (bursts still show). Events can show it again.",
			"Effect.Hidden = true;\nvar glow = Sprite();\n\nvoid OnJump()\n{\n\tEffect.Show( 2 );\n}" );
		Member( PicassoFxDoc.KindMethod, showing, "Show", "Effect.Show( seconds );", "Shows the effect for that many seconds (none: until hidden).", "Effect.Hidden = true;\nvar glow = Sprite();\n\nvoid OnLand( float fallSpeed )\n{\n\tEffect.Show( 1.5 );\n}" );
		Member( PicassoFxDoc.KindMethod, showing, "Hide", "Effect.Hide();", "Hides the effect (as Effect.Hidden = true).", "var glow = Sprite();\n\nvoid OnCrouch()\n{\n\tEffect.Hide();\n}\n\nvoid OnUncrouch()\n{\n\tEffect.Show();\n}" );
		Member( PicassoFxDoc.KindMethod, showing, "PlayOnce", "Effect.PlayOnce();", "Plays the effect once: every sprite layer bursts and it shows as long as its sprites live.", "Effect.Hidden = true;\nvar pop = Sprite();\npop.Speed = 40;\n\nvoid OnJump()\n{\n\tEffect.PlayOnce();\n}" );
		Member( PicassoFxDoc.KindMethod, showing, "Toggle", "Effect.Toggle();", "Shows a hidden effect, hides a shown one: on until the next time.", "Effect.Hidden = true;\nvar glow = Sprite();\n\nvoid OnKey( string key )\n{\n\tif ( key == \"g\" ) Effect.Toggle();\n}" );

		var stickers = "Stickers";
		Add( PicassoFxDoc.KindType, stickers, "Stickers", "Stickers", "Stickers.Flash( 0.4 );  Stickers.Material( \"Gold\", 2 );", "Makes the stickers you wear react: flash, glow, a light round the border, another material or colour for a while, or an effect lapping the border. The last number picks one sticker (1 is the bottom one; 0 or none: every sticker).",
			"void OnShoot( Shot shot )\n{\n\tStickers.Flash( 0.3 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Flash", "Flash", "Stickers.Flash( seconds [, sticker] )", "Flashes the stickers' finish (holo, foil and glitter light up most), fading over that many seconds.", "void OnShoot( Shot shot )\n{\n\tStickers.Flash( 0.3 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Glow", "Glow", "Stickers.Glow( seconds [, sticker] )", "Lights the stickers' print up from inside for that many seconds.", "void OnKill()\n{\n\tStickers.Glow( 2 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Run", "Run", "Stickers.Run( seconds [, sticker] )", "Runs a bright light round the stickers' border for that many seconds.", "void OnReload()\n{\n\tStickers.Run( 1.5 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Material", "Material", "Stickers.Material( name, seconds [, sticker] )", "Turns the stickers into another material for a while: Paper, Glossy, Holo, Glitter, GlitterHolo, Foil, Gold or Lenticular.", "void OnKey( string key )\n{\n\tif ( key == \"g\" ) Stickers.Material( \"Gold\", 3 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Colour", "Colour", "Stickers.Colour( colour, seconds [, sticker] )", "Tints the stickers a colour for a while.", "void OnHurt( string part, float damage )\n{\n\tStickers.Colour( Color.Red, 0.5 );\n}" );
		Add( PicassoFxDoc.KindFunction, stickers, "Stickers.Border", "Border", "Stickers.Border( effect, seconds [, sticker] )", "Plays one of your effects lapping the stickers' border for that many seconds.", "void OnHit( string part )\n{\n\tStickers.Border( \"Sparks\", 1 );\n}" );

		var skin = "Skin";
		Add( PicassoFxDoc.KindType, skin, "Skin", "Skin", "Skin.Part( \"head\" ).Color = Color.Blue;  Skin.Revert( 2 );", "Changes your skin while the effect is worn: a part's Color and Finish. Body parts: head, torso, arms, hands, legs, feet (a cosmetic's or the weapon's parts once item skins take them). Skin.Color, Skin.Finish and the other weapon skin fields (Metalness, Roughness, Glow, Pattern, PatternColor, PatternScale, PatternScroll, Motion, Speed, Bands, Palette) change the whole held weapon; Part( name ) one of its parts, which can also be Hidden. Changes stay until Skin.Revert.",
			"void OnJump()\n{\n\tSkin.Part( \"head\" ).Color = Color.Blue;\n\tSkin.Revert( 2 );\n}" );
		Add( PicassoFxDoc.KindFunction, skin, "Skin.Part", "Part", "Skin.Part( name )", "A part of your skin to change: set its .Color (a colour's hue and strength tint the part) or its .Finish (\"Gold\", \"Silver\", \"Chrome\", \"Copper\", \"Bronze\", \"Gloss\", \"Clay\", \"Matte black\"; \"\" for its own). 8 parts an effect.",
			"void OnKill()\n{\n\tSkin.Part( \"hands\" ).Finish = \"Gold\";\n}" );
		Add( PicassoFxDoc.KindFunction, skin, "Skin.Revert", "Revert", "Skin.Revert( [seconds] )", "Takes the effect's skin changes off after that many seconds (none: now). Without it, changes stay while the effect is worn.",
			"void OnHurt( string part, float damage )\n{\n\tSkin.Part( part ).Color = Color.Red;\n\tSkin.Revert( 0.25 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Finish", "Skin.Part( \"torso\" ).Finish = \"Chrome\";", "A skin part's finish by name; \"\" gives the part its own back.", "void OnRespawn()\n{\n\tSkin.Part( \"torso\" ).Finish = \"Chrome\";\n\tSkin.Revert( 3 );\n}" );
		Add( PicassoFxDoc.KindFunction, skin, "Part", "Part", "Part( name )", "A part of the held weapon to change the look of, by the part's name (\"Front\", \"Magazine\"): every field a weapon skin has. Skin.Color and the other fields on Skin change the whole held weapon. In a weapon skin's script they run while the weapon is held.",
			"void OnShoot( Shot shot )\n{\n\tPart( \"Front\" ).Glow = 1;\n\tSkin.Revert( 0.15 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Metalness", "Skin.Metalness = 0.8;", "How metallic the held weapon (or a part) looks, 0 to 1, over its finish's own.", "void OnKill()\n{\n\tSkin.Metalness = 1;\n\tSkin.Revert( 2 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Roughness", "Skin.Roughness = 0.2;", "How rough the held weapon (or a part) looks, 0 (a mirror) to 1, over its finish's own.", "void OnKill()\n{\n\tSkin.Roughness = 0;\n\tSkin.Revert( 2 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Glow", "Part( \"Front\" ).Glow = 1;", "How much the held weapon (or a part) is lit from within, 0 to 1.", "void OnShoot( Shot shot )\n{\n\tPart( \"Front\" ).Glow = 1;\n\tSkin.Revert( 0.15 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "PatternColor", "Skin.PatternColor = Color.Parse( \"#19e6c8\" );", "The second colour of the held weapon's (or a part's) pattern.", "void OnJump()\n{\n\tSkin.Pattern = \"Carbon\";\n\tSkin.PatternColor = Color.Cyan;\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "PatternColour", "Skin.PatternColour = Color.Parse( \"#19e6c8\" );", "PatternColor, spelt the other way.", "void OnJump()\n{\n\tSkin.PatternColour = Color.Cyan;\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "PatternScale", "Skin.PatternScale = 2;", "How many times bigger the pattern's tiles are drawn, 0.25 to 8.", "void OnJump()\n{\n\tSkin.PatternScale = 2;\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "PatternScroll", "Skin.PatternScroll = 0.5;", "How fast the pattern scrolls, tiles a second, -4 to 4.", "void OnSprint()\n{\n\tSkin.PatternScroll = 2;\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Motion", "Skin.Motion = \"Rain\";", "A motion running colour along the held weapon (or a part): Rainbow, Rain, Pulse, Glow, Shimmer, Palette and more. Its Speed is 0.01 to 10, its Palette up to 8 colours (text like \"#2bffb0 #19e6c8\" or a list).", "void OnKill()\n{\n\tSkin.Motion = \"Rainbow\";\n\tSkin.Speed = 3;\n\tSkin.Revert( 2 );\n}" );
		Member( PicassoFxDoc.KindProperty, skin, "Bands", "Skin.Bands = 16;", "How many bands the motion runs in along the held weapon, 2 to 32.", "void OnKill()\n{\n\tSkin.Motion = \"Rain\";\n\tSkin.Bands = 16;\n}" );
	}

	void Event( string category, string name, string signature, string summary, string body )
	{
		var header = signature.Substring( 0, signature.Length - 4 );
		Add( PicassoFxDoc.KindEvent, category, name, name, signature, summary, "var glow = Sprite();\n\n" + header + "\n{\n" + body + "\n}" );
	}

	// ---- Helpers

	// "LeftHand" → "Left hand"
	static string Spaced( string name )
	{
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < name.Length; i++ )
		{
			var c = name[i];
			if ( i > 0 && c >= 'A' && c <= 'Z' )
			{
				text.Append( ' ' );
				text.Append( (char)(c + 32) );
			}
			else text.Append( c );
		}

		return text.ToString();
	}

	// Culture-free, two decimals at most
	static string Number( float value )
	{
		var hundredths = (int)Math.Round( value * 100.0 );
		var whole = hundredths / 100;
		var rest = hundredths % 100;
		if ( rest == 0 ) return whole.ToString();
		return whole + "." + (rest < 10 ? "0" + rest : rest.ToString().TrimEnd( '0' ));
	}
}
