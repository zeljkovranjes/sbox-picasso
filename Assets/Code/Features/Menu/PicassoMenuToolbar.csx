/// <summary>
/// The sections in a column on the left side of the screen, centred top to bottom, in four captioned groups in the
/// order a player works (Character: choose a body, shape it, dress it, paint it, add effects; Gear; Play, with History:
/// what Picasso changed and the way back to your original character; Share), with
/// the menu's own tools under them (code, theme, settings). Clicking a section (or its number key) picks it and opens
/// its page; clicking the picked one again folds it away. Nothing is picked when the menu opens. A 1px indicator slides
/// beside the picked section from wherever it was. Until the first section is ever picked, a help line above the rail
/// says where to start (remembered as <c>menu/started</c>).
/// </summary>
public sealed class PicassoMenuToolbar : Sandbox.UI.Panel
{
	// The sections, top to bottom, and each one's icon (Assets/ui/badges/<name>.svg, or a whole path: Scenes and History
	// have no badge of their own yet and show an action icon)
	string[] _sections = new string[] { "models", "customize", "dresser", "paint", "effects", "weapons", "viewmodel", "poses", "scenes", "loadouts", "history", "workshop", "server" };
	string[] _titles = new string[] { "Models", "Customize", "Dresser", "Paint", "Effects", "Weapons", "View model", "Poses", "Scenes", "Loadouts", "History", "Workshop", "Server" };
	string[] _badges = new string[] { "models", "customize", "dresser", "paint", "effects", "weapons", "viewmodel", "poses", "/ui/actions/prop.svg", "loadouts", "/ui/actions/paint-history.svg", "workshop", "server" };

	// The groups' captions and the index of each group's first section
	string[] _groups = new string[] { "Character", "Gear", "Play", "Share" };
	int[] _groupStarts = new int[] { 0, 5, 7, 11 };

	// A section row's height in px, as in PicassoMenu.scss (.picasso-button); the indicator steps by it
	const float RowHeight = 48f;
	// A group caption's height in px, as in PicassoMenu.scss (.toolbar-group-caption); one stands above each group
	const float CaptionHeight = 32f;

	const string StartedKey = "menu/started";

	List<PicassoMenuButton> _buttons = new List<PicassoMenuButton>();
	Sandbox.UI.Panel _column;
	Sandbox.UI.Panel _marker;
	Sandbox.UI.Label _help;
	System.Action<string> _picked;
	int _pick = -1;

	/// <summary>The menu's own tools under the sections (code, theme, settings).</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <param name="picked">Told the picked section's name, or "" when none is.</param>
	public PicassoMenuToolbar( System.Action<string> picked )
	{
		_picked = picked;
		AddClass( "toolbar" );

		_column = AddChild<Sandbox.UI.Panel>( "toolbar-sections" );
		_marker = _column.AddChild<Sandbox.UI.Panel>( "toolbar-marker" );
		if ( !PicassoUiMemory.GetFlag( StartedKey, false ) )
		{
			_help = _column.AddChild( new Sandbox.UI.Label( "Pick a section, or click your character" ) );
			_help.AddClass( "toolbar-help" );
		}

		for ( int g = 0; g < _groups.Length; g++ )
		{
			var group = _column.AddChild<Sandbox.UI.Panel>( "toolbar-group" );
			var caption = group.AddChild<Sandbox.UI.Panel>( "toolbar-group-caption" );
			caption.AddChild( new Sandbox.UI.Label( _groups[g] ) ).AddClass( "toolbar-group-name" );
			caption.AddChild<Sandbox.UI.Panel>( "toolbar-group-line" );

			var end = g + 1 < _groups.Length ? _groupStarts[g + 1] : _sections.Length;
			for ( int i = _groupStarts[g]; i < end; i++ )
			{
				var index = i;
				var button = group.AddChild( new PicassoMenuButton( _badges[i], _titles[i], KeyOf( i ) ) );
				// Past the tenth there is no number key: say where else to find it
				if ( KeyOf( i ) == "" ) button.Tooltip = _titles[i] + " (no number key, Ctrl+K finds it)";
				System.Action click = () => Pick( index == _pick ? -1 : index );
				button.AddEventListener( "onclick", click );
				_buttons.Add( button );
			}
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

	/// <summary>The name of the section at <paramref name="index"/>, in rail order.</summary>
	public string SectionAt( int index ) => _sections[index];

	/// <summary>The title of the section at <paramref name="index"/>, in rail order.</summary>
	public string TitleAt( int index ) => _titles[index];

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

	// The group holding the section at index
	int GroupOf( int index )
	{
		var group = 0;
		for ( int g = 1; g < _groupStarts.Length; g++ ) if ( index >= _groupStarts[g] ) group = g;
		return group;
	}

	void Pick( int index )
	{
		_pick = index;
		for ( int i = 0; i < _buttons.Count; i++ ) _buttons[i].SetClass( "selected", i == index );
		_marker.SetClass( "shown", index >= 0 );
		if ( index >= 0 ) _marker.Style.Top = Sandbox.UI.Length.Pixels( index * RowHeight + (GroupOf( index ) + 1) * CaptionHeight );
		// The first section ever picked: the player has found the way in, the help line goes for good
		if ( index >= 0 && _help is not null )
		{
			PicassoUiMemory.SetFlag( StartedKey, true );
			_help.Delete();
			_help = null;
		}
		_picked( index < 0 ? "" : _sections[index] );
	}
}
