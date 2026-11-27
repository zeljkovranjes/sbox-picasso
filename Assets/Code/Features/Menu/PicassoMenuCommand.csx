/// <summary>One row of the command palette (<see cref="PicassoMenuPalette"/>): where it goes, its key, what it does.</summary>
public sealed class PicassoMenuCommand
{
	/// <summary>Its group, shown before it: "Section", "Customize", "Code", "Menu".</summary>
	public string Group { get; set; } = "";
	public string Title { get; set; } = "";
	/// <summary>Its key ("3", "Ctrl+K"), "" for none.</summary>
	public string Keys { get; set; } = "";
	/// <summary>An action icon (/ui/actions/&lt;icon&gt;.svg), "" for none.</summary>
	public string Icon { get; set; } = "";
	public System.Action Run { get; set; }
}
