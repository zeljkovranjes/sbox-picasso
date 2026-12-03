/// <summary>
/// The Effects workspace's no-code model of a script, read from and written into its code (the code is the truth, so
/// what the controls set saves, travels, publishes and shows in the Code tab as plain lines):
/// - layers made at the script's top (<c>var sparks = Sprite();</c>, <c>Light()</c>, <c>Trail()</c>,
///   <c>Draw( shape )</c>, <c>Beam()</c>, <c>Ghost()</c> / <c>Afterimage()</c>) and their plain top-level settings
///   (<c>sparks.Size = 2;</c>, <c>sparks.Color = Color.Parse( "#ffcc33" );</c>, <c>sparks.Joint = Joint.Head;</c>);
/// - the effect's own plain settings (<c>Effect.Joint = Joint.Chest;</c>, <c>Effect.Offset = …;</c>);
/// - when it plays, the Plays block (<see cref="PicassoFxTrigger"/>).
/// Everything else (functions, particle functions, shapes built point by point, sums, loops) is the code's own: it is
/// counted (<see cref="CodeNote"/>) and never touched. A setting the code decides (set twice at the top, from a sum or
/// a name) reads as not <see cref="PicassoEffectRecipeField.Plain"/> and the controls leave it alone; one the code
/// also changes while it plays reads as <see cref="PicassoEffectRecipeField.InCode"/>.
/// Writing (<see cref="Set"/>, <see cref="AddLayer"/>, <see cref="RemoveLayer"/>, <see cref="DuplicateLayer"/>,
/// <see cref="RenameLayer"/>, <see cref="SetShape"/>) changes only the lines concerned and keeps every other character.
/// Engine-free.
/// </summary>
public sealed class PicassoEffectRecipe
{
	public const string EffectOwner = "Effect";
	/// <summary>The most layers an effect may have (the language's cap).</summary>
	public const int MostLayers = 8;

	List<PicassoFxToken> _t = new List<PicassoFxToken>();
	// The Plays block's place in the text, -1 for none
	int _playsStart = -1;
	int _playsEnd = -1;

	/// <summary>The script read.</summary>
	public string Source { get; private set; } = "";

	/// <summary>The layers made at the top, in the order written.</summary>
	public List<PicassoEffectRecipeLayer> Layers { get; private set; } = new List<PicassoEffectRecipeLayer>();

	/// <summary>The effect's own plain settings (<c>Effect.X = …;</c>).</summary>
	public List<PicassoEffectRecipeField> EffectFields { get; private set; } = new List<PicassoEffectRecipeField>();

	/// <summary>When it plays, as the Plays block says (Always without one).</summary>
	public PicassoFxTrigger Trigger { get; private set; } = new PicassoFxTrigger();

	/// <summary>Whether the script has a Plays block changed by hand (the code decides when it plays).</summary>
	public bool TriggerInCode { get; private set; }

	/// <summary>Top-level statements the controls don't show (shapes built point by point, loops, sums …).</summary>
	public int CodeStatements { get; private set; }

	/// <summary>The functions and event functions outside the Plays block, by name.</summary>
	public List<string> CodeFunctions { get; private set; } = new List<string>();

	/// <summary>Reads <paramref name="source"/>.</summary>
	public static PicassoEffectRecipe Read( string source )
	{
		var recipe = new PicassoEffectRecipe();
		recipe.Parse( source ?? "" );
		return recipe;
	}

	/// <summary>The layer named <paramref name="name"/>, or null.</summary>
	public PicassoEffectRecipeLayer Layer( string name )
	{
		foreach ( var layer in Layers ) if ( layer.Name == name ) return layer;
		return null;
	}

	/// <summary>The plain setting <paramref name="field"/> of <paramref name="owner"/> (a layer or <see cref="EffectOwner"/>), or null when it isn't set at the top.</summary>
	public PicassoEffectRecipeField Field( string owner, string field )
	{
		if ( owner == EffectOwner )
		{
			foreach ( var f in EffectFields ) if ( f.Field == field ) return f;
			return null;
		}
		var layer = Layer( owner );
		return layer is null ? null : layer.Field( field );
	}

	/// <summary>Whether all of the script shows in the controls.</summary>
	public bool AllShown => CodeStatements == 0 && CodeFunctions.Count == 0 && !TriggerInCode;

	/// <summary>What of the script only the code shows, in words ("" when the controls show all of it).</summary>
	public string CodeNote()
	{
		if ( AllShown ) return "";
		var parts = new List<string>();
		if ( CodeStatements > 0 ) parts.Add( CodeStatements == 1 ? "1 line" : CodeStatements + " lines" );
		if ( CodeFunctions.Count == 1 ) parts.Add( CodeFunctions[0] );
		else if ( CodeFunctions.Count > 1 ) parts.Add( CodeFunctions.Count + " functions" );
		if ( TriggerInCode ) parts.Add( "when it plays" );
		var what = parts.Count == 1 ? parts[0] : string.Join( ", ", parts.GetRange( 0, parts.Count - 1 ) ) + " and " + parts[parts.Count - 1];
		return "Code only: " + what + ". Change " + (parts.Count == 1 && CodeStatements == 1 && CodeFunctions.Count == 0 ? "it" : "them") + " in Code.";
	}

