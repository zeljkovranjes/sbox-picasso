/// <summary>
/// Keeps stickers in the game's data folder (<c>FileSystem.Data</c>): your designs and weapon stickers in
/// <c>picasso/stickers.json</c> (<see cref="PicassoStickerLibrary"/>), body and cosmetic stickers per character in
/// <c>picasso/characters/&lt;md5 of the model&gt;/stickers.json</c>. In memory they are one set
/// (<see cref="Mine"/>), split when saved, half a second after the last change.
/// </summary>
public sealed class PicassoStickerStore
{
	public const int MostJson = 160000;
	const string LibraryPath = "picasso/stickers.json";
	const string CharacterFile = "stickers.json";
	const float SaveDelay = 0.5f;

	public PicassoStickerLibrary Library { get; private set; } = new PicassoStickerLibrary();
	public PicassoStickerSet Mine { get; private set; } = new PicassoStickerSet();
	/// <summary>The character the body stickers are kept for.</summary>
	public string Character { get; private set; } = "";

	bool _libraryLoaded;
	float _saveAt = -1f;
	PicassoStickerCode _code = new PicassoStickerCode();

	/// <summary>Loads your stickers for a character (and the library, the first time).</summary>
	public void LoadFor( string character )
	{
		if ( _saveAt >= 0f ) Save();
		if ( !_libraryLoaded )
		{
			_libraryLoaded = true;
			Library = ReadLibrary();
		}

		Character = character ?? "";
		var set = new PicassoStickerSet();
		var text = Character == "" ? "" : PicassoCharacterFiles.Read( Character, CharacterFile );
		var body = PicassoStickerSystem.Read( text ) ?? new PicassoStickerSet();
		foreach ( var p in body.Placements )
		{
			if ( p.Target != PicassoStickerPlacement.TargetWeapon ) set.Placements.Add( p );
		}

		foreach ( var p in Library.Weapons.Placements ) set.Placements.Add( p );
		set.Character = Character;
		Mine = set;
	}

	/// <summary>Your stickers become <paramref name="set"/> (a copy).</summary>
	public void Replace( PicassoStickerSet set )
	{
		Mine = set.Copy();
		Mine.Character = Character;
	}

	public void SaveSoon() => _saveAt = RealTime.Now + SaveDelay;

	public void Tick( PicassoStickerDesigns designs )
	{
		if ( _saveAt >= 0f && RealTime.Now >= _saveAt ) Save();
	}

	public void Save()
	{
		_saveAt = -1f;
		var body = new PicassoStickerSet();
		body.Character = Character;
		var weapons = new PicassoStickerSet();
		foreach ( var p in Mine.Placements )
		{
			if ( p.Target == PicassoStickerPlacement.TargetWeapon ) weapons.Placements.Add( p );
			else body.Placements.Add( p );
		}

		Library.Weapons = weapons;
		WriteLibrary();
		if ( Character != "" ) PicassoCharacterFiles.Write( Character, CharacterFile, Json.Serialize( body ) );
	}

	/// <summary>Keeps a design (its name made unique unless it replaces the one named <paramref name="replacing"/>); returns its name.</summary>
	public string SaveDesign( PicassoStickerDesign design, string replacing, PicassoStickerStock stock )
	{
		var clean = design.Sanitized();
		var at = Library.IndexOf( replacing ?? "" );
		// A new design gets a free name; a replaced one keeps its name, or takes a new one if that is free
		var taken = Library.IndexOf( clean.Name ) >= 0 || stock.CodeOf( clean.Name ) != "" || clean.Name.Trim() == "";
		if ( at < 0 || ( clean.Name != replacing && taken ) ) clean.Name = Library.FreeName( clean.Name, stock );
		var saved = new PicassoStickerSaved();
		saved.Name = clean.Name;
		saved.Code = _code.Write( clean, "Sticker" );
		saved.Created = System.DateTime.UtcNow.Ticks;
		if ( at >= 0 )
		{
			saved.Created = Library.Designs[at].Created;
			Library.Designs[at] = saved;
			// Stickers placed under the old name follow the rename
			if ( replacing != saved.Name )
			{
				foreach ( var p in Mine.Placements )
				{
					if ( !p.Packed && p.Sticker == replacing ) p.Sticker = saved.Name;
				}
			}
		}
		else
		{
			if ( Library.Designs.Count >= PicassoStickerLibrary.MostDesigns ) Library.Designs.RemoveAt( 0 );
			Library.Designs.Add( saved );
		}

		Save();
		return saved.Name;
	}

	public bool DeleteDesign( string name )
	{
		var at = Library.IndexOf( name );
		if ( at < 0 ) return false;
		Library.Designs.RemoveAt( at );
		Save();
		return true;
	}

	PicassoStickerLibrary ReadLibrary()
	{
		try
		{
			if ( !FileSystem.Data.FileExists( LibraryPath ) ) return new PicassoStickerLibrary();
			var text = FileSystem.Data.ReadAllText( LibraryPath );
			if ( text.Length > MostJson * 8 ) return new PicassoStickerLibrary();
			var library = Json.Deserialize<PicassoStickerLibrary>( text );
			if ( library is null ) return new PicassoStickerLibrary();
			if ( library.Designs is null ) library.Designs = new List<PicassoStickerSaved>();
			library.Weapons = ( library.Weapons ?? new PicassoStickerSet() ).Sanitized();
			return library;
		}
		catch ( Exception )
		{
			return new PicassoStickerLibrary();
		}
	}

	void WriteLibrary()
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( LibraryPath, Json.Serialize( Library ) );
	}
}
