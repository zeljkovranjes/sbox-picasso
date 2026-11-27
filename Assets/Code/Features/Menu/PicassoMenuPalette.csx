/// <summary>
/// The command palette (Ctrl+K): a search field over every place and action in the menu (sections, Customize's parts,
/// appearance code, the menu's own settings), each with its key. Typing filters (every word, in group or title); ↑ ↓
/// pick, Enter or a click runs it, Escape or a press outside closes. It sits in its own clear layer at the top centre.
/// </summary>
public sealed class PicassoMenuPalette : Sandbox.UI.Panel
{
	List<PicassoMenuCommand> _commands;
	List<PicassoMenuCommand> _shown = new List<PicassoMenuCommand>();
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	PicassoTextField _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _empty;
	string _query = "";
	int _picked;

	/// <summary>The layer it lives in.</summary>
	public PicassoLayer Layer { get; private set; }

	/// <summary>Opens the palette over the menu <paramref name="anyPanel"/> is in.</summary>
	public static PicassoMenuPalette Open( Sandbox.UI.Panel anyPanel, List<PicassoMenuCommand> commands )
	{
		var layer = PicassoLayer.Open( anyPanel, false );
		layer.AddClass( "palette-layer" );
		var palette = layer.AddChild( new PicassoMenuPalette( commands ) );
		palette.Layer = layer;
		palette._search.Focus();
		return palette;
	}

	public PicassoMenuPalette( List<PicassoMenuCommand> commands )
	{
		_commands = commands;
		AddClass( "picasso-palette" );

		var field = AddChild<Sandbox.UI.Panel>( "picasso-search-field" );
		PicassoIcons.Add( field, "search" );
		_search = field.AddChild( new PicassoTextField() );
		_search.AddClass( "picasso-search" );
		_search.Placeholder = "Go to a section, a part or an action";
		System.Func<string, bool> keys = Key;
		_search.Keys = keys;

		_list = AddChild<Sandbox.UI.Panel>( "palette-list picasso-scroll" );
		_empty = AddChild( new Sandbox.UI.Label( "Nothing matches" ) );
		_empty.AddClass( "palette-empty" );
		Filter();
	}

	/// <summary>The commands shown now, in order (probes).</summary>
	public int ShownCount => _shown.Count;

	/// <summary>Runs the shown command at <paramref name="index"/> (closes first).</summary>
	public void RunShown( int index )
	{
		if ( index < 0 || index >= _shown.Count ) return;
		var run = _shown[index].Run;
		Close();
		if ( run is not null ) run();
	}

	public void Close()
	{
		if ( Layer is not null && Layer.IsValid() ) Layer.Close();
	}

	public override void Tick()
	{
		base.Tick();
		var query = _search.Text ?? "";
		if ( query != _query )
		{
			_query = query;
			Filter();
		}
	}

	bool Key( string key )
	{
		switch ( key )
		{
			case "up": Pick( _picked - 1 ); return true;
			case "down": Pick( _picked + 1 ); return true;
			case "pageup": Pick( _picked - 8 ); return true;
			case "pagedown": Pick( _picked + 8 ); return true;
			case "enter":
			case "pad_enter":
				RunShown( _picked );
				return true;
			case "escape":
				Close();
				return true;
		}
		return false;
	}

	// Every word of the search in the command's group or title
	void Filter()
	{
		var words = _query.ToLowerInvariant().Split( ' ' );
		_shown.Clear();
		foreach ( var command in _commands )
		{
			var text = (command.Group + " " + command.Title + " " + command.Keys).ToLowerInvariant();
			var all = true;
			foreach ( var word in words )
				if ( word != "" && !text.Contains( word ) ) all = false;
			if ( all ) _shown.Add( command );
		}

		_list.DeleteChildren( true );
		_rows.Clear();
		for ( int i = 0; i < _shown.Count; i++ )
		{
			var command = _shown[i];
			var index = i;
			var row = _list.AddChild<Sandbox.UI.Panel>( "palette-row" );
			var mark = row.AddChild<Sandbox.UI.Panel>( "item-icon-slot" );
			if ( command.Icon != "" ) PicassoIcons.Add( mark, command.Icon );
			row.AddChild( new Sandbox.UI.Label( command.Group ) ).AddClass( "palette-group" );
			row.AddChild( new Sandbox.UI.Label( command.Title ) ).AddClass( "palette-title" );
			if ( command.Keys != "" ) row.AddChild( new Sandbox.UI.Label( command.Keys ) ).AddClass( "picasso-kbd" );
			System.Action run = () => RunShown( index );
			row.AddEventListener( "onclick", run );
			System.Action hover = () => Pick( index );
			row.AddEventListener( "onmouseover", hover );
			_rows.Add( row );
		}

		_empty.SetClass( "shown", _shown.Count == 0 );
		_picked = 0;
		Pick( 0 );
	}

	void Pick( int index )
	{
		if ( _rows.Count == 0 ) return;
		_picked = Math.Clamp( index, 0, _rows.Count - 1 );
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "picked", i == _picked );

		// Keeps the picked row inside the list's view
		var view = _list.Box.Rect;
		var rect = _rows[_picked].Box.Rect;
		if ( view.Height <= 0f ) return;
		var offset = _list.ScrollOffset;
		if ( rect.Top < view.Top ) offset.y -= view.Top - rect.Top;
		else if ( rect.Bottom > view.Bottom ) offset.y += rect.Bottom - view.Bottom;
		else return;
		_list.ScrollOffset = offset;
	}
}
