/// <summary>
/// A text button, 52px high, its label in capitals. Kinds (the class it takes):
/// - "primary": gold fill, ink text, a clipped corner bottom right; one per view, bottom right;
/// - "secondary": a fine border, cream text;
/// - "ghost": text only, an underline grows from the left on hover;
/// - "destructive": a red border and red text ("danger" fills it red, in a confirm dialog only).
/// Disabled: 40% and no hover, the tooltip says why.
/// </summary>
public sealed class PicassoButton : Sandbox.UI.Panel
{
	Sandbox.UI.Label _label;
	System.Action _action;
	bool _enabled = true;

	public PicassoButton( string label, string kind, System.Action action )
	{
		_action = action;
		AddClass( "picasso-button-text" );
		AddClass( kind );
		_label = AddChild( new Sandbox.UI.Label( label ) );
		_label.AddClass( "button-label" );
		AddChild<Sandbox.UI.Panel>( "underline" );
		TooltipClass = "picasso-tooltip";
	}

	public string Text
	{
		get => _label.Text;
		set => _label.Text = value;
	}

	/// <summary>Enables it, or disables it with the reason as its tooltip.</summary>
	public void SetEnabled( bool enabled, string reason )
	{
		_enabled = enabled;
		SetClass( "disabled", !enabled );
		Tooltip = enabled ? null : reason;
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		e.StopPropagation();
		if ( _enabled && _action is not null ) _action();
	}
}