	// ---- Reading

	void Parse( string source )
	{
		Source = source;
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( source );
		_t = lexer.Tokens;
		FindPlays();
		TriggerInCode = !Trigger.Read( source );
		if ( TriggerInCode ) Trigger = new PicassoFxTrigger();

		var count = _t.Count;
		if ( count > 0 && _t[count - 1].Kind == PicassoFxToken.End ) count--;
		var starts = new List<int>();
		var ends = new List<int>();
		var i = 0;
		while ( i < count )
		{
			var end = StatementEnd( i, count );
			starts.Add( i );
			ends.Add( end );
			i = end + 1;
		}

		// Declarations first, so a layer's settings are known wherever they are written
		for ( int s = 0; s < starts.Count; s++ )
		{
			if ( InPlays( starts[s] ) ) continue;
			ReadDeclaration( starts[s], ends[s] );
		}

		for ( int s = 0; s < starts.Count; s++ )
		{
			var a = starts[s];
			var b = ends[s];
			if ( InPlays( a ) || IsDeclaration( a, b ) ) continue;
			if ( ReadSetting( a, b ) ) continue;
			NoteCode( a, b );
		}
	}

	// The Plays block's span: its first comment line to the end of its last
	void FindPlays()
	{
		var text = Source;
		var start = text.StartsWith( PicassoFxTrigger.Start ) ? 0 : text.IndexOf( "\n" + PicassoFxTrigger.Start );
		if ( start < 0 ) return;
		if ( start > 0 ) start++;
		var end = text.IndexOf( PicassoFxTrigger.End, start );
		_playsStart = start;
		_playsEnd = end < 0 ? text.Length : end + PicassoFxTrigger.End.Length;
	}

	bool InPlays( int token ) => _playsStart >= 0 && _t[token].Offset >= _playsStart && _t[token].Offset < _playsEnd;

	// The last token of the statement starting at i: its ";" at the top, or the "}" closing a top-level block (a
	// function's body; an if's last branch)
	int StatementEnd( int i, int count )
	{
		var round = 0;
		var curly = 0;
		for ( int j = i; j < count; j++ )
		{
			var k = _t[j];
			if ( k.Kind != PicassoFxToken.Symbol ) continue;
			var v = k.Value;
			if ( v == "(" || v == "[" ) round++;
			else if ( v == ")" || v == "]" ) round = Math.Max( 0, round - 1 );
			else if ( v == "{" ) curly++;
			else if ( v == "}" )
			{
				curly = Math.Max( 0, curly - 1 );
				if ( curly > 0 || round > 0 ) continue;
				var next = j + 1 < count ? _t[j + 1] : null;
				if ( next is not null && (next.Is( ";" ) || next.Is( "else" ) || next.Is( "," ) || next.Is( ")" )) ) continue;
				return j;
			}
			else if ( v == ";" && round == 0 && curly == 0 ) return j;
		}
		return count - 1;
	}

	static bool IsLayerMaker( string name ) => name == "Sprite" || name == "Light" || name == "Trail" || name == "Draw" || name == "Beam" || name == "Ghost" || name == "Afterimage";

	// var name = Sprite(); / Layer name = Draw( shape );
	bool IsDeclaration( int a, int b )
	{
		if ( b - a < 6 ) return false;
		if ( !_t[a].Is( "var" ) && !_t[a].Is( "Layer" ) ) return false;
		if ( _t[a + 1].Kind != PicassoFxToken.Name || !_t[a + 2].Is( "=" ) || !IsLayerMaker( _t[a + 3].Value ) || !_t[a + 4].Is( "(" ) ) return false;
		if ( !_t[b].Is( ";" ) || !_t[b - 1].Is( ")" ) ) return false;
		var draw = _t[a + 3].Value == "Draw";
		return draw ? b - 1 > a + 5 && Balanced( a + 5, b - 2 ) : b - 1 == a + 5;
	}

	// Whether tokens from..to hold no bracket that closes outside them
	bool Balanced( int from, int to )
	{
		var depth = 0;
		for ( int j = from; j <= to; j++ )
		{
			if ( _t[j].Is( "(" ) ) depth++;
			else if ( _t[j].Is( ")" ) && --depth < 0 ) return false;
		}
		return depth == 0;
	}

