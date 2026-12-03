/// <summary>
/// Any code the IDE (<see cref="PicassoCodeEditor.OpenDocument"/>) edits besides a library effect: a look's code, a
/// weapon skin or finish, a workshop fork. The IDE gives it everything it gives effects (colours, swatches, find,
/// completion, hover help, the reference with <see cref="Docs"/> added) and leaves checking, previewing and saving to
/// its owner through these callbacks.
/// </summary>
public sealed class PicassoCodeDocument
{
	/// <summary>Shown in the IDE's header.</summary>
	public string Title { get; set; } = "";

	/// <summary>The text it opens with.</summary>
	public string Source { get; set; } = "";

	/// <summary>The first mistake in a text, or null: underlined and shown in the status bar. Null: nothing is checked.</summary>
	public System.Func<string, PicassoFxError> Check { get; set; }

	/// <summary>Told the text 0.4 s after the last change (as effects are compiled): for a live preview.</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>Told the text on Ctrl+S.</summary>
	public System.Action<string> Save { get; set; }

	/// <summary>Told when the IDE closes (Go back, Escape).</summary>
	public System.Action Closed { get; set; }

	/// <summary>Told a reference example's code on "Try on me" (a preview its owner keeps until the next change or Go back). Null: the button is hidden.</summary>
	public System.Action<string> TryExample { get; set; }

	/// <summary>More reference and completion entries, while it is open.</summary>
	public List<PicassoFxDoc> Docs { get; set; } = new List<PicassoFxDoc>();

	/// <summary>The most characters it may have (the IDE's size in the status bar; a paste or replace past it is refused); 0: an effect's (<see cref="PicassoFxCompiler.MaxSourceLength"/>).</summary>
	public int MostLength { get; set; }

	/// <summary>Handed a paste (or a ReplaceText) the IDE refused for being over <see cref="MostLength"/>; its owner says what happens. Null: the IDE's footer says it was too long.</summary>
	public System.Action<string> TooLong { get; set; }

	/// <summary>Words the IDE's footer adds when it refuses one and <see cref="TooLong"/> is null (where long text should go instead); "" for none.</summary>
	public string TooLongNote { get; set; } = "";
}
