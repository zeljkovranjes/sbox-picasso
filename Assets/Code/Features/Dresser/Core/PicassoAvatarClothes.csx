/// <summary>
/// The rules for the clothing your s&box avatar puts on (the game's own Dresser dresses the body with it before
/// Picasso runs), engine-free. Each avatar item is known by its clothing resource's path (its key). Picasso adopts
/// them: each becomes a worn cosmetic marked <see cref="PicassoCosmetic.Avatar"/>, worn and edited like any other;
/// taking one off notes its key in <see cref="PicassoCosmetics.Removed"/>, so it stays off however often the game
/// dresses you again, until it is put back. Avatar items don't count against the cap of cosmetics you add.
/// </summary>
public sealed class PicassoAvatarClothes
{
	/// <summary>The name the game gives a garment's object: "Clothing - " and the clothing resource's file name.</summary>
	public const string ObjectPrefix = "Clothing - ";

	/// <summary>The clothing resource's file name in a garment object's name ("Clothing - beanie" → "beanie"), or "".</summary>
	public static string NameOf( string objectName )
	{
		if ( string.IsNullOrEmpty( objectName ) || !objectName.StartsWith( ObjectPrefix ) ) return "";
		return objectName.Substring( ObjectPrefix.Length ).Trim();
	}

	/// <summary>
	/// Where a garment's clothing resource most likely is, from its model and name: clothing keeps its models in a
	/// "models" folder beside it ("hat/beanie/models/beanie_m_human.vmdl" with "beanie" → "hat/beanie/beanie.clothing").
	/// "" when there is no name or folder.
	/// </summary>
	public static string ClothingPathFor( string model, string name )
	{
		if ( string.IsNullOrEmpty( model ) || string.IsNullOrEmpty( name ) ) return "";
		var path = model.Replace( '\\', '/' );
		var slash = path.LastIndexOf( '/' );
		if ( slash <= 0 ) return "";
		var folder = path.Substring( 0, slash );
		if ( folder.ToLowerInvariant().EndsWith( "/models" ) ) folder = folder.Substring( 0, folder.Length - "/models".Length );
		return folder + "/" + name + ".clothing";
	}

	/// <summary>The other place clothing can be: in its models' own folder ("vest/tactical_vest/models/vest.clothing"), or "".</summary>
	public static string ClothingBesideModel( string model, string name )
	{
		if ( string.IsNullOrEmpty( model ) || string.IsNullOrEmpty( name ) ) return "";
		var path = model.Replace( '\\', '/' );
		var slash = path.LastIndexOf( '/' );
		return slash <= 0 ? "" : path.Substring( 0, slash ) + "/" + name + ".clothing";
	}

	/// <summary>How many of <paramref name="worn"/> came from the avatar, and how many you added.</summary>
	public static int AvatarCount( List<PicassoCosmetic> worn )
	{
		var count = 0;
		if ( worn is null ) return 0;
		foreach ( var cosmetic in worn )
			if ( cosmetic is not null && cosmetic.Avatar ) count++;
		return count;
	}

	public static int OwnCount( List<PicassoCosmetic> worn ) => worn is null ? 0 : worn.Count - AvatarCount( worn );

	/// <summary>The index of the avatar item <paramref name="key"/> in <paramref name="worn"/>, or -1.</summary>
	public static int AvatarIndex( List<PicassoCosmetic> worn, string key )
	{
		if ( worn is null ) return -1;
		for ( int i = 0; i < worn.Count; i++ )
			if ( worn[i] is not null && worn[i].Avatar && worn[i].Item == key ) return i;
		return -1;
	}

	/// <summary>
	/// Keeps at most <paramref name="cap"/> cosmetics you added and <paramref name="avatarCap"/> avatar items, dropping
	/// the last ones over either.
	/// </summary>
	public static void Trim( List<PicassoCosmetic> worn, int cap, int avatarCap )
	{
		if ( worn is null ) return;
		var own = 0;
		var avatar = 0;
		for ( int i = 0; i < worn.Count; i++ )
		{
			var cosmetic = worn[i];
			var over = cosmetic is null || (cosmetic.Avatar ? ++avatar > avatarCap : ++own > cap);
			if ( !over ) continue;
			worn.RemoveAt( i );
			i--;
		}
	}