	void ReadDeclaration( int a, int b )
	{
		if ( !IsDeclaration( a, b ) ) return;
		var name = _t[a + 1].Value;
		if ( Layer( name ) is not null ) return;
		var layer = new PicassoEffectRecipeLayer();
		layer.Name = name;
		var maker = _t[a + 3].Value;
		layer.Kind = maker == "Afterimage" ? "Ghost" : maker;
		layer.Start = _t[a].Offset;
		layer.End = _t[b].Offset + 1;
		if ( maker == "Draw" )
		{
			layer.ShapeStart = _t[a + 5].Offset;
			layer.ShapeEnd = _t[b - 1].Offset;
			layer.ShapeCode = Source.Substring( layer.ShapeStart, layer.ShapeEnd - layer.ShapeStart ).Trim();
		}
		Layers.Add( layer );
	}

	// owner.Field = value; at the top, owner a layer or Effect: true when it is one (plain or not)
	bool ReadSetting( int a, int b )
	{
		if ( b - a < 4 || !_t[b].Is( ";" ) ) return false;
		if ( _t[a].Kind != PicassoFxToken.Name || !_t[a + 1].Is( "." ) || _t[a + 2].Kind != PicassoFxToken.Name || !_t[a + 3].Is( "=" ) ) return false;
		var owner = _t[a].Value;
		var layer = owner == EffectOwner ? null : Layer( owner );
		if ( owner != EffectOwner && layer is null ) return false;

		var field = _t[a + 2].Value;
		var plain = IsLiteral( a + 4, b - 1 );
		var fields = layer is null ? EffectFields : layer.Fields;
		PicassoEffectRecipeField found = null;
		foreach ( var f in fields ) if ( f.Field == field ) found = f;
		if ( found is not null && found.Start >= 0 )
		{
			// Set twice at the top: the code decides, and the second line is the code's
			found.Plain = false;
			CodeStatements++;
			MarkUses( a + 4, b - 1 );
			return true;
		}

		// Named by code above it already (a function changes it while it plays): this is its start value
		var setting = found is not null ? found : new PicassoEffectRecipeField();
		setting.Owner = owner;
		setting.Field = field;
		setting.Start = _t[a].Offset;
		setting.End = _t[b].Offset + 1;
		setting.ValueStart = _t[a + 4].Offset;
		setting.ValueEnd = _t[b].Offset;
		setting.Code = Source.Substring( setting.ValueStart, setting.ValueEnd - setting.ValueStart ).Trim();
		setting.Plain = plain;
		if ( found is null ) fields.Add( setting );
		// Not plain (a sum, a name, a particle function): a line only the code shows, and what it reads is used by code
		if ( !plain )
		{
			CodeStatements++;
			MarkUses( a + 4, b - 1 );
		}
		return true;
	}

	// A statement the controls don't show: counted, and the layers and settings it names marked
	void NoteCode( int a, int b )
	{
		if ( IsFunction( a, b ) ) CodeFunctions.Add( _t[a + 1].Value );
		else CodeStatements++;
		MarkUses( a, b );
	}

	// void Name( … ) { … } / float Name( … ) => …;
	bool IsFunction( int a, int b )
	{
		return b - a >= 3 && _t[a].Kind == PicassoFxToken.Name && _t[a + 1].Kind == PicassoFxToken.Name && _t[a + 2].Is( "(" ) && !_t[a].Is( "var" ) && !_t[a].Is( "new" ) && !_t[a].Is( "return" );
	}

	void MarkUses( int a, int b )
	{
		for ( int j = a; j <= b; j++ )
		{
			var k = _t[j];
			if ( k.Kind != PicassoFxToken.Name || (j > 0 && _t[j - 1].Is( "." )) ) continue;
			var layer = Layer( k.Value );
			var owner = k.Value == EffectOwner;
			if ( layer is null && !owner ) continue;
			if ( layer is not null ) layer.UsedInCode = true;
			// owner.Field = … (or += …) inside: that field changes while it plays
			if ( j + 3 <= b && _t[j + 1].Is( "." ) && _t[j + 2].Kind == PicassoFxToken.Name && IsAssignment( _t[j + 3] ) )
			{
				var field = owner ? FieldIn( EffectFields, _t[j + 2].Value ) : layer.Field( _t[j + 2].Value );
				if ( field is not null ) field.InCode = true;
				else
				{
					var changed = new PicassoEffectRecipeField();
					changed.Owner = k.Value;
					changed.Field = _t[j + 2].Value;
					changed.Plain = true;
					changed.InCode = true;
					(owner ? EffectFields : layer.Fields).Add( changed );
				}
			}
		}
	}

	static bool IsAssignment( PicassoFxToken k )
	{
		if ( k.Kind != PicassoFxToken.Symbol ) return false;
		var v = k.Value;
		return v == "=" || v == "+=" || v == "-=" || v == "*=" || v == "/=" || v == "%=" || v == "++" || v == "--";
	}

	static PicassoEffectRecipeField FieldIn( List<PicassoEffectRecipeField> fields, string field )
	{
		foreach ( var f in fields ) if ( f.Field == field ) return f;
		return null;
	}

