/// <summary>
/// Reads and writes the eye pad's <see cref="PicassoEyeShapeLibrary"/> (your shapes, the pad's clipboard and the
/// unfinished drawing) as JSON in your local data, picasso/eye-shapes.json.
/// </summary>
public static class PicassoEyeShapeStore
{
	const string Path = "picasso/eye-shapes.json";

	/// <summary>The library as last saved (cleaned), or an empty one.</summary>
	public static PicassoEyeShapeLibrary Load()
	{
		PicassoEyeShapeLibrary library = null;
		if ( FileSystem.Data.FileExists( Path ) )
		{
			try
			{
				library = Json.Deserialize<PicassoEyeShapeLibrary>( FileSystem.Data.ReadAllText( Path ) );
			}
			catch ( Exception e )
			{
				Log.Info( $"Picasso: your eye shapes didn't read: {e.Message}" );
			}
		}
		if ( library is null ) library = new PicassoEyeShapeLibrary();
		library.Clean();
		return library;
	}

	public static void Save( PicassoEyeShapeLibrary library )
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( Path, Json.Serialize( library ) );
	}
}
