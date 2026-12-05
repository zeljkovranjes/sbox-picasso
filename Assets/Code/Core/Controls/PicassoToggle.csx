/// <summary>
/// An on/off switch that reads at a glance: off, a 34×18 outlined track with a grey knob at the left; on, the track filled
/// solid white (black in light) with a dark knob at the right. The knob slides in 200ms; hover and focus draw a hairline
/// ring round it. Put it in a <see cref="PicassoPropertyRow"/>: clicking anywhere on the row, its label included, flips
/// it. It takes the keyboard when clicked; Space or Enter flips it then.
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
		var track = AddChild<Sandbox.UI.Panel>( "track" );
		track.AddChild<Sandbox.UI.Panel>( "knob" );
		track.AddChild<Sandbox.UI.Panel>( "ring" );
		AcceptsFocus = true;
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
		Focus();
		Flip();
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		var button = e.Button.ToLowerInvariant();
		if ( button == "space" || button == "enter" )
		{
			e.StopPropagation();
			Flip();
			return;
		}
		base.OnButtonTyped( e );
	}
}