	// A value written out plainly, tokens a..b: a number (maybe negative), true/false, a text, a choice or stock
	// value (Joint.Head, Shapes.Heart, Color.Red, Vector3.Up), Color.Parse( "#…" ), [new] Color( n, n, n[, n] ),
	// [new] Vector3( n, n, n )
	bool IsLiteral( int a, int b )
	{
		if ( a > b ) return false;
		if ( a == b ) return _t[a].Kind == PicassoFxToken.Number || _t[a].Kind == PicassoFxToken.Text || _t[a].Is( "true" ) || _t[a].Is( "false" );
		if ( b == a + 1 ) return _t[a].Is( "-" ) && _t[b].Kind == PicassoFxToken.Number;
		if ( b == a + 2 ) return _t[a].Kind == PicassoFxToken.Name && _t[a + 1].Is( "." ) && _t[b].Kind == PicassoFxToken.Name && IsValueSpace( _t[a].Value );
		if ( _t[a].Is( "Color" ) && b == a + 5 && _t[a + 1].Is( "." ) && _t[a + 2].Is( "Parse" ) && _t[a + 3].Is( "(" ) && _t[a + 4].Kind == PicassoFxToken.Text && _t[b].Is( ")" ) ) return true;
		var at = _t[a].Is( "new" ) ? a + 1 : a;
		if ( !_t[at].Is( "Color" ) && !_t[at].Is( "Vector3" ) ) return false;
		if ( at + 1 > b || !_t[at + 1].Is( "(" ) || !_t[b].Is( ")" ) ) return false;
		var numbers = 0;
		var j = at + 2;
		while ( j < b )
		{
			if ( _t[j].Is( "-" ) ) j++;
			if ( j >= b || _t[j].Kind != PicassoFxToken.Number ) return false;
			numbers++;
			j++;
			if ( j < b )
			{
				if ( !_t[j].Is( "," ) ) return false;
				j++;
			}
		}
		return _t[at].Is( "Vector3" ) ? numbers == 3 : numbers == 3 || numbers == 4;
	}

	static bool IsValueSpace( string name )
	{
		return name == "Joint" || name == "ComesFrom" || name == "Facing" || name == "Picture" || name == "Shader" || name == "Rhythm"
			|| name == "ColorMode" || name == "Align" || name == "When" || name == "Blend" || name == "Color" || name == "Vector3" || name == "Shapes";
	}

	// ---- Writing

	/// <summary>
	/// <paramref name="source"/> with <paramref name="owner"/>'s <paramref name="field"/> set to <paramref name="code"/>
	/// (a value as code; null or "" takes the line out, back to how it comes): its line rewritten, or a new one put
	/// under the layer's last plain line (the effect's: under its last, else at the top). Unchanged when the code
	/// decides it (not <see cref="PicassoEffectRecipeField.Plain"/>) or the layer isn't made at the top.
	/// </summary>
	public static string Set( string source, string owner, string field, string code )
	{
		source = source ?? "";
		var recipe = Read( source );
		var layer = owner == EffectOwner ? null : recipe.Layer( owner );
		if ( owner != EffectOwner && layer is null ) return source;
		var found = recipe.Field( owner, field );
		var none = string.IsNullOrEmpty( code );
		if ( found is not null && found.Start >= 0 )
		{
			if ( !found.Plain ) return source;
			if ( none ) return CutLine( source, found.Start, found.End );
			return source.Substring( 0, found.ValueStart ) + code + source.Substring( found.ValueEnd );
		}

		if ( none ) return source;
		var line = owner + "." + field + " = " + code + ";";
		if ( layer is not null ) return InsertAfter( source, recipe.LastOf( layer ), line );
		var last = -1;
		foreach ( var f in recipe.EffectFields ) if ( f.Start >= 0 ) last = Math.Max( last, f.End );
		if ( last >= 0 ) return InsertAfter( source, last, line );
		var first = recipe.FirstStatement();
		if ( first < 0 ) return source.TrimEnd() + (source.Trim() == "" ? "" : "\n") + line + "\n";
		var lineStart = LineStart( source, first );
		return source.Substring( 0, lineStart ) + line + "\n" + source.Substring( lineStart );
	}

	/// <summary>A drawn layer's shape set to <paramref name="code"/> (<c>Shapes.Heart</c>); unchanged for other layers.</summary>
	public static string SetShape( string source, string layerName, string code )
	{
		source = source ?? "";
		var layer = Read( source ).Layer( layerName );
		if ( layer is null || layer.Kind != "Draw" || layer.ShapeStart < 0 || string.IsNullOrEmpty( code ) ) return source;
		return source.Substring( 0, layer.ShapeStart ) + " " + code + " " + source.Substring( layer.ShapeEnd );
	}

