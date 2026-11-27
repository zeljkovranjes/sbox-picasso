/// <summary>
/// An author whose work the host hides and forbids on this server: their shares of the chosen kinds (every kind when
/// <see cref="Kinds"/> is empty) leave the workshop, every copy anyone wears hides (by fingerprint), they can't publish
/// those kinds, and what they wear of them themselves hides too. Until a time or until lifted.
/// </summary>
public sealed class PicassoAdminAuthorFilter
{
	/// <summary>The author's Steam id, as text.</summary>
	public string Author { get; set; } = "";

	public string AuthorName { get; set; } = "";

	/// <summary>The share kinds covered (<see cref="PicassoAdminItemKind.Shares"/>); empty covers all.</summary>
	public List<string> Kinds { get; set; } = new List<string>();

	/// <summary>When it ends, in UTC ticks; 0 lasts until lifted.</summary>
	public long Until { get; set; }

	public long Since { get; set; }

	public bool IsActive( long now ) => Until == 0 || Until > now;

	/// <summary>Whether it covers share kind <paramref name="kind"/>.</summary>
	public bool Covers( string kind ) => Kinds.Count == 0 || Kinds.Contains( kind );
}
