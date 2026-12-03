/// <summary>
/// A change to the Effects workspace's draft from its inspector (<see cref="PicassoEffectsInspector.Changes"/>): the
/// new script and what changed (changes with the same key in a row are one undo step). A class, as scripts can only
/// take one-argument actions.
/// </summary>
public sealed class PicassoEffectsChange
{
	public string Text { get; set; } = "";
	public string Key { get; set; } = "";
}
