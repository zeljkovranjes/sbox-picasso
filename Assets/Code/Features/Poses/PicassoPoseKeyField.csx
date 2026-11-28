/// <summary>
/// A key field for the emote wheel and photo mode (as the loadouts' quick-switch field): shows the key or "Unbound";
/// clicked, it waits for one: Escape gives up, Backspace or Delete unbinds, any other key is taken.
/// </summary>
public sealed class PicassoPoseKeyField : Sandbox.UI.TextEntry
{
	const string Waiting = "Press a key";

	System.Func<string> _now;
	System.Action<string> _set;
	bool _waiting;
	string _shown = "";

	public PicassoPoseKeyField( System.Func<string> now, System.Action<string> set )
	{
		_now = now;
		_set = set;
		AddClass( "picasso-key-field" );
		Tooltip = "Click, then press a key. Escape cancels; Backspace unbinds.";
		ShowKey();
	}

	public override void Tick()
	{
		base.Tick();
		if ( HasFocus == _waiting ) return;
		_waiting = HasFocus;
		SetClass( "waiting", _waiting );
		ShowKey();
	}

	void ShowKey()
	{
		var now = _now;
		var key = now();
		var text = _waiting ? Waiting : key == "" ? "Unbound" : PicassoMenuKeyName.Label( key );
		if ( text == _shown ) return;
		_shown = text;
		Text = text;
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		e.StopPropagation = true;
		if ( !_waiting ) return;
		var button = e.Button;
		if ( PicassoMenuKeyName.Cancels( button ) )
		{
			Blur();
			return;
		}
		var set = _set;
		set( PicassoMenuKeyName.Unbinds( button ) ? "" : button );
		Blur();
		_waiting = false;
		SetClass( "waiting", false );
		ShowKey();
	}
}
