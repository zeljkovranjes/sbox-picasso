/// <summary>A share as the still hooks see it. Plain data.</summary>
public sealed class PicassoWorkshopStillAsk
{
	public string Id { get; set; } = "";
	public string Kind { get; set; } = "";
	/// <summary>The share's item (its JSON or code), fetched by the Workshop.</summary>
	public string Item { get; set; } = "";
	/// <summary>The character the share was made for ("" any): use it only if it is in your known list.</summary>
	public string MadeFor { get; set; } = "";
	/// <summary>The player's own character model now (a known body).</summary>
	public string MyModel { get; set; } = "";
}
