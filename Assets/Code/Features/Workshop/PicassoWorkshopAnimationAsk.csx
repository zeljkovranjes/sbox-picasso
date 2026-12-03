/// <summary>What the Workshop hands Animations (<see cref="PicassoWorkshopAnimationHooks"/>): a share's code and its name. One object, since scripts may only use one-argument delegates.</summary>
public sealed class PicassoWorkshopAnimationAsk
{
	/// <summary>The animation's code (first line <c>Animation "Name"</c>).</summary>
	public string Code { get; set; } = "";

	/// <summary>The share's name ("" to keep the code's own).</summary>
	public string Name { get; set; } = "";

	public static PicassoWorkshopAnimationAsk Of( string code, string name )
	{
		var ask = new PicassoWorkshopAnimationAsk();
		ask.Code = code ?? "";
		ask.Name = name ?? "";
		return ask;
	}
}
