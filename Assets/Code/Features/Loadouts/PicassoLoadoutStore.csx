/// <summary>
/// Loadouts on disk, in the game's data folder that Steam Cloud syncs: <c>picasso/loadouts/&lt;id&gt;.json</c> each,
/// <c>&lt;id&gt;.png</c> its picture, and <c>index.json</c> their order. Reading takes every file there, so loadouts
/// saved on another PC show up (see <see cref="PicassoLoadoutBook.Rebuild"/>); a file that doesn't read is left alone.
/// </summary>
public sealed class PicassoLoadoutStore
{
	public const string Folder = "picasso/loadouts";
	const string IndexPath = "picasso/loadouts/index.json";

	/// <summary>Reads every loadout file and the index into <paramref name="book"/>; names changed by a clash are written back.</summary>
	public void Load( PicassoLoadoutBook book )
	{
		var data = FileSystem.Data;
		var read = new List<PicassoLoadout>();
		if ( data.DirectoryExists( Folder ) )
		{
			foreach ( var file in data.FindFile( Folder, "*.json", false ) )
			{
				var name = file.Replace( '\\', '/' );
				var slash = name.LastIndexOf( '/' );
				if ( slash >= 0 ) name = name.Substring( slash + 1 );
				if ( name == "index.json" ) continue;
				var loadout = ReadFile( Folder + "/" + name );
				if ( loadout is null ) continue;
				// The file's name is its id (a copied file keeps working)
				loadout.Id = name.Substring( 0, name.Length - ".json".Length );
				read.Add( loadout );
			}
		}

		var renamed = book.Rebuild( read, ReadIndex().Order );
		foreach ( var id in renamed ) Write( book.Find( id ) );
		if ( data.DirectoryExists( Folder ) )
		{
			DropOrphanPictures( book );
			WriteIndex( book );
		}
	}

	static PicassoLoadout ReadFile( string path )
	{
		try
		{
			var text = FileSystem.Data.ReadAllText( path );
			if ( string.IsNullOrWhiteSpace( text ) || text.Length > PicassoLoadoutBook.MostCharacters ) return null;
			return Json.Deserialize<PicassoLoadout>( text );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: {path} couldn't be read, left as it is: {e.Message}" );
			return null;
		}
	}

	PicassoLoadoutIndex ReadIndex()
	{
		try
		{
			if ( FileSystem.Data.FileExists( IndexPath ) )
			{
				var index = Json.Deserialize<PicassoLoadoutIndex>( FileSystem.Data.ReadAllText( IndexPath ) );
				if ( index is not null && index.Order is not null ) return index;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: the index couldn't be read (the files are used): {e.Message}" );
		}
		return new PicassoLoadoutIndex();
	}

	/// <summary>The file text of <paramref name="loadout"/> (also its code to share).</summary>
	public static string TextOf( PicassoLoadout loadout ) => Json.Serialize( loadout );

	/// <summary>Writes <paramref name="loadout"/>'s file; false (nothing written) when it is over the size cap.</summary>
	public bool Write( PicassoLoadout loadout )
	{
		if ( loadout is null ) return false;
		var text = TextOf( loadout );
		if ( text.Length > PicassoLoadoutBook.MostCharacters ) return false;
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( Folder + "/" + loadout.Id + ".json", text );
		return true;
	}

	public void WriteIndex( PicassoLoadoutBook book )
	{
		var index = new PicassoLoadoutIndex();
		index.Order = book.Order();
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( IndexPath, Json.Serialize( index ) );
	}

	/// <summary>Deletes loadout <paramref name="id"/>'s file (its picture goes at the next <see cref="Load"/>, so Undo keeps it).</summary>
	public void Delete( string id )
	{
		var path = Folder + "/" + id + ".json";
		if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
	}

	// Pictures whose loadout is gone (deleted here, or on another PC)
	void DropOrphanPictures( PicassoLoadoutBook book )
	{
		var data = FileSystem.Data;
		foreach ( var file in data.FindFile( Folder, "*.png", false ) )
		{
			var name = file.Replace( '\\', '/' );
			var slash = name.LastIndexOf( '/' );
			if ( slash >= 0 ) name = name.Substring( slash + 1 );
			var id = name.Substring( 0, name.Length - ".png".Length );
			if ( book.IndexOf( id ) < 0 ) data.DeleteFile( Folder + "/" + name );
		}
	}

	/// <summary>The ids of the loadout files there now (to notice files that arrived), index excluded.</summary>
	public List<string> Ids()
	{
		var ids = new List<string>();
		var data = FileSystem.Data;
		if ( !data.DirectoryExists( Folder ) ) return ids;
		foreach ( var file in data.FindFile( Folder, "*.json", false ) )
		{
			var name = file.Replace( '\\', '/' );
			var slash = name.LastIndexOf( '/' );
			if ( slash >= 0 ) name = name.Substring( slash + 1 );
			if ( name != "index.json" && name.EndsWith( ".json" ) ) ids.Add( name.Substring( 0, name.Length - 5 ) );
		}
		return ids;
	}
}
