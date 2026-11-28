/// <summary>
/// A segmented control: a row of equal cells, one picked (full white with a 1px line under it, the rest at half strength). For two to five choices
/// instead of a dropdown. Values are strings; picking one tells <see cref="Changed"/>.
/// </summary>
public sealed class PicassoAdminSegments : Sandbox.UI.Panel
{
	List<string> _values = new List<string>();
	List<Sandbox.UI.Label> _cells = new List<Sandbox.UI.Label>();

	public PicassoAdminSegments()
	{
		AddClass( "admin-segments" );
	}

	public string Value { get; private set; } = "";

	public System.Action<string> Changed { get; set; }

	public void Add( string value, string label, string tooltip )
	{
		var cell = AddChild( new Sandbox.UI.Label( label ) );
		cell.AddClass( "segment" );
		cell.Tooltip = tooltip ?? "";
		System.Action pick = () => Pick( value );
		cell.AddEventListener( "onclick", pick );
		_values.Add( value );
		_cells.Add( cell );
		Show();
	}

	/// <summary>Shows <paramref name="value"/> picked without telling anyone.</summary>
	public void Set( string value )
	{
		Value = value ?? "";
		Show();
	}

	void Pick( string value )
	{
		if ( value == Value ) return;
		Set( value );
		var changed = Changed;
		if ( changed is not null ) changed( value );
	}

	void Show()
	{
		for ( int i = 0; i < _cells.Count; i++ ) _cells[i].SetClass( "picked", _values[i] == Value );
	}
}
