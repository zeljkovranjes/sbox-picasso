/// <summary>
/// What accepting a completion does to the script (see <see cref="PicassoFxCompleter.Accept"/>): <see cref="Text"/>
/// replaces <see cref="Start"/> to <see cref="End"/>, then the caret goes to <see cref="Caret"/>.
/// </summary>
public sealed class PicassoFxCompletionEdit
{
	public int Start { get; set; }
	public int End { get; set; }
	public string Text { get; set; } = "";
	public int Caret { get; set; }
}
