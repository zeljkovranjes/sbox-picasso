/// <summary>One saved version of an effect (<see cref="PicassoEffectHistory"/>): its name and script as saved, and when.</summary>
public sealed class PicassoEffectVersion
{
	public string Name { get; set; } = "";
	public string Source { get; set; } = "";
	/// <summary>When it was saved, as the page shows it ("3 Dec 14:02").</summary>
	public string When { get; set; } = "";
}
