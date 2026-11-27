/// <summary>
/// Skin statements an effect lays over items for a while (an event's colour change): per item key, lines of skin code
/// appended after the item's own, so they win (<see cref="PicassoItemSkinSource"/> reads later statements over earlier
/// ones). The key <see cref="HeldKey"/> means whatever is held now. Set only when the effect changes it;
/// <see cref="Apply"/> keeps the joined code per item, so an unchanged frame allocates nothing.
/// </summary>
public sealed class PicassoItemSkinOverlay
{
	/// <summary>The key that means the item held now.</summary>
	public const string HeldKey = "@held";

	Dictionary<string, string> _lines = new Dictionary<string, string>();
	Dictionary<string, string> _base = new Dictionary<string, string>();
	Dictionary<string, bool> _wasHeld = new Dictionary<string, bool>();
	Dictionary<string, string> _joined = new Dictionary<string, string>();
	string _set = "";

	/// <summary>Whether any item has statements laid over it.</summary>
	public bool Any => _lines.Count > 0;

	/// <summary>
	/// Takes <paramref name="lines"/> ("key\tstatement" each; null or empty for none), replacing the earlier ones; true
	/// when they differ from what was set.
	/// </summary>
	public bool Set( List<string> lines )
	{
		var all = lines is null ? "" : string.Join( "\n", lines );
		if ( all == _set ) return false;
		_set = all;
		_lines.Clear();
		_base.Clear();
		_wasHeld.Clear();
		_joined.Clear();
		if ( lines is null ) return true;

		foreach ( var line in lines )
		{
			if ( string.IsNullOrEmpty( line ) ) continue;
			var tab = line.IndexOf( '\t' );
			if ( tab <= 0 ) continue;
			var key = line.Substring( 0, tab );
			var statement = line.Substring( tab + 1 );
			_lines[key] = _lines.ContainsKey( key ) ? _lines[key] + "\n" + statement : statement;
		}
		return true;
	}

	/// <summary>
	/// <paramref name="source"/> (the item's own code, "" for none) with the statements laid over <paramref name="key"/>,
	/// and over the held item when <paramref name="key"/> is <paramref name="held"/> (the key of what is held now).
	/// </summary>
	public string Apply( string key, string held, string source )
	{
		var own = source ?? "";
		if ( _lines.Count == 0 || string.IsNullOrEmpty( key ) ) return own;
		var isHeld = key == held && _lines.ContainsKey( HeldKey );
		var mine = _lines.ContainsKey( key );
		if ( !isHeld && !mine ) return own;
		if ( _base.ContainsKey( key ) && _base[key] == own && _wasHeld[key] == isHeld ) return _joined[key];

		var joined = own;
		if ( mine ) joined = joined == "" ? _lines[key] : joined + "\n" + _lines[key];
		if ( isHeld ) joined = joined == "" ? _lines[HeldKey] : joined + "\n" + _lines[HeldKey];
		_base[key] = own;
		_wasHeld[key] = isHeld;
		_joined[key] = joined;
		return joined;
	}
}
