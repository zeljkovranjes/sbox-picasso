/// <summary>
/// The sections in a column on the left side of the screen, centred top to bottom, with the menu's own tools under
/// them (code, theme, settings). Clicking a section (or its number key) picks it and opens its page; clicking the
/// picked one again folds it away. Nothing is picked when the menu opens. A 1px indicator slides beside the picked
/// section from wherever it was.
/// </summary>
public sealed class PicassoMenuToolbar : Sandbox.UI.Panel
{
	// The sections, top to bottom; each icon is Assets/ui/badges/<section>.svg
	string[] _sections = new string[] { "paint", "dresser", "customize", "effects", "weapons", "viewmodel", "workshop", "server", "loadouts", "models", "poses" };
	string[] _titles = new string[] { "Paint", "Dresser", "Customize", "Effects", "Weapons", "View model", "Workshop", "Server", "Loadouts", "Models", "Poses" };

	// A section row's height in px, as in PicassoMenu.scss (.picasso-button); the indicator steps by it
	const float RowHeight = 48f;

	List<PicassoMenuButton> _buttons = new List<PicassoMenuButton>();
	Sandbox.UI.Panel _column;
	Sandbox.UI.Panel _marker;
	System.Action<string> _picked;
	int _pick = -1;

	/// <summary>The menu's own tools under the sections (code, theme, settings).</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <param name="picked">Told the picked section's name , or "" when none is.</param>
	public PicassoMenuToolbar( System.Action<string> picked )
	{
		_picked = picked;
		AddClass( "toolbar" );

		_column = AddChild<Sandbox.UI.Panel>( "toolbar-sections" );
		_marker = _column.AddChild<Sandbox.UI.Panel>( "toolbar-marker" );
		for ( int i = 0; i < _sections.Length; i++ )
		{
			var index = i;
			var button = _column.AddChild( new PicassoMenuButton( _sections[i], _titles[i], KeyOf( i ) ) );
			System.Action click = () => Pick( index == _pick ? -1 : index );
			button.AddEventListener( "onclick", click );
			_buttons.Add( button );
		}
		Tools = AddChild<Sandbox.UI.Panel>( "toolbar-tools" );
	}

	/// <summary>The number key of the section at <paramref name="index"/>: "1" to "9", then "0" for the tenth, "" past it.</summary>
	public static string KeyOf( int index ) => index < 9 ? (index + 1).ToString() : index == 9 ? "0" : "";

	/// <summary>Whether a section is picked.</summary>
	public bool HasPick => _pick >= 0;

	/// <summary>The picked section's name, "" for none.</summary>
	public string Picked => _pick >= 0 ? _sections[_pick] : "";

	/// <summary>How many sections there are (number keys 1 to this).</summary>
	public int Count => _sections.Length;

	/// <summary>Folds the picked section away.</summary>
	public void Unpick()
	{
		Pick( -1 );
	}

	/// <summary>Picks a section by its name (nothing for an unknown one).</summary>
	public void PickSection( string name )
	{
		var index = -1;
		for ( int i = 0; i < _sections.Length; i++ ) if ( _sections[i] == name ) index = i;
		if ( index >= 0 && index != _pick ) Pick( index );
	}

	/// <summary>Picks the section of number key <paramref name="number"/> (1 …), or folds it when it is picked.</summary>
	public void PickNumber( int number )
	{
		var index = number - 1;
		if ( index < 0 || index >= _sections.Length ) return;
		Pick( index == _pick ? -1 : index );
	}

	void Pick( int index )
	{
		_pick = index;
		for ( int i = 0; i < _buttons.Count; i++ ) _buttons[i].SetClass( "selected", i == index );
		_marker.SetClass( "shown", index >= 0 );
		if ( index >= 0 ) _marker.Style.Top = Sandbox.UI.Length.Pixels( index * RowHeight );
		_picked( index < 0 ? "" : _sections[index] );
	}
}
