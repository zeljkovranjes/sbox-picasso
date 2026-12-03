/// <summary>
/// The body of the finish popover (<see cref="PicassoFinishPanel.OpenPopover"/>): it builds the editor on its first tick
/// rather than when the popover is opened. The editor's material ball is a scene of its own, and making a scene inside
/// the code that opened the popover fails where that code is itself a script run (a QA probe: "A script cannot compile
/// recursively", 2026-12-03); on its own tick it is the game's frame that builds it. The popover shows its title bar for
/// that one frame.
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
		Editor = AddChild( PicassoFinishPanel.ForCode( _code, _changed ) );
	}
}
