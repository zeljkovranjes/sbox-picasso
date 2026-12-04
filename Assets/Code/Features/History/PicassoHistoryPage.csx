/// <summary>
/// The History window (a <see cref="PicassoWindow"/> in the menu's window host, kept in
/// <c>picasso/history-window.json</c>): everything Picasso changed on your character compared with your original one,
/// in a section per part (Model, Look, Body paint, Dresser, Effects, Weapons, Stickers). Each row names the change in
/// game terms with what it is under it, and a Reset that puts back that one thing only (double-clicking its name does
/// the same). Foot: how many changes, and Clear everything (primary) for your original character in one step. Every
/// reset has Undo in its toast. Nothing changed: one line says so.
/// The list is made again a moment after a change settles (<see cref="ListAfterSeconds"/>), never per frame; while a
/// reset is applying and for a second after, every button waits (<see cref="PicassoHistorySystem.Ready"/>).
/// </summary>
public sealed class PicassoHistoryPage : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/History/PicassoHistory.scss";
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string WindowPath = "picasso/history-window.json";
	/// <summary>How long after the last change the list is made again (seconds).</summary>
	public const float ListAfterSeconds = 0.25f;

	PicassoHistorySystem _system;
	PicassoWindow _window;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Label _count;
	PicassoButton _clear;
	List<PicassoButton> _resets = new List<PicassoButton>();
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

		_window = AddChild( new PicassoWindow( "History", WindowPath, 392f, 360f, 440f, 640f, true ) );
		_window.AddClass( "picasso-history" );
		System.Action fold = () => PicassoMenuSection.Fold( this );
		_window.AddClose( fold );

		_list = _window.Body.AddChild<Sandbox.UI.Panel>( "history-list picasso-scroll" );
		_empty = _window.Body.AddChild( new Sandbox.UI.Label( PicassoHistoryWords.Empty ) );
		_empty.AddClass( "history-empty" );

		var foot = _window.Footer.AddChild<Sandbox.UI.Panel>( "history-foot" );
		_count = foot.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "history-count" );
		foot.AddChild<Sandbox.UI.Panel>( "history-spacer" );
		System.Action clear = ClearEverything;
		_clear = foot.AddChild( new PicassoButton( "Clear everything", "primary", clear ) );
		_clear.Tooltip = "Your own player model, and everything here put back as it was originally, in one step (Undo in the toast)";

		_readyShown = _system is not null && _system.Ready;
		if ( _system is not null ) _stampSeen = _system.Stamp();
		List();
	}

	/// <summary>How many changes the list shows (checks).</summary>
	public int Shown => _shown;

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

	// The changes now, a section per part
	void List()
	{
		_list.DeleteChildren( true );
		_resets.Clear();
		var changes = _system is null ? new List<PicassoHistoryChange>() : _system.Differences();
		foreach ( var section in PicassoHistoryWords.Sections() )
		{
			PicassoPropertySection shown = null;
			foreach ( var change in changes )
			{
				if ( PicassoHistoryWords.SectionOf( change.Part ) != section ) continue;
				if ( shown is null ) shown = _list.AddChild( new PicassoPropertySection( PicassoHistoryWords.Title( section ), true ) );
				var row = shown.Add( new PicassoPropertyRow( change.Name, "history" ) );
				row.AddClass( "history-row" );
				row.SetHint( change.Detail );
				var picked = change;
				System.Action reset = () => Reset( picked );
				row.ResetWith = reset;
				var button = new PicassoButton( "Reset", "ghost", reset );
				button.Tooltip = "Put back only this, as it was originally (Undo in the toast)";
				row.AddControl( button );
				_resets.Add( button );
			}
		}
		_shown = changes.Count;
		_count.Text = _shown == 0 ? "" : PicassoHistoryWords.Count( _shown, "change", "changes" );
		_list.SetClass( "hidden", _shown == 0 );
		_empty.SetClass( "hidden", _shown > 0 );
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
