/// <summary>Reading and writing your saved animations (<c>picasso/animations/library.json</c> in the game's data folder) and the network state's JSON.</summary>
public static class PicassoAnimationStore
{
	const string Folder = "picasso/animations";
	const string LibraryPath = "picasso/animations/library.json";
	// The whole file at most: 50 animations of 48,000 characters, as JSON
	const int MostLibrary = 4 * 1024 * 1024;

	public static PicassoAnimationLibrary ReadLibrary()
	{
		PicassoAnimationLibrary library = null;
		try
		{
			if ( FileSystem.Data.FileExists( LibraryPath ) )
			{
				var text = FileSystem.Data.ReadAllText( LibraryPath );
				if ( text is not null && text.Length <= MostLibrary ) library = Json.Deserialize<PicassoAnimationLibrary>( text );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso: couldn't read your animations: {e.Message}" );
		}
		if ( library is null ) library = new PicassoAnimationLibrary();
		library.Tidy();
		return library;
	}

	public static void WriteLibrary( PicassoAnimationLibrary library )
	{
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( LibraryPath, Json.Serialize( library ) );
	}

	/// <summary>A state as sent, or null when it is too long.</summary>
	public static string WriteState( PicassoAnimationState state )
	{
		var text = Json.Serialize( state );
		return text.Length > PicassoAnimationLimits.MostState ? null : text;
	}

	/// <summary>
	/// A state from the network: null when it is too long or malformed. The code itself is checked where it is read
	/// (<see cref="PicassoAnimationSystem.ClipOf"/>, once per text).
	/// </summary>
	public static PicassoAnimationState ReadState( string text )
	{
		if ( text is null || text.Length > PicassoAnimationLimits.MostState ) return null;
		if ( text == "" ) return new PicassoAnimationState();
		PicassoAnimationState state = null;
		try
		{
			state = Json.Deserialize<PicassoAnimationState>( text );
		}
		catch ( Exception )
		{
			return null;
		}
		if ( state is null || state.Code is null || state.Code.Length > PicassoAnimationLimits.MostCode ) return null;
		return state;
	}
}
