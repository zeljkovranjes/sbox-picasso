/// <summary>
/// Every item the Dresser offers: the stock clothing shipped with s&box (models/citizen_clothes), found on the mounted
/// file system and loaded once, on first ask, sorted by shelf and then by name. Scripts can't use ResourceLibrary, so
/// the .clothing files are listed and each is loaded by its path.
/// </summary>
public sealed class PicassoCosmeticCatalog
{
	const string Root = "models/citizen_clothes";

	PicassoCosmeticRules _rules;
	List<PicassoCosmeticItem> _items;
	Dictionary<string, PicassoCosmeticItem> _byPath = new Dictionary<string, PicassoCosmeticItem>();

	public PicassoCosmeticCatalog( PicassoCosmeticRules rules )
	{
		_rules = rules;
	}

	/// <summary>Every item, by shelf (in the Dresser's order) and then by name.</summary>
	public List<PicassoCosmeticItem> Items
	{
		get
		{
			if ( _items is null ) Load();
			return _items;
		}
	}

	/// <summary>The item at <paramref name="path"/>, or null for one the Dresser doesn't offer.</summary>
	public PicassoCosmeticItem Find( string path )
	{
		if ( _items is null ) Load();
		return _byPath.ContainsKey( path ) ? _byPath[path] : null;
	}

	/// <summary>The items on <paramref name="shelf"/>, in name order.</summary>
	public List<PicassoCosmeticItem> On( string shelf )
	{
		var found = new List<PicassoCosmeticItem>();
		foreach ( var item in Items )
			if ( item.Shelf == shelf ) found.Add( item );
		return found;
	}

	void Load()
	{
		_items = new List<PicassoCosmeticItem>();
		var loaded = new List<PicassoCosmeticItem>();
		foreach ( var file in FileSystem.Mounted.FindFile( Root, "*.clothing", true ) )
		{
			var path = Root + "/" + file;
			var clothing = GameResource.Load<Clothing>( path );
			if ( clothing is null ) continue;

			// Only items whose model is installed: a missing one draws as an error, picture and all
			var group = _rules.GroupOf( clothing.Category.ToString() );
			var model = Shipped( clothing.Model );
			if ( model == "" ) model = Shipped( clothing.HumanAltModel );
			if ( group == "" || model == "" ) continue;

			var item = new PicassoCosmeticItem();
			item.Path = path;
			item.Title = string.IsNullOrEmpty( clothing.Title ) ? file : clothing.Title;
			item.Shelf = _rules.ShelfOf( group );
			// Stock items' own icons mostly don't draw: the engine draws each model's thumbnail instead
			item.Icon = "thumb:" + model;
			item.Model = model;
			item.HumanModel = Shipped( clothing.HumanAltModel );
			item.HumanFemaleModel = Shipped( clothing.HumanAltFemaleModel );
			item.Joint = _rules.JointOf( group );
			loaded.Add( item );
		}

		// Shelf by shelf, each in name order
		foreach ( var shelf in _rules.Shelves )
		{
			var on = new List<PicassoCosmeticItem>();
			foreach ( var item in loaded )
				if ( item.Shelf == shelf ) Insert( on, item );
			_items.AddRange( on );
		}
		foreach ( var item in _items ) _byPath[item.Path] = item;
	}

	// The model at <paramref name="path"/> if it ships (compiled and mounted), else ""
	static string Shipped( string path ) => !string.IsNullOrEmpty( path ) && FileSystem.Mounted.FileExists( path + "_c" ) ? path : "";

	// Into its place by name
	static void Insert( List<PicassoCosmeticItem> list, PicassoCosmeticItem item )
	{
		var at = list.Count;
		while ( at > 0 && string.Compare( list[at - 1].Title, item.Title, System.StringComparison.OrdinalIgnoreCase ) > 0 ) at--;
		list.Insert( at, item );
	}
}
