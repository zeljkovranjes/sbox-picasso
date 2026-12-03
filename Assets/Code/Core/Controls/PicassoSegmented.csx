/// <summary>
/// A segmented control (or tabs, with the "tabs" class): a full-width row of equal cells, for 2 to 5 options instead
/// of a dropdown. Inactive cells are at half strength; the active one is full over a 1px accent line exactly under its
/// label's text (the same left edge and width as the text, an icon included, on the row's hairline), which slides to
/// the next pick (300ms). An optional icon per cell. Values are strings.
/// </summary>
public sealed class PicassoSegmented : Sandbox.UI.Panel
{
	List<string> _values = new List<string>();
	List<Sandbox.UI.Panel> _cells = new List<Sandbox.UI.Panel>();
	Sandbox.UI.Panel _cellRow;
	Sandbox.UI.Panel _underline;
	int _shownIndex = -2;
	// The line's place as last set (UI units from the control's left), so a frame with nothing moved sets nothing
	float _lineLeft = -1f;
	float _lineWidth = -1f;

	public string Value { get; private set; } = "";

	/// <summary>Told the new value when you pick one.</summary>
	public System.Action<string> Changed { get; set; }

	public PicassoSegmented()
	{
		AddClass( "picasso-segmented" );
		_cellRow = AddChild<Sandbox.UI.Panel>( "cells" );
		_underline = AddChild<Sandbox.UI.Panel>( "underline" );
	}

	/// <summary>Adds an option; <paramref name="icon"/> ("" for none) goes before its label, <paramref name="hint"/> in its tooltip.</summary>
	public Sandbox.UI.Panel Add( string value, string label, string icon, string hint )
	{
		var cell = _cellRow.AddChild<Sandbox.UI.Panel>( "cell" );
		if ( icon != "" ) PicassoIcons.Add( cell, icon );
		if ( label != "" ) cell.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "cell-label" );
		if ( hint != "" )
		{
			cell.Tooltip = hint;
			cell.TooltipClass = "picasso-tooltip";
		}
		System.Action pick = () => Set( value, true );
		cell.AddEventListener( "onclick", pick );
		_values.Add( value );
		_cells.Add( cell );
		Show();
		return cell;
	}

	public void Set( string value, bool notify )
	{
		var changed = value != Value;
		Value = value;
		Show();
		var told = Changed;
		if ( notify && changed && told is not null ) told( value );
	}

	void Show()
	{
		var index = _values.IndexOf( Value );
		for ( int i = 0; i < _cells.Count; i++ ) _cells[i].SetClass( "active", i == index );
		if ( index == _shownIndex ) return;
		_shownIndex = index;
		_underline.SetClass( "shown", index >= 0 );
	}

	// The line follows the picked cell's content as laid out (its text, and its icon when it has one): measured every
	// frame, set only when it moved (a new pick, a resize, a font that just loaded)
	public override void Tick()
	{
		base.Tick();
		if ( _shownIndex < 0 || _shownIndex >= _cells.Count ) return;
		var cell = _cells[_shownIndex];
		if ( cell.ChildrenCount == 0 ) return;
		var scale = ScaleFromScreen;
		var first = cell.GetChild( 0, false ).Box.Rect;
		var last = cell.GetChild( cell.ChildrenCount - 1, false ).Box.Rect;
		if ( last.Width <= 0f ) return;
		var left = MathF.Round( (first.Left - Box.Rect.Left) * scale );
		var width = MathF.Round( (last.Right - first.Left) * scale );
		if ( left == _lineLeft && width == _lineWidth ) return;
		_lineLeft = left;
		_lineWidth = width;
		_underline.Style.Left = Sandbox.UI.Length.Pixels( left );
		_underline.Style.Width = Sandbox.UI.Length.Pixels( width );
	}
}