	/// <summary>
	/// <paramref name="source"/> with <paramref name="block"/> (a layer's declaration and its lines) put after the last
	/// layer's lines, else before the Plays block, else at the end, set off by a blank line.
	/// </summary>
	public static string AddLayer( string source, string block )
	{
		source = source ?? "";
		block = (block ?? "").Trim();
		if ( block == "" ) return source;
		var recipe = Read( source );
		var at = -1;
		foreach ( var layer in recipe.Layers ) at = Math.Max( at, recipe.LastOf( layer ) );
		if ( at < 0 && recipe._playsStart >= 0 )
		{
			var before = source.Substring( 0, recipe._playsStart ).TrimEnd();
			return (before == "" ? "" : before + "\n\n") + block + "\n\n" + source.Substring( recipe._playsStart );
		}
		if ( at < 0 )
		{
			var trimmed = source.TrimEnd();
			return (trimmed == "" ? "" : trimmed + "\n\n") + block + "\n";
		}
		var lineEnd = source.IndexOf( '\n', at );
		var cut = lineEnd < 0 ? source.Length : lineEnd;
		return source.Substring( 0, cut ) + "\n\n" + block + source.Substring( cut );
	}

	/// <summary>Why <paramref name="layerName"/> can't be taken out by the controls ("" when it can).</summary>
	public string WhyNotRemovable( string layerName )
	{
		var layer = Layer( layerName );
		if ( layer is null ) return "It is made in the code";
		if ( layer.UsedInCode ) return "Its code uses it: take it out in Code";
		foreach ( var f in layer.Fields ) if ( !f.Plain && f.Start >= 0 ) return "Its code uses it: take it out in Code";
		return "";
	}

	/// <summary><paramref name="source"/> without layer <paramref name="layerName"/>: its declaration and plain lines; unchanged when <see cref="WhyNotRemovable"/> says why not.</summary>
	public static string RemoveLayer( string source, string layerName )
	{
		source = source ?? "";
		var recipe = Read( source );
		if ( recipe.WhyNotRemovable( layerName ) != "" ) return source;
		var layer = recipe.Layer( layerName );
		var starts = new List<int> { layer.Start };
		var ends = new List<int> { layer.End };
		foreach ( var f in layer.Fields )
		{
			if ( f.Start < 0 ) continue;
			starts.Add( f.Start );
			ends.Add( f.End );
		}
		// From the last to the first, so earlier places stay right
		var text = source;
		var first = text.Length;
		while ( starts.Count > 0 )
		{
			var pick = 0;
			for ( int i = 1; i < starts.Count; i++ ) if ( starts[i] > starts[pick] ) pick = i;
			text = CutLine( text, starts[pick], ends[pick] );
			first = Math.Min( first, LineStart( source, starts[pick] ) );
			starts.RemoveAt( pick );
			ends.RemoveAt( pick );
		}
		// Where it was: one blank line at most between what is left, none at the very start, one line end at the end
		first = Math.Min( first, text.Length );
		var after = first;
		while ( after < text.Length && text[after] == '\n' ) after++;
		var before = first;
		while ( before > 0 && text[before - 1] == '\n' ) before--;
		var keep = before == 0 ? 0 : after >= text.Length ? 1 : Math.Min( after - before, 2 );
		return text.Substring( 0, before ) + (keep == 0 ? "" : keep == 1 ? "\n" : "\n\n") + text.Substring( after );
	}

	/// <summary><paramref name="source"/> with a copy of layer <paramref name="layerName"/> (its declaration and plain lines, under a free name) after it; unchanged when it isn't made at the top.</summary>
	public static string DuplicateLayer( string source, string layerName )
	{
		source = source ?? "";
		var recipe = Read( source );
		var layer = recipe.Layer( layerName );
		if ( layer is null ) return source;
		var name = FreeName( source, layerName );
		var block = new System.Text.StringBuilder();
		var maker = layer.Kind == "Draw" ? "Draw( " + layer.ShapeCode + " )" : layer.Kind + "()";
		block.Append( "var " + name + " = " + maker + ";" );
		foreach ( var f in layer.Fields )
		{
			if ( f.Start < 0 || !f.Plain ) continue;
			block.Append( "\n" + name + "." + f.Field + " = " + f.Code + ";" );
		}
		var at = recipe.LastOf( layer );
		var lineEnd = source.IndexOf( '\n', at );
		var cut = lineEnd < 0 ? source.Length : lineEnd;
		return source.Substring( 0, cut ) + "\n\n" + block.ToString() + source.Substring( cut );
	}

	/// <summary>
	/// <paramref name="source"/> with layer <paramref name="layerName"/> called <paramref name="name"/> everywhere it is
	/// named (code included); unchanged when the new name isn't a free script name.
	/// </summary>
	public static string RenameLayer( string source, string layerName, string name )
	{
		source = source ?? "";
		var recipe = Read( source );
		if ( recipe.Layer( layerName ) is null || !IsName( name ) || name == layerName ) return source;
		foreach ( var k in recipe._t ) if ( k.Kind == PicassoFxToken.Name && k.Value == name ) return source;
		var text = source;
		for ( int j = recipe._t.Count - 1; j >= 0; j-- )
		{
			var k = recipe._t[j];
			if ( k.Kind != PicassoFxToken.Name || k.Value != layerName || (j > 0 && recipe._t[j - 1].Is( "." )) ) continue;
			text = text.Substring( 0, k.Offset ) + name + text.Substring( k.Offset + k.Length );
		}
		return text;
	}

