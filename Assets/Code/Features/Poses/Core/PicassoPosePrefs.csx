/// <summary>
/// Your emote settings (<c>picasso/emotes.json</c>, any character): favourite emotes and poses, the emote wheel's eight
/// slots (catalog ids, or "my:&lt;name&gt;" for a saved pose), the wheel's and photo mode's keys, whether the weapon and
/// which worn cosmetics (by model path) hide while posing, whether a pose's props show to others, and the saved pose
/// last used. Engine-free.
/// </summary>
public sealed class PicassoPosePrefs
{
	public const int WheelSlots = 8;
	public const int MostFavourites = 64;
	/// <summary>The wheel's key until changed (held: the wheel; tapped: the last emote again).</summary>
	public const string DefaultWheelKey = "h";
	/// <summary>Photo mode's key until changed.</summary>
	public const string DefaultPhotoKey = "f6";

	public List<string> Favourites { get; set; } = new List<string>();
	public List<string> Wheel { get; set; } = new List<string> { "wave", "dance", "cheer", "clap", "salute", "point", "laugh", "shrug" };
	public string WheelKey { get; set; } = DefaultWheelKey;
	public string PhotoKey { get; set; } = DefaultPhotoKey;
	public bool HideWeapon { get; set; } = true;
	/// <summary>Worn cosmetics hidden while posing, by model path.</summary>
	public List<string> HiddenCosmetics { get; set; } = new List<string>();
	public bool ShowProps { get; set; }
	/// <summary>The saved pose last used ("" for none).</summary>
	public string Selected { get; set; } = "";

	/// <summary>Fixes a file read from disk: lists present, the wheel exactly eight slots, caps kept, keys lower case.</summary>
	public void Tidy()
	{
		if ( Favourites is null ) Favourites = new List<string>();
		if ( Wheel is null ) Wheel = new List<string>();
		if ( HiddenCosmetics is null ) HiddenCosmetics = new List<string>();
		while ( Wheel.Count < WheelSlots ) Wheel.Add( "" );
		while ( Wheel.Count > WheelSlots ) Wheel.RemoveAt( Wheel.Count - 1 );
		for ( int i = 0; i < Wheel.Count; i++ ) Wheel[i] = (Wheel[i] ?? "").Trim();
		while ( Favourites.Count > MostFavourites ) Favourites.RemoveAt( Favourites.Count - 1 );
		while ( HiddenCosmetics.Count > 64 ) HiddenCosmetics.RemoveAt( HiddenCosmetics.Count - 1 );
		WheelKey = (WheelKey ?? "").Trim().ToLowerInvariant();
		PhotoKey = (PhotoKey ?? "").Trim().ToLowerInvariant();
		Selected = Selected ?? "";
	}

	public bool IsFavourite( string id ) => Favourites.Contains( id );

	/// <summary>Adds or removes <paramref name="id"/>; returns whether it is a favourite now.</summary>
	public bool ToggleFavourite( string id )
	{
		if ( Favourites.Remove( id ) ) return false;
		if ( Favourites.Count >= MostFavourites ) return false;
		Favourites.Add( id );
		return true;
	}

	/// <summary>The id for a saved pose on the wheel or in favourites.</summary>
	public static string SavedId( string name ) => "my:" + name;

	/// <summary>The saved pose's name of an id made by <see cref="SavedId"/>, "" for a catalog id.</summary>
	public static string SavedName( string id ) => id is not null && id.StartsWith( "my:" ) ? id.Substring( 3 ) : "";
}
