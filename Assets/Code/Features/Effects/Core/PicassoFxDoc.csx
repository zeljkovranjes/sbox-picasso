/// <summary>
/// One entry of the effects language's reference (<see cref="PicassoFxDocs"/>): a library name, member, input, event,
/// keyword or guide page, with what it is, how it is written, what it does and a whole small script using it.
/// </summary>
public sealed class PicassoFxDoc
{
	public const int KindGuide = 0;
	public const int KindKeyword = 1;
	public const int KindType = 2;
	public const int KindFunction = 3;
	public const int KindConstant = 4;
	public const int KindChoice = 5;
	public const int KindShape = 6;
	public const int KindProperty = 7;
	public const int KindMethod = 8;
	public const int KindInput = 9;
	public const int KindEvent = 10;

	/// <summary>How it is looked up: <c>Math.Sin</c>, <c>Sprite</c>, <c>.Size</c> for a member, <c>t</c>, <c>OnUpdate</c>, <c>if</c>.</summary>
	public string Key { get; set; } = "";
	/// <summary>The name a completion inserts: <c>Sin</c> after <c>Math.</c>, <c>Size</c> after a dot, <c>Sprite</c>.</summary>
	public string Name { get; set; } = "";
	public string Category { get; set; } = "";
	public int Kind { get; set; }
	public string Signature { get; set; } = "";
	public string Summary { get; set; } = "";
	/// <summary>A whole script using it (it compiles), to read, insert or try on your character.</summary>
	public string Example { get; set; } = "";
}
