/// <summary>Loads and saves your view model (<see cref="PicassoViewModelLibrary"/>) in <c>picasso/viewmodel.json</c>.</summary>
public sealed class PicassoViewModelStore
{
	const string Folder = "picasso";
	const string FilePath = "picasso/viewmodel.json";

	public PicassoViewModelLibrary Load()
	{
		try
		{
			if ( FileSystem.Data.FileExists( FilePath ) )
			{
				var loaded = Json.Deserialize<PicassoViewModelLibrary>( FileSystem.Data.ReadAllText( FilePath ) );
				if ( loaded is not null )
				{
					loaded.Tidy();
					return loaded;
				}
			}
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + FilePath + ": " + e.Message );
		}
		return new PicassoViewModelLibrary();
	}

	public void Save( PicassoViewModelLibrary library )
	{
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( FilePath, Json.Serialize( library ) );
	}
}
