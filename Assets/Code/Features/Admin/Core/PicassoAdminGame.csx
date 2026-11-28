/// <summary>A mounted game the Models tab lists, to turn its models off or on: its mount ident ("hl2"), title and logo (a URL or texture path, "" for none). Plain data.</summary>
public sealed class PicassoAdminGame
{
	public string Ident { get; set; } = "";
	public string Title { get; set; } = "";
	public string Logo { get; set; } = "";
}