	/// <summary><paramref name="wanted"/> (made a script name), or with a number after it when the script names it already.</summary>
	public static string FreeName( string source, string wanted )
	{
		var recipe = Read( source ?? "" );
		var name = Clean( wanted );
		var used = new HashSet<string>();
		foreach ( var k in recipe._t ) if ( k.Kind == PicassoFxToken.Name ) used.Add( k.Value );
		if ( !used.Contains( name ) ) return name;
		var stem = name;
		while ( stem.Length > 1 && char.IsDigit( stem[stem.Length - 1] ) ) stem = stem.Substring( 0, stem.Length - 1 );
		for ( int n = 2; n < 1000; n++ )
		{
			var tried = stem + n;
			if ( !used.Contains( tried ) ) return tried;
		}
		return stem + "X";
	}

	/// <summary>Words a script name reads as on the page: "haloRing" "Halo ring", "sparks2" "Sparks 2".</summary>
	public static string Words( string name )
	{
		name = name ?? "";
		var text = new System.Text.StringBuilder();
		for ( int i = 0; i < name.Length; i++ )
		{
			var c = name[i];
			if ( c == '_' )
			{
				text.Append( ' ' );
				continue;
			}
			var before = i > 0 ? name[i - 1] : ' ';
			if ( i > 0 && ((char.IsUpper( c ) && !char.IsUpper( before )) || (char.IsDigit( c ) && !char.IsDigit( before ))) ) text.Append( ' ' );
			text.Append( i == 0 ? char.ToUpperInvariant( c ) : char.IsUpper( c ) && i + 1 < name.Length && !char.IsUpper( name[i + 1] ) ? char.ToLowerInvariant( c ) : c );
		}
		return text.ToString().Replace( "  ", " " ).Trim();
	}

	/// <summary>Typed words as a script name: letters and digits joined in camel case, a letter first ("halo ring" "haloRing").</summary>
	public static string Clean( string words )
	{
		var text = new System.Text.StringBuilder();
		var up = false;
		foreach ( var c in words ?? "" )
		{
			if ( !char.IsLetterOrDigit( c ) || c > 'z' )
			{
				up = text.Length > 0;
				continue;
			}
			if ( text.Length == 0 && char.IsDigit( c ) ) text.Append( "layer" );
			text.Append( text.Length == 0 ? char.ToLowerInvariant( c ) : up ? char.ToUpperInvariant( c ) : c );
			up = false;
		}
		var name = text.ToString();
		if ( name.Length > 24 ) name = name.Substring( 0, 24 );
		return name == "" || IsReserved( name ) ? "layer" : name;
	}

	/// <summary>Whether <paramref name="name"/> is a plain script name a layer could have.</summary>
	public static bool IsName( string name )
	{
		if ( string.IsNullOrEmpty( name ) || name.Length > 24 || !char.IsLetter( name[0] ) || IsReserved( name ) ) return false;
		foreach ( var c in name ) if ( !(char.IsLetterOrDigit( c ) || c == '_') || c > 'z' ) return false;
		return true;
	}

	static bool IsReserved( string name )
	{
		foreach ( var word in new string[] { "var", "new", "if", "else", "for", "foreach", "in", "while", "break", "continue", "return", "true", "false", "void", "float", "double", "int", "bool", "string", "object", "Layer", "List", "Shape", "Particle", "local", "function", "end", "then", "elseif", "do", "and", "or", "not", "nil", "t", "time", "dt", "speed", "velocity", "grounded", "crouching", "moving", "sprinting", "health", "alive" } )
			if ( word == name ) return true;
		// Library names (Sprite, Color, Joint, Effect …) start with a capital; a layer's name starts small
		return char.IsUpper( name[0] );
	}

	// Where the layer's last plain top-level line (or its declaration) ends
	int LastOf( PicassoEffectRecipeLayer layer )
	{
		var last = layer.End;
		foreach ( var f in layer.Fields ) if ( f.Start >= 0 ) last = Math.Max( last, f.End );
		return last;
	}

	// The first statement's place outside the Plays block, -1 for none
	int FirstStatement()
	{
		for ( int j = 0; j < _t.Count; j++ )
		{
			if ( _t[j].Kind == PicassoFxToken.End ) return -1;
			if ( !InPlays( j ) ) return _t[j].Offset;
		}
		return -1;
	}

	static int LineStart( string text, int at )
	{
		if ( at <= 0 ) return 0;
		return text.LastIndexOf( '\n', Math.Min( at, text.Length ) - 1 ) + 1;
	}

