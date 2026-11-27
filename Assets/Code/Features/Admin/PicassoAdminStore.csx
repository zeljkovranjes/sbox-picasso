/// <summary>
/// Where the admin feature keeps its files, in the game's data folder on this machine (<c>FileSystem.Data</c>):
/// - <c>picasso/server.json</c>: the rules this machine applies whenever it hosts;
/// - <c>picasso/server-log.json</c>: what it did as an admin;
/// - <c>picasso/view.json</c>: what you see, on any server.
/// No player's own saves are ever touched. Scripts can't declare generic methods, so one reader per file.
/// </summary>
public sealed class PicassoAdminStore
{
	const string Folder = "picasso";
	const string RulesPath = "picasso/server.json";
	const string LogPath = "picasso/server-log.json";
	const string ViewPath = "picasso/view.json";

	/// <summary>The rules saved on this machine, tidied; the defaults when there are none or they can't be read.</summary>
	public PicassoServerRules LoadRules()
	{
		PicassoServerRules rules = null;
		var text = Read( RulesPath );
		if ( text != "" )
		{
			try
			{
				rules = Json.Deserialize<PicassoServerRules>( text );
			}
			catch ( Exception e )
			{
				Unreadable( RulesPath, e );
			}
		}
		if ( rules is null ) rules = new PicassoServerRules();
		rules.Tidy();
		return rules;
	}

	public void SaveRules( string json ) => Write( RulesPath, json );

	public PicassoAdminLog LoadLog()
	{
		PicassoAdminLog log = null;
		var text = Read( LogPath );
		if ( text != "" )
		{
			try
			{
				log = Json.Deserialize<PicassoAdminLog>( text );
			}
			catch ( Exception e )
			{
				Unreadable( LogPath, e );
			}
		}
		if ( log is null ) log = new PicassoAdminLog();
		if ( log.Entries is null ) log.Entries = new List<PicassoAdminLogEntry>();
		return log;
	}

	public void SaveLog( PicassoAdminLog log ) => Write( LogPath, Json.Serialize( log ) );

	public PicassoAdminView LoadView()
	{
		PicassoAdminView view = null;
		var text = Read( ViewPath );
		if ( text != "" )
		{
			try
			{
				view = Json.Deserialize<PicassoAdminView>( text );
			}
			catch ( Exception e )
			{
				Unreadable( ViewPath, e );
			}
		}
		if ( view is null ) view = new PicassoAdminView();
		view.Tidy();
		return view;
	}

	public void SaveView( PicassoAdminView view ) => Write( ViewPath, Json.Serialize( view ) );

	static string Read( string path )
	{
		if ( !FileSystem.Data.FileExists( path ) ) return "";
		return FileSystem.Data.ReadAllText( path ) ?? "";
	}

	static void Write( string path, string text )
	{
		FileSystem.Data.CreateDirectory( Folder );
		FileSystem.Data.WriteAllText( path, text );
	}

	static void Unreadable( string path, Exception e ) => Log.Warning( $"Picasso: couldn't read {path}: {e.Message}; using the defaults" );
}
