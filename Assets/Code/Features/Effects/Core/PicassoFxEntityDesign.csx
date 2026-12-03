/// <summary>
/// The text a thing's own-effect changes and rules travel and save as (Scenes keeps it opaque in its item's "ofx"):
/// after a <c>fx1</c> header, one line per changed effect, <c>group;colour;on;swap</c>, and one per rule,
/// <c>r;when;value;then;colour;colour2;a;b;text</c> (<see cref="PicassoFxThingRule"/>), texts escaped (<c>\\</c>,
/// <c>\n</c>, <c>\s</c> for a semicolon). "" is the thing as made. <see cref="Safe"/> is what the host and every reader
/// trust: at most <see cref="MostGroups"/> effects and <see cref="PicassoFxThingRules.MostRules"/> rules, colours as
/// #rrggbb, everything within <see cref="MostLength"/>. Engine-free.
/// </summary>
public sealed class PicassoFxEntityDesign
{
	public const string Header = "fx1";
	public const int MostGroups = 8;
	public const int MostLength = 8000;
	public const string RulePrefix = "r;";

	/// <summary>The edits in <paramref name="design"/> (empty for "" or anything unreadable), each group once, in order.</summary>
	public static List<PicassoFxEntityEdit> Read( string design )
	{
		var edits = new List<PicassoFxEntityEdit>();
		if ( string.IsNullOrEmpty( design ) || design.Length > MostLength ) return edits;
		var lines = design.Split( '\n' );
		if ( lines.Length < 2 || lines[0].Trim() != Header ) return edits;
		for ( int i = 1; i < lines.Length; i++ )
		{
			var line = lines[i].Trim( '\r' );
			if ( line == "" || line.StartsWith( RulePrefix ) ) continue;
			var parts = line.Split( ';' );
			if ( parts.Length != 4 ) return new List<PicassoFxEntityEdit>();
			var group = parts[0].Length == 1 ? parts[0][0] - '0' : -1;
			if ( group < 0 || group >= MostGroups ) return new List<PicassoFxEntityEdit>();
			var colour = CleanColour( parts[1] );
			if ( colour is null || (parts[2] != "0" && parts[2] != "1") ) return new List<PicassoFxEntityEdit>();
			var edit = new PicassoFxEntityEdit();
			edit.Group = group;
			edit.Colour = colour;
			edit.On = parts[2] == "1";
			edit.Swap = Unescape( parts[3] );
			if ( Find( edits, group ) is not null ) return new List<PicassoFxEntityEdit>();
			if ( !edit.AsMade ) edits.Add( edit );
		}
		Sort( edits );
		return edits;
	}

	/// <summary>The rules in <paramref name="design"/>, cleaned (<see cref="PicassoFxThingRules.Clean"/>), in order; empty for none or anything unreadable.</summary>
	public static List<PicassoFxThingRule> ReadRules( string design )
	{
		var rules = new List<PicassoFxThingRule>();
		if ( string.IsNullOrEmpty( design ) || design.Length > MostLength ) return rules;
		var lines = design.Split( '\n' );
		if ( lines.Length < 2 || lines[0].Trim() != Header ) return rules;
		for ( int i = 1; i < lines.Length; i++ )
		{
			var line = lines[i].Trim( '\r' );
			if ( !line.StartsWith( RulePrefix ) ) continue;
			var parts = line.Split( ';' );
			if ( parts.Length != 9 || rules.Count >= PicassoFxThingRules.MostRules ) return new List<PicassoFxThingRule>();
			var rule = new PicassoFxThingRule();
			rule.When = Whole( parts[1] );
			rule.Value = Decimal( parts[2] );
			rule.Then = Whole( parts[3] );
			rule.Colour = parts[4];
			rule.Colour2 = parts[5];
			rule.A = Decimal( parts[6] );
			rule.B = Decimal( parts[7] );
			rule.Text = Unescape( parts[8] );
			rules.Add( PicassoFxThingRules.Clean( rule ) );
		}
		return rules;
	}

