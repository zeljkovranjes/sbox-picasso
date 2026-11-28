/// <summary>
/// One place models come from in the selector's rail: the sbox.game workshop, a mounted game, your recent models, your
/// favourites. Holds what has been loaded so far (lazy: <see cref="PicassoModelsCatalog.More"/> asks for the next
/// chunk when the grid's scroll nears the end), the total when known, the search it was loaded for, and its picture
/// (the game's logo, or an icon of ours).
/// </summary>
public sealed class PicassoModelsSource
{
	public const string WorkshopId = "workshop";
	public const string RecentId = "recent";
	public const string FavouritesId = "favourites";
	public const string MountsId = "mounts";

	/// <summary>"workshop", "recent", "favourites", or "mount:" + the game's ident.</summary>
	public string Id { get; set; } = "";

	/// <summary>Its name (shown in a tooltip; the rail shows its picture).</summary>
	public string Title { get; set; } = "";

	/// <summary>Its picture: a texture path (our icons) or URL (a game's logo); "" for none (its initials stand in).</summary>
	public string Picture { get; set; } = "";

	/// <summary>The mounted game's ident ("" for the others).</summary>
	public string Game { get; set; } = "";

	/// <summary>Whether its game is mounted on this machine (mount sources; mounting happens when it is opened).</summary>
	public bool Mounted { get; set; }

	/// <summary>The models loaded so far, in order.</summary>
	public List<PicassoModelEntry> Entries { get; set; } = new List<PicassoModelEntry>();

	/// <summary>How many there are in all (-1: not known yet).</summary>
	public int Total { get; set; } = -1;

	/// <summary>The search the entries are for.</summary>
	public string Search { get; set; } = "";

	/// <summary>Whether a chunk is loading, whether there are no more, and why the last load failed ("" when fine).</summary>
	public bool Loading { get; set; }
	public bool Ended { get; set; }
	public string Error { get; set; } = "";

	/// <summary>Bumped whenever its entries change (the window redraws on a new count).</summary>
	public int Version { get; set; }

	/// <summary>The grid's scroll position when last shown (kept when you come back).</summary>
	public float Scroll { get; set; }

	/// <summary>
	/// Mounted games only: every body found (character folders first) with its kind ("Human", "Animal", "Bird"; null or
	/// shorter for the pose browser's lists, and on a source made before a hotload: no initializer, the lister makes it),
	/// and how many of them are listed so far.
	/// </summary>
	public List<string> Paths { get; set; } = new List<string>();
	public List<string> Kinds { get; set; }
	public int Listed { get; set; }

	/// <summary>The workshop only: each search family's results seen so far and its total (-1: not asked yet), the next family asked, and the packages listed (once each).</summary>
	public List<int> Skips { get; set; } = new List<int>();
	public List<int> Totals { get; set; } = new List<int>();
	public int Next { get; set; }
	public HashSet<string> Idents { get; set; } = new HashSet<string>();

	/// <summary>Whether it is a mounted game.</summary>
	public bool IsMount => Game != "";

	/// <summary>Empties it for a new search.</summary>
	public void Reset( string search )
	{
		Search = search ?? "";
		Entries.Clear();
		Total = -1;
		Ended = false;
		Error = "";
		Listed = 0;
		Skips.Clear();
		Totals.Clear();
		Next = 0;
		Idents.Clear();
		Scroll = 0f;
		Version++;
	}
}
