/// <summary>One of a creator's shares in their stats: its totals and its days. Plain data.</summary>
public sealed class PicassoCreatorItem
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public string Kind { get; set; } = "";
	/// <summary>All time.</summary>
	public int Uses { get; set; }
	public int Favourites { get; set; }
	/// <summary>Within the asked range.</summary>
	public int UsesInRange { get; set; }
	public int FavouritesInRange { get; set; }
	/// <summary>Whether it is listed (live) now.</summary>
	public bool Listed { get; set; }
	public List<PicassoCreatorDay> UsesByDay { get; set; } = new List<PicassoCreatorDay>();
	public List<PicassoCreatorDay> FavouritesByDay { get; set; } = new List<PicassoCreatorDay>();
}
