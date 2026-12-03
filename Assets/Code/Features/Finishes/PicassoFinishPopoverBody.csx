/// <summary>
/// The body of the finish popover (<see cref="PicassoFinishPanel.OpenPopover"/>): it builds the editor on its first tick
/// rather than when the popover is opened, so the code that opened it (a click in a host that may be rebuilding) isn't
/// held up. If building fails, the popover and its layer go at once (QA 2026-12-03: a failed build left the popover's
/// title behind at the screen's corner, outside the menu's theme); the failure still reaches the log.
/// </summary>
public sealed class PicassoFinishPopoverBody : Sandbox.UI.Panel
{
	string _code;
	System.Action<string> _changed;
	bool _built;

	public PicassoFinishPopoverBody( string code, System.Action<string> changed )
	{
		_code = code ?? "";
		_changed = changed;
	}

	/// <summary>The editor once built (null before its first tick).</summary>
	public PicassoFinishPanel Editor { get; private set; }

	public override void Tick()
	{
		base.Tick();
		if ( _built ) return;
		_built = true;
		var done = false;
		try
		{
			Editor = AddChild( PicassoFinishPanel.ForCode( _code, _changed ) );
			done = true;
		}
		finally
		{
			if ( !done ) RemovePopover();
		}
	}

	// The popover holding this body, and its layer, deleted now (no exit animation: nothing usable is on show)
	void RemovePopover()
	{
		for ( var at = Parent; at is not null; at = at.Parent )
		{
			if ( at is PicassoPopover popover )
			{
				var layer = popover.Layer;
				if ( layer is not null && layer.IsValid() ) layer.Delete( true );
				else popover.Delete( true );
				return;
			}
		}
	}
}
