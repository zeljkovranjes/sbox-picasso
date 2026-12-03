/// <summary>
/// One guest's edit as the owner's machine gets it: who sent it (Steam id and name), the feature's own kind of edit
/// ("stroke", "wear", "look" …), the part it touches ("" for none) and its payload (the feature's text). The feature
/// applies it as one of the owner's own edits, with the owner's caps, undo and saving.
/// </summary>
public sealed class PicassoCoEditEdit
{
	public string From { get; set; } = "";
	public string FromName { get; set; } = "";
	public string Feature { get; set; } = "";
	public string Kind { get; set; } = "";
	public string Part { get; set; } = "";
	public string Payload { get; set; } = "";
}
