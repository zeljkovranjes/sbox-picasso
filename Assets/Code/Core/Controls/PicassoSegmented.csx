/// <summary>
/// A segmented control (or tabs, with the "tabs" class): a full-width row of equal 44px cells, for 2 to 5 options
/// instead of a dropdown. Inactive cells are secondary text; the active one is primary text over a 2px gold underline
/// that slides to it (250ms). An optional icon per cell. Values are strings.
/// </summary>
public sealed class PicassoSegmented : Sandbox.UI.Panel
{
	List<string> _values = new List<string>();
	List<Sandbox.UI.Panel> _cells = new List<Sandbox.UI.Panel>();
	Sandbox.UI.Panel _cellRow;
	Sandbox.UI.Panel _underline;
	int _shownIndex = -2;
	int _shownCount = -1;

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
		if ( index == _shownIndex && _cells.Count == _shownCount ) return;

		_shownIndex = index;
		_shownCount = _cells.Count;
		_underline.SetClass( "shown", index >= 0 );
		if ( index < 0 || _cells.Count == 0 ) return;

		var share = 100f / _cells.Count;
		_underline.Style.Left = Sandbox.UI.Length.Percent( share * index );
		_underline.Style.Width = Sandbox.UI.Length.Percent( share );
	}
}
