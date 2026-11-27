/// <summary>
/// A key pressed over the menu, for a page (see <see cref="PicassoWorldInput.Key"/>): its name, lower case, and the
/// modifiers held; the page sets <see cref="Used"/> when it used it.
/// </summary>
public sealed class PicassoKey
{
	public string Button { get; set; } = "";
	public bool Shift { get; set; }
	public bool Ctrl { get; set; }
	public bool Alt { get; set; }
	public bool Used { get; set; }
}
