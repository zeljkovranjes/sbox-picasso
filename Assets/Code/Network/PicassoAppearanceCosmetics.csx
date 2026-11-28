/// <summary>
/// The cosmetics section sent to other players: the character (model path) they are for, what it wears (adopted avatar
/// items among them, marked <see cref="PicassoCosmetic.Avatar"/>), the stickers, and the avatar items taken off.
/// </summary>
public sealed class PicassoAppearanceCosmetics
{
	/// <summary>The most <see cref="Removed"/> entries a receiver takes, and the longest path.</summary>
	public const int MostRemoved = 64;
	public const int MostRemovedPath = 256;

	public string Character { get; set; } = "";
	public List<PicassoCosmetic> Worn { get; set; } = new List<PicassoCosmetic>();
	/// <summary>The stickers worn (body, cosmetics, weapons): <see cref="PicassoStickerSystem.ExportForNet"/>, "" for none.</summary>
	public string Stickers { get; set; } = "";
	/// <summary>
	/// The .clothing paths of the items their game avatar was dressed in that they took off in the Dresser
	/// (<see cref="PicassoDresserSystem.AvatarRemoved"/>); empty, or missing from an older client, for none.
	/// </summary>
	public List<string> Removed { get; set; } = new List<string>();

	/// <summary>
	/// The removed paths a receiver acts on: at most <see cref="MostRemoved"/>, each non-empty and at most
	/// <see cref="MostRemovedPath"/> characters (others are skipped); null for none.
	/// </summary>
	public static List<string> RemovedOf( PicassoAppearanceCosmetics cosmetics )
	{
		if ( cosmetics is null || cosmetics.Removed is null || cosmetics.Removed.Count == 0 ) return null;
		var removed = new List<string>();
		foreach ( var path in cosmetics.Removed )
		{
			if ( removed.Count >= MostRemoved ) break;
			if ( !string.IsNullOrEmpty( path ) && path.Length <= MostRemovedPath ) removed.Add( path );
		}
		return removed.Count == 0 ? null : removed;
	}
}
