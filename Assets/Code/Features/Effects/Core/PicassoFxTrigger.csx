/// <summary>
/// When an effect plays, as the Effects page's "Plays" picker sets it without code: always, or on an event (jump, land,
/// death, respawn, crouch, sprint, shoot, reload, weapon change, hit, getting hit on any or one part, kill, a key),
/// once, for some seconds or until the next time, optionally changing a skin part's colour for a while or for good.
/// The code is the truth: <see cref="Write"/> puts the matching block at the end of the script (between a
/// <c>// Plays:</c> line and <c>// End of plays</c>), and <see cref="Read"/> reads it back only while the block is
/// still exactly what the picker would write (else the picker says the code decides).
/// </summary>
public sealed class PicassoFxTrigger
{
	public const string Start = "// Plays: ";
	public const string End = "// End of plays";

	public const string Always = "always";
	public const string Once = "once";
	public const string For = "for";
	public const string Toggle = "toggle";

	/// <summary>The events, in the picker's order: key, words, the event function's head.</summary>
	public List<string> Events { get; set; } = new List<string> { Always, "jump", "land", "death", "respawn", "crouch", "sprint", "shoot", "reload", "weapon", "hit", "hurt", "kill", "key", "moving", "sprinting" };
	public List<string> Words { get; set; } = new List<string> { "Always", "On jump", "On land", "On death", "On respawn", "On crouch", "On sprint", "On shoot", "On reload", "On weapon change", "On hit", "On getting hit", "On kill", "On key", "While moving", "While sprinting" };
	List<string> _heads = new List<string>
	{
		"", "void OnJump()", "void OnLand( float fallSpeed )", "void OnDeath()", "void OnRespawn()", "void OnCrouch()", "void OnSprint()",
		"void OnShoot( Shot shot )", "void OnReload()", "void OnWeaponChange( string weapon )", "void OnHit( string part )",
		"void OnHurt( string part, float damage )", "void OnKill()", "void OnKey( string key )", "void OnStartMoving()", "void OnSprint()",
	};
	// The "while" events' second function, which hides it again ("" for the others)
	List<string> _stops = new List<string>
	{
		"", "", "", "", "", "", "", "", "", "", "", "", "", "", "void OnStopMoving()", "void OnStopSprint()",
	};

	/// <summary>Whether <paramref name="trigger"/> shows the effect only while something lasts (moving, sprinting): no mode, seconds or skin change.</summary>
	public bool IsWhile( string trigger )
	{
		var index = Events.IndexOf( trigger );
		return index >= 0 && _stops[index] != "";
	}

	/// <summary>The body parts getting hit can be narrowed to, and skin changes take.</summary>
	public List<string> Parts { get; set; } = new List<string> { "head", "torso", "arms", "hands", "legs", "feet" };

	public string Event { get; set; } = Always;
	public string Mode { get; set; } = Once;
	public float Seconds { get; set; } = 2f;
	/// <summary>Getting hit: the part ("" any).</summary>
	public string HurtPart { get; set; } = "";
	/// <summary>On key: the key, a letter or number.</summary>
	public string Key { get; set; } = "g";
	/// <summary>The skin part changed ("" none), its colour ("#rrggbb") and whether for good.</summary>
	public string SkinPart { get; set; } = "";
	public string SkinColour { get; set; } = "#ff3030";
	public bool SkinForGood { get; set; }

	/// <summary>The event function <paramref name="trigger"/> writes ("OnJump"), "" for always.</summary>
	public string FunctionOf( string trigger )
	{
		var head = _heads[Math.Max( 0, Events.IndexOf( trigger ) )];
		if ( head == "" ) return "";
		var open = head.IndexOf( '(' );
		return head.Substring( 5, open - 5 );
	}

	/// <summary>The script without its Plays block.</summary>
	public static string Without( string source )
	{
		source = source ?? "";
		var start = BlockStart( source );
		if ( start < 0 ) return source;
		var end = source.IndexOf( End, start );
		var after = end < 0 ? source.Length : end + End.Length;
		var before = source.Substring( 0, start ).TrimEnd();
		var rest = source.Substring( after ).Trim();
		return rest == "" ? before + "\n" : before + "\n\n" + rest + "\n";
	}

	/// <summary>Whether the script answers this trigger's event outside the Plays block (so the picker can't add it).</summary>
	public bool AnsweredInCode( string source, string trigger )
	{
		var function = FunctionOf( trigger );
		if ( function == "" ) return false;
		var rest = Without( source );
		if ( rest.Contains( " " + function + "(" ) ) return true;
		var index = Events.IndexOf( trigger );
		var stop = _stops[index];
		if ( stop == "" ) return false;
		var open = stop.IndexOf( '(' );
		return rest.Contains( " " + stop.Substring( 5, open - 5 ) + "(" );
	}

	/// <summary><paramref name="source"/> with this trigger's block at its end (none for always), in place of any block it had.</summary>
	public string Write( string source )
	{
		var rest = Without( source ).TrimEnd();
		var block = Block();
		return block == "" ? rest + "\n" : rest + "\n\n" + block;
	}

