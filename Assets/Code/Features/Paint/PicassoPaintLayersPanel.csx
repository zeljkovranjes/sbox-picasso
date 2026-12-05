/// <summary>
/// The Paint workspace's Layers list (its own panel on the right side): your body paint's layers, top first, as in
/// Photoshop or Krita, <see cref="RowsPerPage"/> to a page with a pager under them (the page remembered). The layer you
/// paint on is always in reach: when it is on another page, its row stands under the list (a click on it turns to its
/// page, and it can be dragged into this one); picking or making a layer turns to its page. The panel's head holds the
/// count, New layer (Ctrl+Shift+N) and More (Rename, Duplicate, Merge down, Delete on the layer you paint on, each
/// disabled with its reason when it can't); a right-click on a row opens the same menu for that layer. Each row
/// (<see cref="PicassoPaintLayerRow"/>) shows and hides, locks, names the layer and how opaque it is; a click paints on
/// it, a drag moves it (a line shows where it lands), a double-click renames it. Under the list, the picked layer's
/// Opacity, drawn live and kept as one step once you let go. Rebuilt only when the layers or the page change. Layers
/// hold body paint; items keep one layer each (the title's tooltip says so).
/// </summary>
public sealed class PicassoPaintLayersPanel : Sandbox.UI.Panel
{
	/// <summary>Layers shown a page.</summary>
	public const int RowsPerPage = 8;
	// A layer's opacity is drawn again at most this often while dragged, and kept as a step once still this long
	const float OpacityShowSeconds = 0.12f;
	const float OpacityKeepSeconds = 0.5f;
	const string PageMemory = "paint/layers-page";

	PicassoBodyPaintSystem _paint;
	PicassoPaintPanel _host;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _pinned;
	PicassoPager _pager;
	PicassoIconButton _add;
	PicassoSlider _opacity;
	// The rows on the page shown, then the layer you paint on when it is on another page (null when it isn't)
	List<PicassoPaintLayerRow> _rows = new List<PicassoPaintLayerRow>();
	PicassoPaintLayerRow _pinnedRow;
	int _shown = -1;
	int _count;
	int _page = -1;
	int _activeShown = -1;
	bool _renaming;
	// The drag: where the dragged row would land (a row and above or below it), -1 for nowhere
	int _dropRow = -1;
	bool _dropAbove;
	// The opacity being dragged: the step that undoes it, the value wanted and when it was last drawn and changed
	PicassoPaintUndo _opacityStep;
	float _opacityWanted;
	float _opacityShownAt;
	float _opacityChangedAt;

	public PicassoPaintLayersPanel( PicassoBodyPaintSystem paint, PicassoPaintPanel host )
	{
		_paint = paint;
		_host = host;
		AddClass( "paint-layers" );
		System.Action add = () => { if ( _paint.AddSheet() ) PicassoUiSound.Confirm(); };
		_add = host.Tools.AddChild( new PicassoIconButton( "add", "New layer", "Ctrl+Shift+N", add ) );
		System.Action more = () => Menu( PicassoContextMenu.OpenAt( this, Mouse.Position ) );
		host.Tools.AddChild( new PicassoIconButton( "more", "More", "", more ) );

		_list = AddChild<Sandbox.UI.Panel>( "layers-list" );
		_pinned = AddChild<Sandbox.UI.Panel>( "layers-pinned" );
		_pager = AddChild( new PicassoPager() );
		_pager.AddClass( "layers-pager" );
		System.Action<int> turned = page =>
		{
			_page = page;
			PicassoUiMemory.SetNumber( PageMemory, page );
			Build();
		};
		_pager.Changed = turned;

		var field = AddChild<Sandbox.UI.Panel>( "layers-opacity" );
		field.AddChild( new Sandbox.UI.Label( "Opacity" ) ).AddClass( "options-label" );
		_opacity = field.AddChild( new PicassoSlider() );
		_opacity.Min = 0f;
		_opacity.Max = 1f;
		_opacity.Default = 1f;
		_opacity.DisplayScale = 100f;
		_opacity.Decimals = 0;
		_opacity.Unit = "%";
		System.Action<float> opacity = Opacity;
		_opacity.Changed = opacity;
	}

	public override void Tick()
	{
		base.Tick();
		KeepOpacity();
		if ( _renaming || _paint.SheetsVersion == _shown ) return;
		_shown = _paint.SheetsVersion;
		Build();
	}

	/// <summary>Left and Right turn the page while the mouse is over the list; true when it used the key.</summary>
	public bool Key( string button ) => HasHovered && _pager.Key( button );

