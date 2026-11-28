/// <summary>
/// One loadout as kept in <c>picasso/loadouts/&lt;Id&gt;.json</c>: its name, when it was made and last changed (UTC
/// ticks: the newest wins a clash between two PCs), the character (body model path) its look and paint were made on,
/// and one text per section (<see cref="PicassoLoadoutPart.Key"/> → that part's export). A section left out isn't in
/// <see cref="Sections"/>: applying leaves it as it is. Sections this version doesn't know are kept untouched.
/// </summary>
public sealed class PicassoLoadout
{
	/// <summary>The file format this version writes; a newer one still reads (unknown fields and sections are kept or ignored).</summary>
	public const int CurrentVersion = 1;

	public int Version { get; set; } = CurrentVersion;
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public long Created { get; set; }
	public long Updated { get; set; }
	public string Character { get; set; } = "";
	public Dictionary<string, string> Sections { get; set; } = new Dictionary<string, string>();

	/// <summary>Whether it includes <paramref name="key"/>.</summary>
	public bool Has( string key ) => Sections is not null && Sections.ContainsKey( key );

	/// <summary>Section <paramref name="key"/>'s text, "" when left out.</summary>
	public string Section( string key ) => Has( key ) ? Sections[key] ?? "" : "";

	/// <summary>The keys of the sections it holds (a dictionary's pairs can't be read by scripts in the game).</summary>
	public List<string> SectionKeys()
	{
		var keys = new List<string>();
		if ( Sections is not null )
			foreach ( var key in Sections.Keys ) keys.Add( key );
		return keys;
	}

	/// <summary>A copy (its sections too) under the same id.</summary>
	public PicassoLoadout Copy()
	{
		var copy = new PicassoLoadout();
		copy.Version = Version;
		copy.Id = Id;
		copy.Name = Name;
		copy.Created = Created;
		copy.Updated = Updated;
		copy.Character = Character;
		copy.Sections = new Dictionary<string, string>();
		foreach ( var key in SectionKeys() ) copy.Sections[key] = Sections[key] ?? "";
		return copy;
	}
}
