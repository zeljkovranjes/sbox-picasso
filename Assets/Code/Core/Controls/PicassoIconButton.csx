/// <summary>
/// An icon button: a 32×32 hit area holding a 16px icon (<c>/ui/actions/&lt;icon&gt;.svg</c>, white, tinted by the
/// theme), with a tooltip naming it and its shortcut. States: rest (60%), hover (full), pressed (1px down), active
/// (full with a 1px line under it, for a toggle), disabled (25%, the tooltip says why).
/// </summary>
public sealed class PicassoIconButton : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _icon;
	string _name;
	string _shortcut;
	System.Action _action;
	bool _enabled = true;

	/// <param name="icon">The file name in Assets/ui/actions, without ".svg".</param>
	/// <param name="name">What it does, for the tooltip ("Undo").</param>
	/// <param name="shortcut">Its key ("Ctrl+Z"), or "" for none.</param>
	public PicassoIconButton( string icon, string name, string shortcut, System.Action action )
	{
		_name = name;
		_shortcut = shortcut;
		_action = action;
		AddClass( "picasso-icon-button" );
		_icon = AddChild<Sandbox.UI.Panel>( "picasso-icon" );
		SetIcon( icon );
		TooltipClass = "picasso-tooltip";
		ShowTip( "" );
	}

	public void SetIcon( string icon )
	{
		_icon.Style.SetBackgroundImage( PicassoIcons.Path( icon ) );
	}

	/// <summary>A toggle's state: the icon at full strength with a line under it.</summary>
	public bool Active
	{
		get => HasClass( "active" );
		set => SetClass( "active", value );
	}

	/// <summary>Enables it, or disables it with the reason shown in its tooltip.</summary>
	public void SetEnabled( bool enabled, string reason )
	{
		_enabled = enabled;
		SetClass( "disabled", !enabled );
		ShowTip( enabled ? "" : reason );
	}

	/// <summary>Renames it (a toggle whose action changes: "Light theme" / "Dark theme").</summary>
	public void Rename( string name )
	{
		_name = name;
		ShowTip( "" );
	}

	void ShowTip( string reason )
	{
		var tip = _shortcut != "" ? _name + " (" + _shortcut + ")" : _name;
		Tooltip = reason != "" ? tip + "\n" + reason : tip;
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		e.StopPropagation();
		if ( _enabled && _action is not null ) _action();
	}
}
