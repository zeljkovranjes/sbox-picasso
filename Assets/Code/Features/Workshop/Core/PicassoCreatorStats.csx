/// <summary>
/// The cloud workshop's answer to <c>op=stats</c>: a creator's items with their uses and favourites over the asked
/// <see cref="Days"/> (30 or 90, ending <see cref="Today"/>, UTC dates), where they were worn, and totals. Days with
/// nothing may be left out (<see cref="PicassoCreatorCharts.Series"/> fills them). <see cref="Normalise"/> caps what a
/// hostile server could send. Plain data.
/// </summary>
public sealed class PicassoCreatorStats
{
	/// <summary>The most items, days per series and places kept.</summary>
	public const int MostItems = 200;
	public const int MostDays = 400;
	public const int MostPlaces = 20;

	public bool Ok { get; set; }
	public string Error { get; set; } = "";
	public int Days { get; set; }
	public string Today { get; set; } = "";
	/// <summary>The creator's Steam id.</summary>
	public string Author { get; set; } = "";
	/// <summary>The newest <see cref="MostItems"/> items came; there were more (the totals cover all).</summary>
	public bool More { get; set; }
	public List<PicassoCreatorItem> Items { get; set; } = new List<PicassoCreatorItem>();
	public List<PicassoCreatorDay> UsesByDay { get; set; } = new List<PicassoCreatorDay>();
	public List<PicassoCreatorDay> FavouritesByDay { get; set; } = new List<PicassoCreatorDay>();
	public List<PicassoCreatorPlace> Where { get; set; } = new List<PicassoCreatorPlace>();
	public PicassoCreatorTotals Totals { get; set; } = new PicassoCreatorTotals();

	/// <summary>Nulls made empty, lists capped, nulls inside dropped, counts never negative.</summary>
	public void Normalise()
	{
		Error = Error ?? "";
		Today = Today ?? "";
		Author = Author ?? "";
		if ( Totals is null ) Totals = new PicassoCreatorTotals();
		Items = Items ?? new List<PicassoCreatorItem>();
		Items.RemoveAll( item => item is null );
		if ( Items.Count > MostItems ) Items.RemoveRange( MostItems, Items.Count - MostItems );
		foreach ( var item in Items )
		{
			item.Id = item.Id ?? "";
			item.Name = item.Name ?? "";
			item.Kind = item.Kind ?? "";
			item.Uses = item.Uses < 0 ? 0 : item.Uses;
			item.Favourites = item.Favourites < 0 ? 0 : item.Favourites;
			item.UsesInRange = item.UsesInRange < 0 ? 0 : item.UsesInRange;
			item.FavouritesInRange = item.FavouritesInRange < 0 ? 0 : item.FavouritesInRange;
			item.UsesByDay = Capped( item.UsesByDay );
			item.FavouritesByDay = Capped( item.FavouritesByDay );
		}
		UsesByDay = Capped( UsesByDay );
		FavouritesByDay = Capped( FavouritesByDay );
		Where = Where ?? new List<PicassoCreatorPlace>();
		Where.RemoveAll( place => place is null );
		if ( Where.Count > MostPlaces ) Where.RemoveRange( MostPlaces, Where.Count - MostPlaces );
		foreach ( var place in Where ) place.Place = place.Place ?? "";
	}

	static List<PicassoCreatorDay> Capped( List<PicassoCreatorDay> days )
	{
		var list = days ?? new List<PicassoCreatorDay>();
		list.RemoveAll( day => day is null );
		if ( list.Count > MostDays ) list.RemoveRange( MostDays, list.Count - MostDays );
		return list;
	}

	/// <summary>The item with <paramref name="id"/>, or null.</summary>
	public PicassoCreatorItem Item( string id )
	{
		foreach ( var item in Items ) if ( item.Id == id ) return item;
		return null;
	}
}