	// A new line after the statement ending at end, indented as that statement's line
	static string InsertAfter( string source, int end, string line )
	{
		var start = LineStart( source, Math.Max( end - 1, 0 ) );
		var indent = "";
		while ( start + indent.Length < source.Length && (source[start + indent.Length] == '\t' || source[start + indent.Length] == ' ') ) indent += source[start + indent.Length];
		return source.Substring( 0, end ) + "\n" + indent + line + source.Substring( end );
	}

	// Takes out from..to, with its whole line when nothing else stands on it
	static string CutLine( string source, int from, int to )
	{
		var lineStart = LineStart( source, from );
		var lineEnd = source.IndexOf( '\n', to );
		var before = source.Substring( lineStart, from - lineStart );
		var after = lineEnd < 0 ? source.Substring( to ) : source.Substring( to, lineEnd - to );
		if ( before.Trim() == "" && after.Trim() == "" )
		{
			from = lineStart;
			to = lineEnd < 0 ? source.Length : lineEnd + 1;
			if ( lineEnd < 0 && from > 0 ) from--;
		}
		return source.Substring( 0, from ) + source.Substring( to );
	}

	// ---- Values as code, and back

	/// <summary>A number as the script writes it, culture-free, to thousandths: "2", "0.5", "-12.25".</summary>
	public static string Number( float value )
	{
		if ( !float.IsFinite( value ) ) value = 0f;
		var negative = value < 0f;
		var thousandths = (long)Math.Round( Math.Abs( (double)value ) * 1000.0 );
		var whole = thousandths / 1000;
		var part = (int)(thousandths % 1000);
		var text = whole.ToString();
		if ( part > 0 )
		{
			var digits = part.ToString();
			while ( digits.Length < 3 ) digits = "0" + digits;
			text += "." + digits.TrimEnd( '0' );
		}
		return negative && thousandths > 0 ? "-" + text : text;
	}

	/// <summary>The number <paramref name="code"/> writes ("2.5", "-3"), NaN for anything else.</summary>
	public static float NumberOf( string code )
	{
		var t = Tokens( code );
		if ( t.Count == 1 && t[0].Kind == PicassoFxToken.Number ) return (float)t[0].Amount;
		if ( t.Count == 2 && t[0].Is( "-" ) && t[1].Kind == PicassoFxToken.Number ) return -(float)t[1].Amount;
		return float.NaN;
	}

	/// <summary>true/false as code.</summary>
	public static string Bool( bool value ) => value ? "true" : "false";

	/// <summary>The flag <paramref name="code"/> writes: 1 true, 0 false, -1 neither.</summary>
	public static int BoolOf( string code )
	{
		var c = (code ?? "").Trim();
		return c == "true" ? 1 : c == "false" ? 0 : -1;
	}

	/// <summary>A colour ("#rrggbb" or "#rrggbbaa") as code: <c>Color.Parse( "#rrggbb" )</c>.</summary>
	public static string Colour( string hex ) => "Color.Parse( \"" + (hex ?? "#ffffff").ToLowerInvariant() + "\" )";

	/// <summary>
	/// The colour <paramref name="code"/> writes as "#rrggbb" ("#rrggbbaa" when not opaque): <c>Color.Parse( "…" )</c>,
	/// a named colour, or <c>Color( r, g, b[, a] )</c>; "" for anything else.
	/// </summary>
	public static string HexOf( string code )
	{
		var t = Tokens( code );
		if ( t.Count == 6 && t[0].Is( "Color" ) && t[1].Is( "." ) && t[2].Is( "Parse" ) && t[4].Kind == PicassoFxToken.Text ) return CleanHex( t[4].Value );
		if ( t.Count == 3 && t[0].Is( "Color" ) && t[1].Is( "." ) ) return Named( t[2].Value );
		var numbers = NumbersIn( t, "Color" );
		if ( numbers is null || (numbers.Count != 3 && numbers.Count != 4) ) return "";
		return HexFrom( numbers[0], numbers[1], numbers[2], numbers.Count == 4 ? numbers[3] : 1f );
	}

	/// <summary>A place or turn (x, y, z) as code: <c>new Vector3( x, y, z )</c>.</summary>
	public static string Vector( float x, float y, float z ) => "new Vector3( " + Number( x ) + ", " + Number( y ) + ", " + Number( z ) + " )";

