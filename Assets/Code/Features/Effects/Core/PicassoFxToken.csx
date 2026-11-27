/// <summary>
/// One token of an effect script: a name or keyword, a number, a text in quotes, or a symbol (its text), with where it
/// starts (1-based line and column, and its place and length in the source).
/// </summary>
public sealed class PicassoFxToken
{
	public const int End = 0;
	public const int Name = 1;
	public const int Number = 2;
	public const int Text = 3;
	public const int Symbol = 4;

	public int Kind { get; set; }
	public string Value { get; set; } = "";
	public double Amount { get; set; }
	public int Line { get; set; }
	public int Column { get; set; }
	/// <summary>Where it starts in the source, and how many characters it covers there.</summary>
	public int Offset { get; set; }
	public int Length { get; set; }

	public bool Is( string symbolOrKeyword ) => (Kind == Symbol || Kind == Name) && Value == symbolOrKeyword;
}

/// <summary>A mistake in a script, at its line and column (1-based), said plainly.</summary>
public sealed class PicassoFxError
{
	public int Line { get; set; }
	public int Column { get; set; }
	public string Message { get; set; } = "";

	public override string ToString() => $"{Line}:{Column}: {Message}";
}
