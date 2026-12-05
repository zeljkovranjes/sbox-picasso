/// <summary>
/// The History window (a <see cref="PicassoWindow"/> in the menu's window host, kept in
/// <c>picasso/history-window.json</c>), opened by the History icon in the rail's tools beside the inbox, whatever
/// section is open: everything Picasso changed on your character compared with your original one, in
/// two panels side by side.
/// - Areas (left): one line per part that has changes (Model, Look, Body paint, Dresser, Effects, Weapons, Stickers) with
///   how many; click one to see its changes. The picked area is remembered (<see cref="PicassoUiMemory"/>,
///   <see cref="AreaMemory"/>); while it has nothing, the one showing stays, else the first area with changes.
/// - Changes (right): the picked area's title and count over its changes, a row each naming the change in game terms
///   with a Reset at its end that puts back that one thing only (double-clicking its name does the same).
/// Foot: how many changes in all, and Clear everything (primary) for your original character in one step. Every reset
/// has Undo in its toast. Nothing changed: one line says so instead of the panels.
/// The lists are made again a moment after a change settles (<see cref="ListAfterSeconds"/>), never per frame; while a
/// reset is applying and for a second after, every button waits (<see cref="PicassoHistorySystem.Ready"/>).
/// </summary>
public sealed class PicassoHistoryPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/History/PicassoHistory.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/history-window.json";
	/// <summary>The remembered area's key in <see cref="PicassoUiMemory"/>.</summary>
	public const string AreaMemory = "history/area";
	/// <summary>How long after the last change the list is made again (seconds).</summary>
	public const float ListAfterSeconds = 0.25f;

	PicassoHistorySystem _system;
	PicassoWindow _window;
	Sandbox.UI.Panel _split;
	Sandbox.UI.Panel _areas;
	Sandbox.UI.Label _areaTitle;
	Sandbox.UI.Label _areaCount;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Label _count;
	PicassoButton _clear;
	List<PicassoButton> _resets = new List<PicassoButton>();
	List<PicassoHistoryChange> _changes = new List<PicassoHistoryChange>();
	List<Sandbox.UI.Panel> _areaLines = new List<Sandbox.UI.Panel>();
	List<string> _areaKeys = new List<string>();
	string _area = "";
	int _shown;
	int _stampSeen;
	float _listAt = -1f;
	bool _readyShown;

	public PicassoHistoryPage( Scene scene )
	{
		_system = scene.GetSystem<PicassoHistorySystem>();
		StyleSheet.Load( ControlsPath );
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-history-host" );

		_window = AddChild( new PicassoWindow( "History", WindowPath, 520f, 360f, 640f, 520f, true ) );
		_window.AddClass( "picasso-history" );
		System.Action close = () =>
		{
			var closed = Closed;
			if ( closed is not null ) closed();
			else Delete( true );
		};
		_window.AddClose( close );
		_window.Body.AddClass( "flush" );

		_split = _window.Body.AddChild<Sandbox.UI.Panel>( "history-split" );
		_areas = _split.AddChild<Sandbox.UI.Panel>( "history-areas picasso-scroll" );
		var changes = _split.AddChild<Sandbox.UI.Panel>( "history-changes" );
		var head = changes.AddChild<Sandbox.UI.Panel>( "history-head" );
		_areaTitle = head.AddChild( new Sandbox.UI.Label( "" ) );
		_areaTitle.AddClass( "history-title" );
		PicassoText.Clip( _areaTitle );
		_areaCount = head.AddChild( new Sandbox.UI.Label( "" ) );
		_areaCount.AddClass( "history-area-count" );
		_list = changes.AddChild<Sandbox.UI.Panel>( "history-list picasso-scroll" );

		_empty = _window.Body.AddChild( new Sandbox.UI.Label( PicassoHistoryWords.Empty ) );
		_empty.AddClass( "history-empty" );

		var foot = _window.Footer.AddChild<Sandbox.UI.Panel>( "history-foot" );
		_count = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "history-count" );
		foot.AddChild<Sandbox.UI.Panel>( "history-spacer" );
		System.Action clear = ClearEverything;
		_clear = foot.AddChild( new PicassoButton( "Clear everything", "primary", clear ) );
		_clear.Tooltip = "Your own player model, and everything here put back as it was originally, in one step (Undo in the toast)";

		_area = PicassoUiMemory.Get( AreaMemory, "" );
		_readyShown = _system is not null && _system.Ready;
		if ( _system is not null ) _stampSeen = _system.Stamp();
		List();
	}

	/// <summary>Told when its close icon is clicked (the menu closes it and unmarks its icon); null: it deletes itself.</summary>
	public System.Action Closed { get; set; }

	/// <summary>How many changes there are in all (checks).</summary>
	public int Shown => _shown;

	/// <summary>The area whose changes show (a part key of <see cref="PicassoHistoryWords.Sections"/>, "" for none).</summary>
	public string Area => _area;

	/// <summary>The window: the menu's mouse is the page's over it.</summary>
	public PicassoWindow Window => _window;

	/// <summary>Escape: nothing to go back from inside.</summary>
	public bool Back() => false;

	public override void Tick()
	{
		base.Tick();
		if ( _system is null ) return;
		var now = RealTime.Now;
		var stamp = _system.Stamp();
		if ( stamp != _stampSeen )
		{
			_stampSeen = stamp;
			_listAt = now + ListAfterSeconds;
		}
		if ( _listAt >= 0f && now >= _listAt )
		{
			_listAt = -1f;
			List();
		}
		var ready = _system.Ready;
		if ( ready != _readyShown )
		{
			_readyShown = ready;
			Enable();
		}
	}

	// The changes now: the areas that have any, then the picked area's rows
	void List()
	{
		_changes = _system is null ? new List<PicassoHistoryChange>() : _system.Differences();
		_shown = _changes.Count;
		_count.Text = _shown == 0 ? "" : PicassoHistoryWords.Count( _shown, "change", "changes" );
		_split.SetClass( "hidden", _shown == 0 );
		_empty.SetClass( "hidden", _shown > 0 );

		_areas.DeleteChildren( true );
		_areaLines.Clear();
		_areaKeys.Clear();
		var remembered = PicassoUiMemory.Get( AreaMemory, "" );
		var first = "";
		var hasRemembered = false;
		var hasShown = false;
		foreach ( var section in PicassoHistoryWords.Sections() )
		{
			var count = CountIn( section );
			if ( count == 0 ) continue;
			if ( first == "" ) first = section;
			if ( section == remembered ) hasRemembered = true;
			if ( section == _area ) hasShown = true;
			AreaLine( section, count );
		}
		// The area you last picked when it has changes (again), else the one showing, else the first with changes
		_area = hasRemembered ? remembered : hasShown ? _area : first;
		ShowArea();
	}

	int CountIn( string section )
	{
		var count = 0;
		foreach ( var change in _changes )
			if ( PicassoHistoryWords.SectionOf( change.Part ) == section ) count++;
		return count;
	}

	void AreaLine( string section, int count )
	{
		var line = _areas.AddChild<Sandbox.UI.Panel>( "history-area" );
		_areaLines.Add( line );
		_areaKeys.Add( section );
		line.AddChild<Sandbox.UI.Panel>( "history-area-mark" );
		var name = line.AddChild( new Sandbox.UI.Label( PicassoHistoryWords.Title( section ) ) );
		name.AddClass( "history-area-name" );
		PicassoText.Clip( name );
		line.AddChild( new Sandbox.UI.Label( count.ToString() ) ).AddClass( "history-area-number" );
		var picked = section;
		System.Action pick = () => Pick( picked );
		line.AddEventListener( "onclick", pick );
	}

	void Pick( string section )
	{
		if ( section == _area ) return;
		_area = section;
		PicassoUiMemory.Set( AreaMemory, section );
		ShowArea();
	}

	// The picked area: its line marked on the left, its title, count and rows on the right
	void ShowArea()
	{
		for ( var i = 0; i < _areaLines.Count; i++ ) _areaLines[i].SetClass( "picked", _areaKeys[i] == _area );

		_list.DeleteChildren( true );
		_resets.Clear();
		var count = 0;
		foreach ( var change in _changes )
		{
			if ( PicassoHistoryWords.SectionOf( change.Part ) != _area ) continue;
			count++;
			var row = _list.AddChild( new PicassoPropertyRow( change.Name, "history" ) );
			row.AddClass( "history-row" );
			var picked = change;
			System.Action reset = () => Reset( picked );
			row.ResetWith = reset;
			var button = new PicassoButton( "Reset", "ghost", reset );
			button.Tooltip = "Put back only this, as it was originally (Undo in the toast)";
			row.AddControl( button );
			_resets.Add( button );
		}
		_areaTitle.Text = PicassoHistoryWords.Title( _area );
		_areaCount.Text = count == 0 ? "" : PicassoHistoryWords.Count( count, "change", "changes" );
		Enable();
	}

	// Every button waits while a reset applies
	void Enable()
	{
		var ready = _system is not null && _system.Ready;
		foreach ( var button in _resets ) button.SetEnabled( ready, PicassoHistoryWords.Wait );
		_clear.SetEnabled( ready && _shown > 0, ready ? PicassoHistoryWords.Empty : PicassoHistoryWords.Wait );
	}

	void Reset( PicassoHistoryChange change )
	{
		if ( _system is not null && _system.Reset( change, this ) ) Enable();
	}

	void ClearEverything()
	{
		if ( _system is not null && _system.ClearEverything( this ) ) Enable();
	}
}
