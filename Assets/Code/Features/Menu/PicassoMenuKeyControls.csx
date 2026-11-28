/// <summary>
/// Menu settings' "Menu key" row: the key's field (click it or Change, then press a key), Change and Unbind, and
/// under the name what else the key does. Its own stylesheet, <c>PicassoMenuKey.scss</c>.
/// </summary>
public sealed class PicassoMenuKeyControls : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Menu/PicassoMenuKey.scss";
	const string WaitingHint = "Escape cancels, Backspace unbinds";

	PicassoPropertyRow _row;
	PicassoMenuKeyField _field;
	PicassoButton _unbind;
	bool _waitingShown;

	/// <summary>The controls of <paramref name="row"/> (which the caller adds them to).</summary>
	public PicassoMenuKeyControls( PicassoPropertyRow row )
	{
		_row = row;
		AddClass( "picasso-menu-key" );
		StyleSheet.Load( StyleSheetPath );
		row.AddClass( "menu-key-row" );

		_field = AddChild( new PicassoMenuKeyField() );
		System.Action changed = ShowState;
		_field.KeyChanged = changed;
		System.Action change = () => _field.Begin();
		AddChild( new PicassoButton( "Change", "secondary", change ) );
		System.Action unbind = Unbind;
		_unbind = AddChild( new PicassoButton( "Unbind", "ghost", unbind ) );
		ShowState();
	}

	void Unbind()
	{
		PicassoMenuKeyBinding.Set( "" );
		_field.Reread();
		ShowState();
	}

	void ShowState()
	{
		var bound = PicassoMenuKeyBinding.IsBound();
		_unbind.SetEnabled( bound, "Already unbound" );
		if ( _field.IsWaiting )
		{
			_row.SetHint( WaitingHint );
			return;
		}
		var conflicts = PicassoMenuKeyBinding.Conflicts( PicassoMenuKeyBinding.Key() );
		_row.SetHint( conflicts != "" ? conflicts
			: bound ? "Opens and closes this menu"
			: "No key: Sandbox's C menu opens it" );
		_row.SetClass( "warned", conflicts != "" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _field.IsWaiting == _waitingShown ) return;
		_waitingShown = _field.IsWaiting;
		ShowState();
	}
}