	/// <summary>The text for <paramref name="edits"/> and <paramref name="rules"/> ("" when nothing changes), groups in order, then the rules.</summary>
	public static string Write( List<PicassoFxEntityEdit> edits, List<PicassoFxThingRule> rules )
	{
		var kept = new List<PicassoFxEntityEdit>();
		if ( edits is not null )
		{
			foreach ( var edit in edits )
			{
				if ( edit is null || edit.AsMade || edit.Group < 0 || edit.Group >= MostGroups || Find( kept, edit.Group ) is not null ) continue;
				kept.Add( edit );
			}
		}
		var ruleCount = rules is null ? 0 : Math.Min( rules.Count, PicassoFxThingRules.MostRules );
		if ( kept.Count == 0 && ruleCount == 0 ) return "";
		Sort( kept );
		var text = Header;
		foreach ( var edit in kept ) text = text + "\n" + edit.Group + ";" + (CleanColour( edit.Colour ) ?? "") + ";" + (edit.On ? "1" : "0") + ";" + Escape( edit.Swap ?? "" );
		for ( int i = 0; i < ruleCount; i++ )
		{
			var r = PicassoFxThingRules.Clean( rules[i] );
			text = text + "\n" + RulePrefix + r.When + ";" + PicassoFxThingRules.Number( r.Value ) + ";" + r.Then + ";" + r.Colour + ";" + r.Colour2 + ";"
				+ PicassoFxThingRules.Number( r.A ) + ";" + PicassoFxThingRules.Number( r.B ) + ";" + Escape( r.Text );
		}
		return text;
	}

	/// <summary><paramref name="design"/> read and written again (normalised), or "" when it is unreadable or past <see cref="MostLength"/>.</summary>
	public static string Safe( string design )
	{
		var written = Write( Read( design ), ReadRules( design ) );
		return written.Length > MostLength ? "" : written;
	}

	// A small whole number (a kind), -1 when it isn't one
	static int Whole( string text )
	{
		if ( text is null || text.Length == 0 || text.Length > 3 ) return -1;
		var n = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c < '0' || c > '9' ) return -1;
			n = n * 10 + (c - '0');
		}
		return n;
	}

	// A number as Number writes it (digits, a point, a minus), in any culture; 0 when it isn't one
	static float Decimal( string text )
	{
		if ( text is null || text.Length == 0 || text.Length > 16 ) return 0f;
		var negative = text[0] == '-';
		var whole = 0.0;
		var fraction = 0.0;
		var scale = 1.0;
		var after = false;
		for ( int i = negative ? 1 : 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c == '.' && !after )
			{
				after = true;
				continue;
			}
			if ( c < '0' || c > '9' ) return 0f;
			if ( after )
			{
				scale = scale / 10.0;
				fraction = fraction + (c - '0') * scale;
			}
			else whole = whole * 10.0 + (c - '0');
		}
		var v = (float)(whole + fraction);
		return negative ? -v : v;
	}

	/// <summary>The edit for <paramref name="group"/> in <paramref name="edits"/>, or null.</summary>
	public static PicassoFxEntityEdit Find( List<PicassoFxEntityEdit> edits, int group )
	{
		foreach ( var edit in edits )
		{
			if ( edit.Group == group ) return edit;
		}
		return null;
	}

	/// <summary>"#rrggbb" in small letters, "" for "", null when it isn't a colour.</summary>
	public static string CleanColour( string colour )
	{
		if ( colour is null ) return null;
		colour = colour.Trim().ToLowerInvariant();
		if ( colour == "" ) return "";
		if ( colour.Length != 7 || colour[0] != '#' ) return null;
		for ( int i = 1; i < 7; i++ )
		{
			var c = colour[i];
			if ( !(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f') ) return null;
		}
		return colour;
	}

	static string Escape( string text ) => text.Replace( "\r", "" ).Replace( "\\", "\\\\" ).Replace( "\n", "\\n" ).Replace( ";", "\\s" );

	// Pieces between escapes, so a long script isn't copied a character at a time
	static string Unescape( string text )
	{
		var result = "";
		var from = 0;
		while ( from < text.Length )
		{
			var at = text.IndexOf( '\\', from );
			if ( at < 0 || at == text.Length - 1 )
			{
				result = result + text.Substring( from );
				break;
			}
			var next = text[at + 1];
			result = result + text.Substring( from, at - from ) + (next == 'n' ? "\n" : next == 's' ? ";" : next.ToString());
			from = at + 2;
		}
		return result;
	}

	// Insertion sort by group (eight at most)
	static void Sort( List<PicassoFxEntityEdit> edits )
	{
		for ( int i = 1; i < edits.Count; i++ )
		{
			var edit = edits[i];
			var j = i - 1;
			while ( j >= 0 && edits[j].Group > edit.Group )
			{
				edits[j + 1] = edits[j];
				j--;
			}
			edits[j + 1] = edit;
		}
	}
}
