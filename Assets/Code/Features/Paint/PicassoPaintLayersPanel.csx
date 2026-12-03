/// <summary>
/// The Paint workspace's Layers list (the right dock): your body paint's layers, top first, as in Photoshop or Krita.
/// Above it the actions on the layer you paint on: New layer (Ctrl+Shift+N), Duplicate, Merge down, Rename, Delete; each
/// disabled with its reason when it can't. Each row (<see cref="PicassoPaintLayerRow"/>) shows and hides, locks, names
/// the layer and its opacity; a click paints on it, a drag moves it (a line shows where it lands), a double-click
/// renames it. Under the list, the picked layer's Opacity, drawn live and kept as one step once you let go. Rebuilt only
/// when the layers change. Layers hold body paint; items keep one layer each (the line under the list says so).
/// </summary>
public sealed class PicassoPaintLayersPanel : Sandbox.UI.Panel
{
	// A layer's opacity is drawn again at most this often while dragged, and kept as a step once still this long
	const float OpacityShowSeconds = 0.12f;
	const float OpacityKeepSeconds = 0.5f;

	PicassoBodyPaintSystem _paint;
	Sandbox.UI.Panel _list;
	PicassoIconButton _duplicate;
	PicassoIconButton _merge;
	PicassoIconButton _delete;
	PicassoIconButton _add;
	PicassoSlider _opacity;
	List<PicassoPaintLayerRow> _rows = new List<PicassoPaintLayerRow>();
	int _shown = -1;
	int _count;
	bool _renaming;
	// The drag: where the dragged row would land (a row and above or below it), -1 for nowhere
	int _dropRow = -1;
	bool _dropAbove;
	// The opacity being dragged: the step that undoes it, the value wanted and when it was last drawn and changed
	PicassoPaintUndo _opacityStep;
	float _opacityWanted;
	float _opacityShownAt;
	float _opacityChangedAt;

	public PicassoPaintLayersPanel( PicassoBodyPaintSystem paint )
	{
		_paint = paint;
		AddClass( "paint-layers" );
		var actions = AddChild<Sandbox.UI.Panel>( "layers-actions" );
		System.Action add = () => { if ( _paint.AddSheet() ) PicassoUiSound.Confirm(); };
		_add = actions.AddChild( new PicassoIconButton( "add", "New layer", "Ctrl+Shift+N", add ) );
		System.Action duplicate = () => _paint.DuplicateSheet( _paint.Sheets.ActiveId );
		_duplicate = actions.AddChild( new PicassoIconButton( "duplicate", "Duplicate layer", "", duplicate ) );
		System.Action merge = () => _paint.MergeDown( _paint.Sheets.ActiveId );
		_merge = actions.AddChild( new PicassoIconButton( "paint-merge-down", "Merge down", "", merge ) );
		System.Action rename = () => Rename( RowOf( _paint.Sheets.ActiveId ) );
		actions.AddChild( new PicassoIconButton( "edit", "Rename layer", "", rename ) );
		actions.AddChild<Sandbox.UI.Panel>( "layers-spacer" );
		System.Action remove = Remove;
		_delete = actions.AddChild( new PicassoIconButton( "delete", "Delete layer", "", remove ) );

		_list = AddChild<Sandbox.UI.Panel>( "layers-list" );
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
		AddChild( new Sandbox.UI.Label( "Layers hold paint on your body. Items keep their paint in one layer." ) ).AddClass( "layers-note" );
	}

	public override void Tick()
	{
		base.Tick();
		KeepOpacity();
		if ( _renaming || _paint.SheetsVersion == _shown ) return;
		_shown = _paint.SheetsVersion;
		Build();
	}

	void Build()
	{
		var sheets = _paint.Sheets;
		var grew = sheets.All.Count > _count && _count > 0;
		_count = sheets.All.Count;
		_list.DeleteChildren( true );
		_rows.Clear();
		System.Action<int> eye = id => _paint.ShowSheet( id, !_paint.Sheets.Of( id ).Visible );
		System.Action<int> locker = id => _paint.LockSheet( id, !_paint.Sheets.Of( id ).Locked );
		System.Action<PicassoPaintLayerRow> clicked = row => _paint.PickSheet( row.Sheet );
		System.Action<PicassoPaintLayerRow> dragged = Drag;
		System.Action<PicassoPaintLayerRow> dropped = Drop;
		System.Action<PicassoPaintLayerRow> renaming = Rename;
		for ( int i = sheets.All.Count - 1; i >= 0; i-- )
		{
			var sheet = sheets.All[i];
			var row = _list.AddChild( new PicassoPaintLayerRow( sheet, sheet.Id == sheets.ActiveId, eye, locker ) );
			row.Clicked = clicked;
			row.Dragged = dragged;
			row.Dropped = dropped;
			row.Renaming = renaming;
			// A layer just made fades in
			if ( grew && sheet.Id == sheets.ActiveId ) row.AddClass( "row-in" );
			_rows.Add( row );
		}

		var active = sheets.Active;
		_add.SetEnabled( sheets.CanAdd, "There are " + PicassoPaintSheets.MostSheets + " layers, the most there can be" );
		_duplicate.SetEnabled( sheets.CanAdd, "There are " + PicassoPaintSheets.MostSheets + " layers, the most there can be" );
		var blocked = _paint.MergeBlocked( active.Id );
		_merge.SetEnabled( blocked == "", blocked );
		_delete.SetEnabled( sheets.All.Count > 1, "There is always one layer" );
		if ( _opacityStep is null ) _opacity.Set( active.Opacity, false );
	}

	PicassoPaintLayerRow RowOf( int id )
	{
		foreach ( var row in _rows )
			if ( row.Sheet == id ) return row;
		return null;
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

	// ---- Dragging a row to move its layer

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
		// Past the ends: the top or the bottom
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