	void Build()
	{
		var sheets = _paint.Sheets;
		var count = sheets.All.Count;
		var grew = count > _count && _count > 0;
		_count = count;
		var pages = (count + RowsPerPage - 1) / RowsPerPage;
		// Rows run top first: the layer at index i of the list (bottom first) is row count - 1 - i
		var activeRow = count - 1 - sheets.IndexOf( sheets.ActiveId );
		// The remembered page the first time; then the page of the layer you paint on whenever that changes
		if ( _page < 0 ) _page = PicassoUiMemory.GetNumber( PageMemory, activeRow / RowsPerPage );
		else if ( sheets.ActiveId != _activeShown ) _page = activeRow / RowsPerPage;
		_activeShown = sheets.ActiveId;
		_page = Math.Clamp( _page, 0, Math.Max( pages - 1, 0 ) );
		_pager.Set( _page, pages );
		// With pages, the list keeps a whole page's height, so the pager stays put as you turn them
		_list.SetClass( "paged", pages > 1 );

		_list.DeleteChildren( true );
		_pinned.DeleteChildren( true );
		_rows.Clear();
		_pinnedRow = null;
		var first = _page * RowsPerPage;
		var last = Math.Min( first + RowsPerPage, count );
		for ( int r = first; r < last; r++ )
		{
			var sheet = sheets.All[count - 1 - r];
			var row = _list.AddChild( Row( sheet ) );
			// A layer just made fades in
			if ( grew && sheet.Id == sheets.ActiveId ) row.AddClass( "row-in" );
			_rows.Add( row );
		}
		if ( activeRow < first || activeRow >= last )
		{
			_pinnedRow = _pinned.AddChild( Row( sheets.Active ) );
			_pinnedRow.Tooltip = "The layer you paint on, on page " + (activeRow / RowsPerPage + 1) + ": click to go to it";
			_pinnedRow.TooltipClass = "picasso-tooltip";
			int page = activeRow / RowsPerPage;
			System.Action<PicassoPaintLayerRow> turn = row => _pager.Turn( page );
			_pinnedRow.Clicked = turn;
		}
		_pinned.SetClass( "shown", _pinnedRow is not null );

		_host.Count.Text = count > 1 ? count + " / " + PicassoPaintSheets.MostSheets : "";
		_add.SetEnabled( sheets.CanAdd, "There are " + PicassoPaintSheets.MostSheets + " layers, the most there can be" );
		if ( _opacityStep is null ) _opacity.Set( sheets.Active.Opacity, false );
	}

	PicassoPaintLayerRow Row( PicassoPaintSheet sheet )
	{
		System.Action<int> eye = id => _paint.ShowSheet( id, !_paint.Sheets.Of( id ).Visible );
		System.Action<int> locker = id => _paint.LockSheet( id, !_paint.Sheets.Of( id ).Locked );
		var row = new PicassoPaintLayerRow( sheet, sheet.Id == _paint.Sheets.ActiveId, eye, locker );
		System.Action<PicassoPaintLayerRow> clicked = picked => _paint.PickSheet( picked.Sheet );
		row.Clicked = clicked;
		System.Action<PicassoPaintLayerRow> dragged = Drag;
		row.Dragged = dragged;
		System.Action<PicassoPaintLayerRow> dropped = Drop;
		row.Dropped = dropped;
		System.Action<PicassoPaintLayerRow> renaming = Rename;
		row.Renaming = renaming;
		// A right-click picks the layer and opens its menu
		System.Action<PicassoPaintLayerRow> menu = picked =>
		{
			_paint.PickSheet( picked.Sheet );
			Menu( PicassoContextMenu.OpenAt( this, Mouse.Position ) );
		};
		row.Menu = menu;
		return row;
	}

	PicassoPaintLayerRow RowOf( int id )
	{
		foreach ( var row in _rows )
			if ( row.Sheet == id ) return row;
		return _pinnedRow is not null && _pinnedRow.Sheet == id ? _pinnedRow : null;
	}

	// The layer you paint on: Rename, Duplicate, Merge down, Delete, each disabled with its reason when it can't
	void Menu( PicassoContextMenu menu )
	{
		var sheets = _paint.Sheets;
		var active = sheets.Active;
		menu.AddHeading( active.Name );
		// Picking a layer rebuilds the rows next frame: the rename waits for the row then
		System.Action rename = () => Rename( RowOf( _paint.Sheets.ActiveId ) );
		menu.Add( "edit", "Rename", "Double-click", true, "", rename );
		var full = "There are " + PicassoPaintSheets.MostSheets + " layers, the most there can be";
		System.Action duplicate = () => _paint.DuplicateSheet( _paint.Sheets.ActiveId );
		menu.Add( "duplicate", "Duplicate", "", sheets.CanAdd, full, duplicate );
		var blocked = _paint.MergeBlocked( active.Id );
		System.Action merge = () => _paint.MergeDown( _paint.Sheets.ActiveId );
		menu.Add( "paint-merge-down", "Merge down", "", blocked == "", blocked, merge );
		menu.AddSeparator();
		System.Action remove = Remove;
		menu.Add( "delete", "Delete", "", sheets.All.Count > 1, "There is always one layer", remove );
	}

