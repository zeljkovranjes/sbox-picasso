/// <summary>
/// A part of the code the editor can fold away (<see cref="PicassoCodeFolds"/>): <see cref="Start"/> to
/// <see cref="End"/> of the text is hidden behind <see cref="Chip"/> while folded. Data (a long text, a run of texts
/// joined by <c>+</c>, or a <c>new[] { … }</c> of texts and numbers) hides whole; a <c>{ }</c> block hides what is
/// between its braces; a section (a <c>// heading</c> after a blank line) hides the lines under its heading.
/// </summary>
public sealed class PicassoCodeFold
{
	public const int KindData = 0;
	public const int KindBlock = 1;
	public const int KindSection = 2;

	public int Kind { get; set; }
	public int Start { get; set; }
	public int End { get; set; }
	/// <summary>The line breaks inside it (the lines folding it hides).</summary>
	public int Lines { get; set; }
	/// <summary>What shows in its place while folded, e.g. "[ 74 KB data ]" or " [ 12 lines ] ".</summary>
	public string Chip { get; set; } = "";
	/// <summary>Names it across edits and openings: its kind, the code before it on its line (or its heading) and which one of the same it is.</summary>
	public string Key { get; set; } = "";

	/// <summary>Where its chip starts in the text shown (set by <see cref="PicassoCodeFoldView"/> while it is shown).</summary>
	public int ShownAt { get; set; }

	public int Length => End - Start;

	public PicassoCodeFold Copy() => new PicassoCodeFold { Kind = Kind, Start = Start, End = End, Lines = Lines, Chip = Chip, Key = Key };
}
