/// <summary>
/// Your menu preferences, in <c>picasso/settings.json</c> (FileSystem.Data):
/// - <see cref="Theme"/>: "" (or "dark") for the dark theme, the default; "light" for the light one;
/// - <see cref="ReduceMotion"/>: fades only, no slides, staggers or flicker;
/// - <see cref="Grid"/>: the studio floor's grid.
/// </summary>
public sealed class PicassoMenuPreferences
{
	const string FilePath = "picasso/settings.json";

	public string Theme { get; set; } = "";
	public bool ReduceMotion { get; set; }
	public bool Grid { get; set; } = true;

	public static PicassoMenuPreferences Load()
	{
		try
		{
			if ( FileSystem.Data.FileExists( FilePath ) )
			{
				var loaded = Json.Deserialize<PicassoMenuPreferences>( FileSystem.Data.ReadAllText( FilePath ) );
				if ( loaded is not null ) return loaded;
			}
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Picasso: couldn't read " + FilePath + ": " + e.Message );
		}
		return new PicassoMenuPreferences();
	}

	public void Save()
	{
		FileSystem.Data.CreateDirectory( "picasso" );
		FileSystem.Data.WriteAllText( FilePath, Json.Serialize( this ) );
	}

	/// <summary>Whether the menu is dark now: always, unless you picked the light theme.</summary>
	public bool IsDark => Theme != "light";
}