	/// <summary>
	/// Makes <paramref name="cosmetics"/> agree with itself: one avatar entry per key (a duplicate of an avatar item is
	/// yours), the taken-off keys unique and in order, without any worn as an avatar item (put back), at most
	/// <paramref name="mostRemoved"/>. Returns whether anything changed.
	/// </summary>
	public static bool Normalize( PicassoCosmetics cosmetics, int mostRemoved )
	{
		var changed = false;
		if ( cosmetics.Worn is null )
		{
			cosmetics.Worn = new List<PicassoCosmetic>();
			changed = true;
		}
		if ( cosmetics.Removed is null )
		{
			cosmetics.Removed = new List<string>();
			changed = true;
		}

		var seen = new List<string>();
		foreach ( var cosmetic in cosmetics.Worn )
		{
			if ( cosmetic is null || !cosmetic.Avatar ) continue;
			var key = cosmetic.Item ?? "";
			if ( key != "" && !seen.Contains( key ) )
			{
				seen.Add( key );
				continue;
			}
			cosmetic.Avatar = false;
			changed = true;
		}

		var removed = new List<string>();
		foreach ( var key in cosmetics.Removed )
			if ( !string.IsNullOrEmpty( key ) && !seen.Contains( key ) && !removed.Contains( key ) ) removed.Add( key );
		SortOrdinal( removed );
		while ( removed.Count > mostRemoved ) removed.RemoveAt( removed.Count - 1 );
		if ( !Same( removed, cosmetics.Removed ) )
		{
			cosmetics.Removed = removed;
			changed = true;
		}
		return changed;
	}

	/// <summary>
	/// Adopts the avatar items the game dressed you in (<paramref name="keys"/>, in its order) that aren't worn as avatar
	/// items yet nor taken off: each is added at the end, as made, up to <paramref name="avatarCap"/>. Returns whether
	/// anything was added.
	/// </summary>
	public static bool Adopt( PicassoCosmetics cosmetics, List<string> keys, int avatarCap )
	{
		var added = false;
		var count = AvatarCount( cosmetics.Worn );
		foreach ( var key in keys )
		{
			if ( string.IsNullOrEmpty( key ) || count >= avatarCap ) continue;
			if ( AvatarIndex( cosmetics.Worn, key ) >= 0 || cosmetics.Removed.Contains( key ) ) continue;
			var cosmetic = new PicassoCosmetic();
			cosmetic.Item = key;
			cosmetic.Avatar = true;
			cosmetics.Worn.Add( cosmetic );
			count++;
			added = true;
		}
		return added;
	}

	/// <summary>
	/// After your avatar itself changed (another avatar picked in s&box): avatar items it no longer has are let go
	/// when you never edited them (an edited one stays, as yours now). Taken-off keys are kept. Returns whether anything
	/// was dropped.
	/// </summary>
	public static bool Drop( PicassoCosmetics cosmetics, List<string> keys )
	{
		var dropped = false;
		for ( int i = cosmetics.Worn.Count - 1; i >= 0; i-- )
		{
			var cosmetic = cosmetics.Worn[i];
			if ( cosmetic is null || !cosmetic.Avatar || keys.Contains( cosmetic.Item ?? "" ) ) continue;
			if ( IsEdited( cosmetic ) )
			{
				cosmetic.Avatar = false;
			}
			else cosmetics.Worn.RemoveAt( i );
			dropped = true;
		}
		return dropped;
	}

	/// <summary>Whether <paramref name="cosmetic"/> was moved, turned, sized, placed freely, coloured, painted or has a part hidden.</summary>
	public static bool IsEdited( PicassoCosmetic cosmetic ) => IsRestyled( cosmetic ) || cosmetic.HidesAnyPart();

	/// <summary>Whether <paramref name="cosmetic"/> was moved, turned, sized, placed freely, coloured or painted (its hidden parts aside).</summary>
	public static bool IsRestyled( PicassoCosmetic cosmetic )
	{
		if ( cosmetic.Forward != 0f || cosmetic.Left != 0f || cosmetic.Up != 0f ) return true;
		if ( cosmetic.Pitch != 0f || cosmetic.Yaw != 0f || cosmetic.Roll != 0f || cosmetic.Scale != 1f || cosmetic.Free ) return true;
		if ( cosmetic.Paint is not null && cosmetic.Paint.IsSet() ) return true;
		if ( cosmetic.Parts is not null && cosmetic.Parts.Count > 0 ) return true;
		return !string.IsNullOrEmpty( cosmetic.PaintCode );
	}

	/// <summary>
	/// The body groups (by the clothing's <c>HideBody</c> bits) that only taken-off items hide: <paramref name="hides"/>
	/// is each garment's bits, <paramref name="off"/> whether it is taken off. Bit 1 (the head) is never shown again:
	/// the head is Customize's.
	/// </summary>
	public static int Uncovered( List<int> hides, List<bool> off )
	{
		var kept = 0;
		var gone = 0;
		for ( int i = 0; i < hides.Count && i < off.Count; i++ )
		{
			if ( off[i] ) gone |= hides[i];
			else kept |= hides[i];
		}
		return gone & ~kept & ~1;
	}

	// In ordinal order, in place (a few keys)
	static void SortOrdinal( List<string> list )
	{
		for ( int i = 1; i < list.Count; i++ )
		{
			var key = list[i];
			var at = i;
			while ( at > 0 && string.CompareOrdinal( list[at - 1], key ) > 0 )
			{
				list[at] = list[at - 1];
				at--;
			}
			list[at] = key;
		}
	}

	static bool Same( List<string> a, List<string> b )
	{
		if ( a.Count != b.Count ) return false;
		for ( int i = 0; i < a.Count; i++ )
			if ( a[i] != b[i] ) return false;
		return true;
	}
}
