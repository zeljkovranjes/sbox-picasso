/// <summary>
/// The known values a script's texts can take, for completion inside the quotes and for "did you mean" messages:
/// named sets of values (each with a one-line doc), tied to a library call's argument (<c>Decal( "|</c>,
/// <c>Weapon.Is( "|</c>) or to a member set or compared to a text (<c>layer.Model = "|</c>, <c>s.Surface == "|</c>).
/// Fixed sets are registered with the reference (<see cref="PicassoFxDocs"/>); sets the game knows only while it
/// runs (weapons, worn cosmetics, saved effects) are put in by the engine with <see cref="Put"/>. Keys are the
/// reference's: a function's full name (<c>Decal</c>, <c>Key.Held</c>) or a member's <c>.Name</c>.
/// </summary>
public sealed class PicassoFxValueSets
{
	Dictionary<string, List<string>> _values = new Dictionary<string, List<string>>();
	Dictionary<string, List<string>> _docs = new Dictionary<string, List<string>>();
	// "key#argument" or ".Member" to a set's name
	Dictionary<string, string> _uses = new Dictionary<string, string>();

	/// <summary>Puts set <paramref name="name"/>'s values (and a doc line each; null or short: none), replacing what it had.</summary>
	public void Put( string name, List<string> values, List<string> docs )
	{
		_values[name] = values ?? new List<string>();
		_docs[name] = docs ?? new List<string>();
	}

	/// <summary>Argument <paramref name="argument"/> (from 0) of call <paramref name="key"/> takes a value of set <paramref name="name"/>.</summary>
	public void ForCall( string key, int argument, string name ) => _uses[key + "#" + argument] = name;

	/// <summary>Member <paramref name="key"/> (<c>.Model</c>) is set to or compared with a value of set <paramref name="name"/>.</summary>
	public void ForMember( string key, string name ) => _uses[key] = name;

	/// <summary>The set used at argument <paramref name="argument"/> of call <paramref name="key"/> (-1: a member's), or null.</summary>
	public string SetFor( string key, int argument )
	{
		var use = argument < 0 ? key : key + "#" + argument;
		return _uses.ContainsKey( use ) ? _uses[use] : null;
	}

	public List<string> Values( string name ) => name is not null && _values.ContainsKey( name ) ? _values[name] : new List<string>();

	/// <summary>Value <paramref name="index"/>'s doc line in set <paramref name="name"/> ("" for none).</summary>
	public string DocOf( string name, int index )
	{
		if ( name is null || !_docs.ContainsKey( name ) ) return "";
		var docs = _docs[name];
		return index >= 0 && index < docs.Count ? docs[index] : "";
	}

	/// <summary>The value of set <paramref name="name"/> nearest <paramref name="value"/> (any case; a few letters off at most), or null.</summary>
	public string Nearest( string name, string value ) => NearestOf( Values( name ), value );

	/// <summary>The one of <paramref name="options"/> nearest <paramref name="value"/> by edits (any case, a third of its letters off at most), or null.</summary>
	public static string NearestOf( List<string> options, string value )
	{
		if ( options is null || value is null ) return null;
		var lower = value.Trim().ToLowerInvariant();
		if ( lower.Length == 0 || lower.Length > 64 ) return null;
		string best = null;
		var bestCost = Math.Max( 2, lower.Length / 3 ) + 1;
		foreach ( var option in options )
		{
			var candidate = option.ToLowerInvariant();
			if ( candidate.StartsWith( lower ) && lower.Length >= 2 ) return option;
			var cost = Distance( lower, candidate );
			if ( cost >= bestCost ) continue;
			bestCost = cost;
			best = option;
		}
		return best;
	}

	/// <summary>"Did you mean x?" for <paramref name="value"/> against set <paramref name="name"/>, or "".</summary>
	public string DidYouMean( string name, string value )
	{
		var near = Nearest( name, value );
		return near is null ? "" : $" Did you mean {near}?";
	}

	// Levenshtein over two short texts (64 characters at most)
	static int Distance( string a, string b )
	{
		if ( b.Length > 64 ) return 99;
		var previous = new int[b.Length + 1];
		var current = new int[b.Length + 1];
		for ( int j = 0; j <= b.Length; j++ ) previous[j] = j;
		for ( int i = 1; i <= a.Length; i++ )
		{
			current[0] = i;
			for ( int j = 1; j <= b.Length; j++ )
			{
				var cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min( Math.Min( current[j - 1] + 1, previous[j] + 1 ), previous[j - 1] + cost );
			}
			var swap = previous;
			previous = current;
			current = swap;
		}
		return previous[b.Length];
	}
}
