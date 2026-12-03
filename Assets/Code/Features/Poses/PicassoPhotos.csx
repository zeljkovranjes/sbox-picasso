/// <summary>
/// The photos photo mode took: PNG files in <c>picasso/photos</c> (<c>FileSystem.Data</c>), newest first, read back as
/// textures of their own (freed by whoever made them). Deleting is put off by its owner until Undo can't come any more
/// (the deleted one is left out of <see cref="All"/> meanwhile), so no file is read back to undo it.
/// </summary>
public static class PicassoPhotos
{
	public const string Folder = "picasso/photos";

	/// <summary>The photos' file names, newest first, without <paramref name="hidden"/> ("" for none: one waiting to be deleted).</summary>
	public static List<string> All( string hidden )
	{
		var found = new List<string>();
		if ( !FileSystem.Data.DirectoryExists( Folder ) ) return found;
		foreach ( var file in FileSystem.Data.FindFile( Folder, "*.png", false ) )
			if ( file != hidden ) found.Add( file );
		found.Sort( string.CompareOrdinal );
		found.Reverse();
		return found;
	}

	/// <summary>Writes a photo as a new file named for <paramref name="now"/>; its name.</summary>
	public static string Write( byte[] png, System.DateTime now )
	{
		FileSystem.Data.CreateDirectory( Folder );
		var extra = 0;
		var name = PicassoPhotoLook.FileName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, 0 );
		while ( FileSystem.Data.FileExists( Folder + "/" + name ) && extra < 50 ) name = PicassoPhotoLook.FileName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, ++extra );
		FileSystem.Data.WriteAllBytes( Folder + "/" + name, png );
		return name;
	}

	/// <summary>Deletes photo <paramref name="name"/> for good.</summary>
	public static void Delete( string name )
	{
		if ( name == "" ) return;
		var path = Folder + "/" + name;
		if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
	}

	/// <summary>
	/// Photo <paramref name="name"/> as a texture, null when there is none. It is the engine's own, kept by path for the
	/// session: never dispose it. (Scripts can't take a file's bytes: ReadAllBytes hands back a span, so the engine
	/// decodes the PNG.) Photo names are new each time, so a kept one never shows an old picture.
	/// </summary>
	public static Texture Load( string name )
	{
		if ( name == "" ) return null;
		var path = Folder + "/" + name;
		if ( !FileSystem.Data.FileExists( path ) ) return null;
		return Texture.Load( FileSystem.Data, path, false );
	}
}
