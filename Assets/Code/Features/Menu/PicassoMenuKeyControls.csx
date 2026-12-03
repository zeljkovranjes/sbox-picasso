/// <summary>
/// Menu settings' "Menu key" row: the key's field (click it or Change, then press a key) and Change, and under the
/// name what else the key does. There is always a key (see <see cref="PicassoMenuKeyBinding"/>). Its own stylesheet,
/// <c>PicassoMenuKey.scss</c>.
/// </summary>
public sealed class PicassoMenuKeyControls : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Menu/PicassoMenuKey.scss";
	const string WaitingHint = "Escape cancels";

	PicassoPropertyRow _row;
	PicassoMenuKeyField _field;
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
		ShowState();
	}

	void ShowState()
	{
		if ( _field.IsWaiting )
		{
			_row.SetHint( WaitingHint );
			return;
		}
		// What is wrong stays in place under the row; the plain help is the row's tooltip
		var conflicts = PicassoMenuKeyBinding.Conflicts( PicassoMenuKeyBinding.Key() );
		_row.SetHint( conflicts );
		_row.SetTip( "Opens and closes this menu" );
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
