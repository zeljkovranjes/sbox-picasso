/// <summary>
/// The menu key's field: shows the key ("P", "Unbound"); clicked or <see cref="Begin"/>, it waits for one ("Press a
/// key…"): Escape gives up, Backspace or Delete unbinds, any other key becomes the menu key. A text field, so the key
/// pressed goes to it and never to the game, and Sandbox's menu stays up while it waits (Sandbox pins its menu while
/// a text field has the keys).
/// </summary>
public sealed class PicassoMenuKeyField : Sandbox.UI.TextEntry
{
	const string Waiting = "Press a key…";

	bool _waiting;
	string _shown = "";

	/// <summary>Called after the key changed (bound or unbound), not when waiting was given up.</summary>
	public System.Action KeyChanged { get; set; }

	public PicassoMenuKeyField()
	{
		AddClass( "picasso-key-field" );
		Tooltip = "Click, then press a key. Escape cancels; Backspace unbinds.";
		ShowKey();
	}

	public bool IsWaiting => _waiting;

	/// <summary>Waits for a key.</summary>
	public void Begin() => Focus();

	/// <summary>Shows the key again (it changed elsewhere).</summary>
	public void Reread() => ShowKey();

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
		var text = _waiting ? Waiting : PicassoMenuKeyBinding.Label();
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
		PicassoMenuKeyBinding.Set( PicassoMenuKeyName.Unbinds( button ) ? "" : button );
		Blur();
		_waiting = false;
		SetClass( "waiting", false );
		ShowKey();
		var changed = KeyChanged;
		if ( changed is not null ) changed();
	}

	// Escape gives up waiting here, without closing the window or menu around it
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
