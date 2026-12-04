/// <summary>
/// What a History reset replaced, for its Undo: each part's state as text (in the order they go back), the player model
/// worn before ("" when the model didn't change), and the character the parts were taken on (they only go back on it:
/// look, cosmetics, paint, effects and body stickers are kept per character).
/// </summary>
public sealed class PicassoHistoryUndo
{
	/// <summary>The parts taken, in order (never "model").</summary>
	public List<string> Parts { get; set; } = new List<string>();

	/// <summary>Each part's state as text, by the same index as <see cref="Parts"/>.</summary>
	public List<string> Texts { get; set; } = new List<string>();

	/// <summary>The player model worn before, as the model's loadout section ("" when it didn't change).</summary>
	public string Model { get; set; } = "";

	/// <summary>The character (model path) the parts were taken on.</summary>
	public string Character { get; set; } = "";

	/// <summary>Keeps <paramref name="text"/> as <paramref name="part"/>'s state.</summary>
	public void Keep( string part, string text )
	{
		Parts.Add( part ?? "" );
		Texts.Add( text ?? "" );
	}

	/// <summary>Whether it holds nothing to put back.</summary>
	public bool IsEmpty => Parts.Count == 0 && (Model ?? "") == "";
}
