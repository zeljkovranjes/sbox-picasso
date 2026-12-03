/// <summary>
/// Photo mode's top panel. While one of its controls has the keyboard (a slider pressed, a field typed in) the game's
/// keyboard is quiet, so the keys that bubble up here go to <see cref="Typed"/> instead (never while a text field
/// has the keyboard: those are its text). Escape reaches it as its own event.
/// </summary>
public sealed class PicassoPhotoRoot : Sandbox.UI.Panel
{
	/// <summary>Told a key typed while a control has the keyboard: its Button (lower case), Ctrl, Shift.</summary>
	public System.Action<PicassoPhotoGesture> Typed { get; set; }

	PicassoPhotoGesture _gesture = new PicassoPhotoGesture();

	public PicassoPhotoRoot()
	{
		AddClass( "picasso-photo" );
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		base.OnButtonTyped( e );
		var button = e.Button.ToLowerInvariant();
		if ( button == "escape" || Typing() ) return;
		var typed = Typed;
		if ( typed is null ) return;
		_gesture.Button = button;
		_gesture.Ctrl = e.HasCtrl;
		_gesture.Shift = e.HasShift;
		typed( _gesture );
	}

	// Whether a text field inside has the keyboard
	bool Typing()
	{
		foreach ( var panel in Descendants )
			if ( panel is Sandbox.UI.TextEntry entry && entry.HasFocus ) return true;
		return false;
	}
}
