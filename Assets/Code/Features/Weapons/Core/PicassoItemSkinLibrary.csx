/// <summary>
/// Your item skins and your own finishes, shared by every character: what <c>picasso/weapons.json</c> holds. Items are
/// keyed by model path (a weapon's world model, a cosmetic's model). Nothing is ever kept twice: an imported skin whose
/// code has the fingerprint of one the item already has (or a finish matching one of yours) is that one.
/// </summary>
public sealed class PicassoItemSkinLibrary
{
	public const int MaxItems = 200;
	public const int MaxSkinsPerItem = 32;
	public const int MaxFinishes = 64;
	public const int MaxName = 32;

	public List<PicassoItemSkinSet> Items { get; set; } = new List<PicassoItemSkinSet>();
	public List<PicassoItemFinish> Finishes { get; set; } = new List<PicassoItemFinish>();

	/// <summary>The skins of <paramref name="item"/>, or null when it has none yet.</summary>
	public PicassoItemSkinSet Find( string item )
	{
		foreach ( var set in Items )
			if ( set.Item == item ) return set;
		return null;
	}

	/// <summary>The skins of <paramref name="item"/>, made when it has none; null when the library is full.</summary>
	public PicassoItemSkinSet Ensure( string item )
	{
		var set = Find( item );
		if ( set is not null || Items.Count >= MaxItems || string.IsNullOrEmpty( item ) ) return set;

		set = new PicassoItemSkinSet();
		set.Item = item;
		Items.Add( set );
		return set;
	}

	/// <summary>Skin <paramref name="index"/> of <paramref name="item"/>, or null.</summary>
	public PicassoItemSkin Skin( string item, int index )
	{
		var set = Find( item );
		return set is null || index < 0 || index >= set.Skins.Count ? null : set.Skins[index];
	}

	/// <summary>Adds a skin; its index, or -1 when the item (or the library) is full.</summary>
	public int AddSkin( string item, string name, string source )
	{
		var set = Ensure( item );
		if ( set is null || set.Skins.Count >= MaxSkinsPerItem ) return -1;

		var skin = new PicassoItemSkin();
		skin.Name = CleanName( name );
		skin.Source = source ?? "";
		set.Skins.Add( skin );
		return set.Skins.Count - 1;
	}

	/// <summary>The index of <paramref name="item"/>'s skin whose code has <paramref name="source"/>'s fingerprint (<see cref="PicassoFingerprint"/>), or -1.</summary>
	public int SameSkin( string item, string source )
	{
		var set = Find( item );
		if ( set is null ) return -1;
		var fingerprint = PicassoFingerprint.Of( source );
		for ( int i = 0; i < set.Skins.Count; i++ )
			if ( PicassoFingerprint.Of( set.Skins[i].Source ) == fingerprint ) return i;
		return -1;
	}

	/// <summary>Removes a skin; the one in use stays in use (or none, when it was this one). An item left with no skins
	/// and no name (a cosmetic's: weapons keep theirs) is dropped, so trying skins on items leaves nothing behind.</summary>
	public void RemoveSkin( string item, int index )
	{
		var set = Find( item );
		if ( set is null || index < 0 || index >= set.Skins.Count ) return;

		set.Skins.RemoveAt( index );
		if ( set.Active == index ) set.Active = -1;
		else if ( set.Active > index ) set.Active--;
		if ( set.Skins.Count == 0 && string.IsNullOrEmpty( set.Name ) ) Items.Remove( set );
	}

	/// <summary>The index of your finish called <paramref name="name"/>, or -1.</summary>
	public int FindFinish( string name )
	{
		for ( int i = 0; i < Finishes.Count; i++ )
			if ( Finishes[i].Name == name ) return i;
		return -1;
	}

	/// <summary>The index of your finish whose code has <paramref name="source"/>'s fingerprint, or -1.</summary>
	public int SameFinish( string source )
	{
		var fingerprint = PicassoFingerprint.Of( source );
		for ( int i = 0; i < Finishes.Count; i++ )
			if ( PicassoFingerprint.Of( Finishes[i].Source ) == fingerprint ) return i;
		return -1;
	}

	/// <summary>
	/// <paramref name="name"/> cleaned and made unique among your finishes and <paramref name="reserved"/> (the stock
	/// ones), "Lava" becoming "Lava 2"; <paramref name="except"/> (an index of yours, or -1) may keep its own.
	/// </summary>
	public string UniqueFinishName( string name, List<string> reserved, int except )
	{
		var clean = CleanName( name );
		var unique = clean;
		var n = 2;
		while ( Taken( unique, reserved, except ) )
		{
			var suffix = " " + n;
			var stem = clean.Length + suffix.Length > MaxName ? clean.Substring( 0, MaxName - suffix.Length ) : clean;
			unique = stem + suffix;
			n++;
		}
		return unique;
	}

	bool Taken( string name, List<string> reserved, int except )
	{
		foreach ( var stock in reserved )
			if ( string.Equals( stock, name, System.StringComparison.OrdinalIgnoreCase ) ) return true;
		for ( int i = 0; i < Finishes.Count; i++ )
			if ( i != except && string.Equals( Finishes[i].Name, name, System.StringComparison.OrdinalIgnoreCase ) ) return true;
		return false;
	}

	/// <summary>Drops what can't be right after loading a file written by hand or by an older version.</summary>
	public void Tidy()
	{
		for ( int i = Items.Count - 1; i >= 0; i-- )
		{
			var set = Items[i];
			if ( set is null || string.IsNullOrEmpty( set.Item ) )
			{
				Items.RemoveAt( i );
				continue;
			}
			if ( set.Skins is null ) set.Skins = new List<PicassoItemSkin>();
			for ( int s = set.Skins.Count - 1; s >= 0; s-- )
				if ( set.Skins[s] is null ) set.Skins.RemoveAt( s );
			if ( set.Active < -1 || set.Active >= set.Skins.Count ) set.Active = -1;
		}
		for ( int i = Finishes.Count - 1; i >= 0; i-- )
			if ( Finishes[i] is null || string.IsNullOrEmpty( Finishes[i].Name ) ) Finishes.RemoveAt( i );
	}

	/// <summary>A name tidied of control characters and runs of spaces, at most <see cref="MaxName"/> long; "Untitled" when nothing is left.</summary>
	public static string CleanName( string text )
	{
		var clean = new System.Text.StringBuilder();
		var space = false;
		var raw = text ?? "";
		for ( int i = 0; i < raw.Length && clean.Length < MaxName; i++ )
		{
			var c = raw[i];
			if ( char.IsControl( c ) || char.IsWhiteSpace( c ) )
			{
				space = clean.Length > 0;
				continue;
			}
			if ( space && clean.Length < MaxName - 1 ) clean.Append( ' ' );
			space = false;
			clean.Append( c );
		}
		var name = clean.ToString();
		return name == "" ? "Untitled" : name;
	}
}