	/// <summary>The three numbers <paramref name="code"/> writes (<c>[new] Vector3( x, y, z )</c>, <c>Vector3.Zero</c> …), null for anything else.</summary>
	public static List<float> VectorOf( string code )
	{
		var t = Tokens( code );
		if ( t.Count == 3 && t[0].Is( "Vector3" ) && t[1].Is( "." ) )
		{
			var name = t[2].Value;
			if ( name == "Zero" ) return new List<float> { 0f, 0f, 0f };
			if ( name == "One" ) return new List<float> { 1f, 1f, 1f };
			if ( name == "Forward" ) return new List<float> { 1f, 0f, 0f };
			if ( name == "Backward" ) return new List<float> { -1f, 0f, 0f };
			if ( name == "Left" ) return new List<float> { 0f, 1f, 0f };
			if ( name == "Right" ) return new List<float> { 0f, -1f, 0f };
			if ( name == "Up" ) return new List<float> { 0f, 0f, 1f };
			if ( name == "Down" ) return new List<float> { 0f, 0f, -1f };
			return null;
		}
		var numbers = NumbersIn( t, "Vector3" );
		return numbers is not null && numbers.Count == 3 ? numbers : null;
	}

	/// <summary>A choice as code: <c>Joint.Head</c>.</summary>
	public static string Choice( string space, string name ) => space + "." + name;

	/// <summary>The choice <paramref name="code"/> names in <paramref name="space"/> ("Head" for <c>Joint.Head</c>), "" for anything else.</summary>
	public static string ChoiceOf( string code, string space )
	{
		var t = Tokens( code );
		if ( t.Count == 3 && t[0].Is( space ) && t[1].Is( "." ) && t[2].Kind == PicassoFxToken.Name ) return t[2].Value;
		return "";
	}

	/// <summary>A text as code, in quotes with its quotes and backslashes escaped.</summary>
	public static string Text( string text ) => "\"" + (text ?? "").Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ).Replace( "\n", "\\n" ) + "\"";

	/// <summary>The text <paramref name="code"/> writes in quotes, null for anything else.</summary>
	public static string TextOf( string code )
	{
		var t = Tokens( code );
		return t.Count == 1 && t[0].Kind == PicassoFxToken.Text ? t[0].Value : null;
	}

	// The tokens of a value (no End)
	static List<PicassoFxToken> Tokens( string code )
	{
		var lexer = new PicassoFxLexer();
		lexer.Tolerant = true;
		lexer.Read( code ?? "" );
		var t = lexer.Tokens;
		if ( t.Count > 0 && t[t.Count - 1].Kind == PicassoFxToken.End ) t.RemoveAt( t.Count - 1 );
		return t;
	}

	// The numbers of [new] Maker( n, -n, … ), null when it isn't that
	static List<float> NumbersIn( List<PicassoFxToken> t, string maker )
	{
		var at = t.Count > 0 && t[0].Is( "new" ) ? 1 : 0;
		if ( t.Count < at + 3 || !t[at].Is( maker ) || !t[at + 1].Is( "(" ) || !t[t.Count - 1].Is( ")" ) ) return null;
		var numbers = new List<float>();
		var j = at + 2;
		var last = t.Count - 1;
		while ( j < last )
		{
			var sign = 1f;
			if ( t[j].Is( "-" ) )
			{
				sign = -1f;
				j++;
			}
			if ( j >= last || t[j].Kind != PicassoFxToken.Number ) return null;
			numbers.Add( sign * (float)t[j].Amount );
			j++;
			if ( j < last )
			{
				if ( !t[j].Is( "," ) ) return null;
				j++;
			}
		}
		return numbers;
	}

	// "#rgb" / "#rrggbb" / "#rrggbbaa" as "#rrggbb" (or "#rrggbbaa" when not opaque); "" when it isn't one
	static string CleanHex( string text )
	{
		var h = (text ?? "").Trim().ToLowerInvariant();
		if ( h.StartsWith( "#" ) ) h = h.Substring( 1 );
		foreach ( var c in h ) if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')) ) return "";
		if ( h.Length == 3 ) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
		if ( h.Length == 8 && h.EndsWith( "ff" ) ) h = h.Substring( 0, 6 );
		return h.Length == 6 || h.Length == 8 ? "#" + h : "";
	}

	static string Named( string name )
	{
		if ( name == "White" ) return "#ffffff";
		if ( name == "Black" ) return "#000000";
		if ( name == "Red" ) return "#ff0000";
		if ( name == "Green" ) return "#00ff00";
		if ( name == "Blue" ) return "#0000ff";
		if ( name == "Yellow" ) return "#ffff00";
		if ( name == "Cyan" ) return "#00ffff";
		if ( name == "Magenta" ) return "#ff00ff";
		if ( name == "Orange" ) return "#ff8000";
		if ( name == "Gray" ) return "#808080";
		if ( name == "Transparent" ) return "#ffffff00";
		return "";
	}

	static string HexFrom( float r, float g, float b, float a )
	{
		var hex = "#" + Byte( r ) + Byte( g ) + Byte( b );
		return a < 0.999f ? hex + Byte( a ) : hex;
	}

	static string Byte( float v )
	{
		var n = (int)Math.Round( Math.Clamp( v, 0f, 1f ) * 255f );
		var digits = "0123456789abcdef";
		return "" + digits[n / 16] + digits[n % 16];
	}
}
