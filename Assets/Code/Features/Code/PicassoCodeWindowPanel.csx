/// <summary>
/// A code window the menu hosts over its 3D view (the IDE's floating window in document mode): appearance code
/// (<see cref="PicassoAppearanceCodePanel"/>) or a weapon skin (<see cref="PicassoSkinCodePanel"/>). The menu holds one
/// at a time and asks it where the mouse belongs, how far to shift your character beside it, and to go back on Escape
/// or when you leave. Breen can't load a class derived from a script class whose members name script types, so this
/// base names only engine types.
/// </summary>
public class PicassoCodeWindowPanel : Sandbox.UI.Panel
{
	/// <summary>Told once when it has closed (saved or put back).</summary>
	public System.Action Finished { get; set; }

	/// <summary>Whether the mouse is over the window (the camera leaves it alone then).</summary>
	public virtual bool Hovered => false;

	/// <summary>The panel the mouse belongs to: the window (its reference pane included).</summary>
	public virtual Sandbox.UI.Panel MouseOwner => this;

	/// <summary>
	/// How far (screen pixels) the menu shifts your character from the screen's middle: into the middle of the wider
	/// free side beside the window, from <paramref name="from"/> (the right of the menu's buttons) on a screen
	/// <paramref name="width"/> pixels wide.
	/// </summary>
	public virtual float CharacterShift( float from, float width ) => 0f;

	/// <summary>Escape: closes the window's innermost part, else goes back. True when it used the key.</summary>
	public virtual bool Back() => false;

	/// <summary>Goes back: closes, putting back what isn't saved.</summary>
	public virtual void GoBack()
	{
	}
}