	/// <summary>The block this trigger writes, "" for always.</summary>
	public string Block()
	{
		var index = Events.IndexOf( Event );
		if ( index <= 0 ) return "";

		var text = new System.Text.StringBuilder();
		text.Append( Start + Describe() + " (set on the Effects page, or change it here)\n" );
		text.Append( "Effect.Hidden = true;\n" );
		if ( _stops[index] != "" )
		{
			text.Append( _heads[index] + "\n{\n\tEffect.Show();\n}\n" );
			text.Append( _stops[index] + "\n{\n\tEffect.Hide();\n}\n" );
			text.Append( End + "\n" );
			return text.ToString();
		}
		text.Append( _heads[index] + "\n{\n" );
		if ( Event == "hurt" && HurtPart != "" ) text.Append( "\tif ( part != \"" + HurtPart + "\" ) return;\n" );
		if ( Event == "key" ) text.Append( "\tif ( key != \"" + Key + "\" ) return;\n" );
		if ( Mode == For ) text.Append( "\tEffect.Show( " + Number( Seconds ) + " );\n" );
		else if ( Mode == Toggle ) text.Append( "\tEffect.Toggle();\n" );
		else text.Append( "\tEffect.PlayOnce();\n" );
		if ( SkinPart != "" )
		{
			text.Append( "\tSkin.Part( \"" + SkinPart + "\" ).Color = Color.Parse( \"" + SkinColour + "\" );\n" );
			if ( !SkinForGood ) text.Append( "\tSkin.Revert( " + Number( Mode == For ? Seconds : 1f ) + " );\n" );
		}
		text.Append( "}\n" + End + "\n" );
		return text.ToString();
	}

	/// <summary>"on jump, for 2 seconds": the block's first line.</summary>
	public string Describe()
	{
		var index = Math.Max( 0, Events.IndexOf( Event ) );
		var words = Words[index].ToLowerInvariant();
		if ( Event == "hurt" && HurtPart != "" ) words += " (" + HurtPart + ")";
		if ( Event == "key" ) words += " " + Key;
		if ( IsWhile( Event ) ) return words;
		words += Mode == For ? ", for " + Number( Seconds ) + " seconds" : Mode == Toggle ? ", until the next time" : ", once";
		return words;
	}

	/// <summary>
	/// Reads the picker's state from <paramref name="source"/>: true with this set to it (always when the script has no
	/// block), false when the block isn't one the picker writes (the code decides).
	/// </summary>
	public bool Read( string source )
	{
		source = source ?? "";
		Event = Always;
		var start = BlockStart( source );
		if ( start < 0 ) return true;
		var end = source.IndexOf( End, start );
		if ( end < 0 ) return false;
		var block = source.Substring( start, end + End.Length - start ) + "\n";

		var lines = block.Split( '\n' );
		var found = -1;
		for ( int i = 1; i < _heads.Count; i++ )
		{
			if ( !block.Contains( "\n" + _heads[i] + "\n" ) ) continue;
			// "On sprint" and "while sprinting" share OnSprint: the second function tells them apart
			var stop = _stops[i];
			if ( stop != "" ? block.Contains( "\n" + stop + "\n" ) : found < 0 ) found = i;
		}
		if ( found < 0 ) return false;

		Event = Events[found];
		Mode = Once;
		HurtPart = "";
		SkinPart = "";
		SkinForGood = true;
		foreach ( var raw in lines )
		{
			var line = raw.Trim();
			if ( line.StartsWith( "if ( part != \"" ) ) HurtPart = Quoted( line );
			else if ( line.StartsWith( "if ( key != \"" ) ) Key = Quoted( line );
			else if ( line.StartsWith( "Effect.Show( " ) )
			{
				Mode = For;
				Seconds = ParseNumber( Between( line, "Effect.Show( ", " );" ) );
			}
			else if ( line == "Effect.Toggle();" ) Mode = Toggle;
			else if ( line.StartsWith( "Skin.Part( \"" ) )
			{
				SkinPart = Quoted( line );
				SkinColour = Between( line, "Color.Parse( \"", "\" );" );
			}
			else if ( line.StartsWith( "Skin.Revert( " ) ) SkinForGood = false;
		}

		// Only what the picker itself would write counts as the picker's
		return Block() == block;
	}

	static int BlockStart( string source )
	{
		if ( source.StartsWith( Start ) ) return 0;
		var at = source.IndexOf( "\n" + Start );
		return at < 0 ? -1 : at + 1;
	}

	static string Quoted( string line )
	{
		var open = line.IndexOf( '"' );
		var close = open < 0 ? -1 : line.IndexOf( '"', open + 1 );
		return close > open ? line.Substring( open + 1, close - open - 1 ) : "";
	}

	static string Between( string line, string before, string after )
	{
		var from = line.IndexOf( before );
		if ( from < 0 ) return "";
		from += before.Length;
		var to = line.IndexOf( after, from );
		return to < 0 ? "" : line.Substring( from, to - from );
	}

	// Seconds to tenths, culture-free: "2", "0.5"
	public static string Number( float value )
	{
		var tenths = (int)Math.Round( Math.Clamp( value, 0.1f, 60f ) * 10f );
		return tenths % 10 == 0 ? (tenths / 10).ToString() : (tenths / 10) + "." + (tenths % 10);
	}

	// "2" or "0.5" back to a number (the picker's own form only)
	static float ParseNumber( string text )
	{
		var tenths = 0;
		var seenPoint = false;
		var decimals = 0;
		foreach ( var c in text )
		{
			if ( c == '.' )
			{
				seenPoint = true;
				continue;
			}
			if ( c < '0' || c > '9' ) return 0f;
			if ( seenPoint && ++decimals > 1 ) return 0f;
			tenths = tenths * 10 + (c - '0');
		}

		return seenPoint ? tenths / 10f : tenths;
	}
}
