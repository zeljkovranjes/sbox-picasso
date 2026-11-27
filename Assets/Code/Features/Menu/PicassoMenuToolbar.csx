/// <summary>
/// The section badges in a column on the left side of the screen, centred top to bottom, with the menu's own tools
/// under them (theme, settings). Clicking a badge (or its number key) picks its section and opens its page; clicking
/// the picked one again folds it away. Nothing is picked when the menu opens. A gold marker slides beside the picked
/// badge from wherever it was.
/// </summary>
public sealed class PicassoMenuToolbar : Sandbox.UI.Panel
{
	// The sections, top to bottom; each badge is Assets/ui/badges/<section>.svg
	string[] _sections = new string[] { "paint", "dresser", "customize", "effects", "weapons", "workshop", "server" };
	string[] _titles = new string[] { "Paint", "Dresser", "Customize", "Effects", "Weapons", "Workshop", "Server" };

	// Each section's accent, the colour its tile takes while picked (classes in PicassoMenu.scss)
	string[] _accents = new string[] { "red", "yellow", "blue", "yellow", "red", "sky", "blue" };

	List<PicassoMenuButton> _buttons = new List<PicassoMenuButton>();
	Sandbox.UI.Panel _column;
	Sandbox.UI.Panel _marker;
	System.Action<string> _picked;
	int _pick = -1;

	/// <summary>The menu's own tools under the badges (theme, settings).</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <param name="picked">Told the picked section's name (the badge's), or "" when none is.</param>
	public PicassoMenuToolbar( System.Action<string> picked )
	{
		_picked = picked;
		AddClass( "toolbar" );

		_column = AddChild<Sandbox.UI.Panel>( "toolbar-sections" );
		_marker = _column.AddChild<Sandbox.UI.Panel>( "toolbar-marker" );
		for ( int i = 0; i < _sections.Length; i++ )
		{
			var index = i;
			var button = _column.AddChild( new PicassoMenuButton( _sections[i], _titles[i], _accents[i], (i + 1).ToString() ) );
			System.Action click = () => Pick( index == _pick ? -1 : index );
			button.AddEventListener( "onclick", click );
			_buttons.Add( button );
		}

		Tools = AddChild<Sandbox.UI.Panel>( "toolbar-tools" );
	}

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
		if ( index >= 0 ) _marker.Style.Top = Sandbox.UI.Length.Pixels( index * 80f );
		_picked( index < 0 ? "" : _sections[index] );
	}
}
