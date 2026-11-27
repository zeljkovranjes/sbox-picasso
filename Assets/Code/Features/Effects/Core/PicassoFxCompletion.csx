/// <summary>One suggestion in the code editor's completion list (<see cref="PicassoFxCompleter"/>).</summary>
public sealed class PicassoFxCompletion
{
	/// <summary>What the list shows and what is typed in for the word being written.</summary>
	public string Label { get; set; } = "";
	public string Insert { get; set; } = "";
	/// <summary>Beside the label: its signature or declaration, short.</summary>
	public string Detail { get; set; } = "";
	/// <summary>Under the list while picked: what it does.</summary>
	public string Summary { get; set; } = "";
	/// <summary>A <see cref="PicassoFxDoc"/> kind (KindFunction, ...), or -1 for one of the script's own names.</summary>
	public int Kind { get; set; }
	/// <summary>The reference entry, for F1 and "More".</summary>
	public string Key { get; set; } = "";
}
