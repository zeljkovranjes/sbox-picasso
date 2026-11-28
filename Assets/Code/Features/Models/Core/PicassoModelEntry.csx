/// <summary>
/// One model in the selector's catalog: where it comes from and how it is shown (title, author or game, picture,
/// body kind once its armature is read). Saved in recents and favourites. Engine-free.
/// </summary>
public sealed class PicassoModelEntry
{
	/// <summary><see cref="PicassoModelChoice"/>'s source.</summary>
	public string Source { get; set; } = PicassoModelChoice.Default;

	/// <summary>The workshop package ("org.name"), "" otherwise.</summary>
	public string Ident { get; set; } = "";

	/// <summary>The model's path ("" for a package not loaded yet, and for the default).</summary>
	public string Model { get; set; } = "";

	public string Title { get; set; } = "";

	/// <summary>The package's organisation, or the mounted game's title.</summary>
	public string Author { get; set; } = "";

	/// <summary>The mounted game's ident ("hl2"), "" for others.</summary>
	public string Game { get; set; } = "";

	/// <summary>Its picture: the package's thumbnail URL, or "thumb:" + the model path.</summary>
	public string Thumb { get; set; } = "";

	/// <summary><see cref="PicassoModelKind"/> by name once read ("" before).</summary>
	public string Kind { get; set; } = "";

	/// <summary>The package's tags, comma separated (workshop only).</summary>
	public string Tags { get; set; } = "";

	/// <summary>The choice this entry makes.</summary>
	public PicassoModelChoice Choice()
	{
		if ( Source == PicassoModelChoice.Workshop ) return PicassoModelChoice.FromWorkshop( Ident, Model, Kind, Title );
		if ( Source == PicassoModelChoice.Mount ) return PicassoModelChoice.FromMount( Model, Kind, Title );
		if ( Source == PicassoModelChoice.Local ) return PicassoModelChoice.FromModel( Model, Kind, Title );
		return PicassoModelChoice.Original();
	}

	/// <summary>The key of the model it names (see <see cref="PicassoModelChoice.Key"/>).</summary>
	public string Key => Choice().Key;

	/// <summary>A copy (lists keep their own).</summary>
	public PicassoModelEntry Copy()
	{
		var copy = new PicassoModelEntry();
		copy.Source = Source;
		copy.Ident = Ident;
		copy.Model = Model;
		copy.Title = Title;
		copy.Author = Author;
		copy.Game = Game;
		copy.Thumb = Thumb;
		copy.Kind = Kind;
		copy.Tags = Tags;
		return copy;
	}

	/// <summary>Whether the search text (lower case words) is in its title, author, tags or path.</summary>
	public bool Matches( string search )
	{
		var words = (search ?? "").Trim().ToLowerInvariant();
		if ( words == "" ) return true;
		var haystack = ((Title ?? "") + " " + (Author ?? "") + " " + (Tags ?? "") + " " + (Model ?? "") + " " + (Ident ?? "")).ToLowerInvariant();
		foreach ( var word in words.Split( ' ' ) )
			if ( word != "" && !haystack.Contains( word ) ) return false;
		return true;
	}

	/// <summary>A readable title from a model path ("mount://hl2/models/humans/male_01.vmdl" → "Male 01").</summary>
	public static string TitleOf( string path ) => PicassoCharacterName.Of( path );
}
