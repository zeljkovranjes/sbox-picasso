/// <summary>
/// An on/off switch: a 40×22 track with an 18px round knob. Off: the knob dim on a sunken track; on: a gold track and
/// an ink knob, 150ms. Put it in a <see cref="PicassoPropertyRow"/>; clicking anywhere on the row flips it.
/// </summary>
public sealed class PicassoToggle : Sandbox.UI.Panel
{
	/// <summary>Told the new state on every change you make.</summary>
	public System.Action<bool> Changed { get; set; }

	public bool Value { get; private set; }

	/// <summary>The state Reset puts back.</summary>
	public bool Default { get; set; }

	public PicassoToggle()
	{
		AddClass( "picasso-toggle" );
		AddChild<Sandbox.UI.Panel>( "knob" );
	}

	/// <summary>Shows a state; <paramref name="notify"/> also tells <see cref="Changed"/>.</summary>
	public void Set( bool on, bool notify )
	{
		Value = on;
		SetClass( "on", on );
		var changed = Changed;
		if ( notify && changed is not null ) changed( on );
	}

	public void Flip() => Set( !Value, true );

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		e.StopPropagation();
		Flip();
	}
}