	// Deleting a layer with paint says what went, with Undo; an empty one just goes
	void Remove()
	{
		var sheet = _paint.Sheets.Active;
		var strokes = _paint.StrokesOnSheet( sheet.Id );
		var name = sheet.Name;
		if ( !_paint.RemoveSheet( sheet.Id ) || strokes == 0 ) return;
		System.Action undo = () => { _paint.Undo(); };
		PicassoToasts.Show( this, name + " deleted with its " + strokes + (strokes == 1 ? " stroke" : " strokes"), "info", "Undo", undo );
	}

	// ---- Dragging a row to move its layer (the layer you paint on, standing under the list, can be dragged in too)

	void Drag( PicassoPaintLayerRow dragged )
	{
		var mouse = dragged.DragAt;
		_dropRow = -1;
		for ( int i = 0; i < _rows.Count; i++ )
		{
			var rect = _rows[i].Box.Rect;
			if ( mouse.y < rect.Top || mouse.y > rect.Bottom ) continue;
			_dropRow = i;
			_dropAbove = mouse.y < rect.Top + rect.Height * 0.5f;
		}
		// Past the ends: the top or the bottom of the page
		if ( _dropRow < 0 && _rows.Count > 0 )
		{
			var top = _rows[0].Box.Rect.Top;
			_dropRow = mouse.y < top ? 0 : _rows.Count - 1;
			_dropAbove = mouse.y < top;
		}
		for ( int i = 0; i < _rows.Count; i++ )
		{
			_rows[i].SetClass( "drop-above", i == _dropRow && _dropAbove );
			_rows[i].SetClass( "drop-below", i == _dropRow && !_dropAbove );
			_rows[i].SetClass( "dragged", _rows[i] == dragged );
		}
		if ( _pinnedRow is not null ) _pinnedRow.SetClass( "dragged", _pinnedRow == dragged );
	}

	void Drop( PicassoPaintLayerRow dragged )
	{
		var target = _dropRow;
		var above = _dropAbove;
		_dropRow = -1;
		foreach ( var row in _rows )
		{
			row.RemoveClass( "drop-above" );
			row.RemoveClass( "drop-below" );
			row.RemoveClass( "dragged" );
		}
		if ( _pinnedRow is not null ) _pinnedRow.RemoveClass( "dragged" );
		if ( target < 0 || target >= _rows.Count ) return;
		var sheets = _paint.Sheets;
		var from = sheets.IndexOf( dragged.Sheet );
		var onto = sheets.IndexOf( _rows[target].Sheet );
		if ( _rows[target].Sheet == dragged.Sheet ) return;
		var to = above ? (from < onto ? onto : onto + 1) : (from < onto ? onto - 1 : onto);
		_paint.MoveSheet( dragged.Sheet, to );
	}

	// ---- Renaming in place

	void Rename( PicassoPaintLayerRow row )
	{
		if ( row is null || _renaming ) return;
		_renaming = true;
		var id = row.Sheet;
		row.NameHolder.DeleteChildren( true );
		var field = row.NameHolder.AddChild( new PicassoTextField() );
		field.AddClass( "layer-rename" );
		// Typing stops at the most a name keeps: a longer one was cut short silently once saved, reading as a name cut
		// off without an ellipsis
		field.MaxLength = PicassoPaintSheets.MostName;
		field.Text = _paint.Sheets.Of( id ).Name;
		var done = false;
		System.Action finish = () =>
		{
			if ( done ) return;
			done = true;
			_renaming = false;
			_paint.RenameSheet( id, field.Text );
			// Shown again whether or not the name changed
			_shown = -1;
		};
		field.AddEventListener( "onsubmit", finish );
		field.AddEventListener( "onblur", finish );
		System.Func<string, bool> keys = button =>
		{
			if ( button != "escape" ) return false;
			done = true;
			_renaming = false;
			_shown = -1;
			return true;
		};
		field.Keys = keys;
		field.Focus();
	}

	// ---- Opacity: drawn live, one step once let go

	void Opacity( float value )
	{
		_opacityStep ??= _paint.SheetStep( "Layer opacity", false );
		_opacityWanted = value;
		_opacityChangedAt = RealTime.Now;
		if ( RealTime.Now - _opacityShownAt < OpacityShowSeconds ) return;
		_opacityShownAt = RealTime.Now;
		_paint.SetSheetOpacity( _paint.Sheets.ActiveId, value );
	}

	void KeepOpacity()
	{
		if ( _opacityStep is null || RealTime.Now - _opacityChangedAt < OpacityKeepSeconds ) return;
		_paint.SetSheetOpacity( _paint.Sheets.ActiveId, _opacityWanted );
		PicassoPaintSheet before = null;
		var activeId = _paint.Sheets.ActiveId;
		if ( _opacityStep.Sheets is not null )
			for ( int i = 0; i < _opacityStep.Sheets.Count; i++ )
				if ( _opacityStep.Sheets[i].Id == activeId ) { before = _opacityStep.Sheets[i]; break; }
		if ( before is null || before.Opacity != _paint.Sheets.Active.Opacity ) _paint.KeepStep( _opacityStep );
		_opacityStep = null;
	}
}
