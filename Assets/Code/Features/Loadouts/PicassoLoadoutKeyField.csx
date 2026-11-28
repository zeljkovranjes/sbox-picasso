/// <summary>
/// The quick-switch key's field (as the menu key's, <see cref="PicassoMenuKeyField"/>): shows the key ("G",
/// "Unbound"); clicked, it waits for one: Escape gives up, Backspace or Delete unbinds, any other key becomes the
/// quick-switch key unless it is the menu key (<see cref="Refused"/> is told why).
/// </summary>
public sealed class PicassoLoadoutKeyField : Sandbox.UI.TextEntry
{
	const string Waiting = "Press a key";

	bool _waiting;
	string _shown = "";

	/// <summary>Told why a key wasn't taken, or "" when one was.</summary>
	public System.Action<string> Refused { get; set; }

	public PicassoLoadoutKeyField()
	{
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
		var key = PicassoLoadoutSystem.QuickSwitchKey();
		var text = _waiting ? Waiting : key == "" ? "Unbound" : PicassoMenuKeyName.Label( key );
		if ( text == _shown ) return;
		_shown = text;
		Text = text;
	}

	// Every key is the answer, none of them text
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
		var why = PicassoLoadoutSystem.SetQuickSwitchKey( PicassoMenuKeyName.Unbinds( button ) ? "" : button );
		Blur();
		_waiting = false;
		SetClass( "waiting", false );
		ShowKey();
		var refused = Refused;
		if ( refused is not null ) refused( why );
	}

	// Escape gives up waiting here, without closing the page or menu around it
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		e.StopPropagation();
		Blur();
	}

	public override void OnKeyTyped( char k )
	{
	}

	public override void OnPaste( string text )
	{
	}
}
