/// <summary>
/// An on/off switch (40×22, an 18px knob): off, a quiet track; on, a gold track with an ink knob. A disabled one is
/// dimmed and says why in its tooltip. Clicking it tells <see cref="Changed"/> the new state.
/// </summary>
public sealed class PicassoAdminSwitch : Sandbox.UI.Panel
{
	public PicassoAdminSwitch()
	{
		AddClass( "admin-switch" );
		AddChild<Sandbox.UI.Panel>( "knob" );
		System.Action click = Flip;
		AddEventListener( "onclick", click );
	}

	public bool On { get; private set; }

	/// <summary>Why it can't be changed now ("" when it can): shown dimmed with this as its tooltip.</summary>
	public string Disabled { get; private set; } = "";

	/// <summary>Called with the new state when it is clicked.</summary>
	public System.Action<bool> Changed { get; set; }

	/// <summary>Shows <paramref name="on"/> without telling anyone.</summary>
	public void Set( bool on )
	{
		On = on;
		SetClass( "on", on );
	}

	public void Disable( string reason )
	{
		Disabled = reason ?? "";
		SetClass( "disabled", Disabled != "" );
		Tooltip = Disabled;
	}

	void Flip()
	{
		if ( Disabled != "" ) return;
		Set( !On );
		var changed = Changed;
		if ( changed is not null ) changed( On );
	}
}
