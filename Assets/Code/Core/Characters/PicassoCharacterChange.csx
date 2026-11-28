/// <summary>
/// What happened to the character (or the first-person view) since it was last looked at (see
/// <see cref="PicassoCharacterSwitch"/>).
/// </summary>
public enum PicassoCharacterChange
{
	/// <summary>Nothing.</summary>
	None,
	/// <summary>The first body (or view) seen.</summary>
	First,
	/// <summary>The same model on a new object: a respawn (a new weapon's view model, for the view).</summary>
	Respawn,
	/// <summary>Another model: on the same object or a new one.</summary>
	Switch,
	/// <summary>Something else rewrote the object (clothing, materials, body groups, skin, tint): put ours on again.</summary>
	Redress,
	/// <summary>No body (or view) any more: dead, or nothing held.</summary>
	Gone
}
