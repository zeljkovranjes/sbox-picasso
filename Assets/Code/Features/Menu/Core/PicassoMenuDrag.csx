/// <summary>
/// What a middle-mouse drag does, picked by the keys held when it starts, as in Blender.
/// </summary>
public enum PicassoMenuDrag
{
	/// <summary>No drag.</summary>
	None,

	/// <summary>Middle mouse: turn round your character.</summary>
	Turn,

	/// <summary>Shift + middle mouse: slide the view.</summary>
	Slide,

	/// <summary>Ctrl + middle mouse: move nearer or further.</summary>
	Zoom
}
