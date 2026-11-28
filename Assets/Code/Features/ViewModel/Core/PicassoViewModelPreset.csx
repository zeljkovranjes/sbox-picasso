/// <summary>One stock view model preset: its name, a sentence about it, and its settings.</summary>
public sealed class PicassoViewModelPreset
{
	public string Name { get; set; } = "";
	public string Summary { get; set; } = "";
	public PicassoViewModelSettings Settings { get; set; } = new PicassoViewModelSettings();
}
