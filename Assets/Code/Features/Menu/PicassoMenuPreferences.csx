/// <summary>
/// Your menu preferences, in <c>picasso/settings.json</c> (FileSystem.Data):
/// - <see cref="Theme"/>: "dark", "light", or "" to follow Sandbox's own interface theme (its <c>sandbox.ui_theme</c>
///   preference, <c>GamePreferences.Theme</c>), dark when that can't be read;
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

	/// <summary>Whether the menu is dark now: your pick, else Sandbox's interface theme, else dark.</summary>
	public bool IsDark
	{
		get
		{
			if ( Theme == "dark" ) return true;
			if ( Theme == "light" ) return false;
			return SystemIsDark();
		}
	}

	static bool SystemIsDark()
	{
		try
		{
			return GamePreferences.Theme != InterfaceTheme.Light;
		}
		catch ( System.Exception )
		{
			return true;
		}
	}
}
