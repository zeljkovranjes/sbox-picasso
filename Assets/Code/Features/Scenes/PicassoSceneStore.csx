/// <summary>
/// Scenes and Worlds on this computer only (<c>FileSystem.Data</c>: <c>picasso/scenes/*.txt</c> and
/// <c>picasso/worlds/*.txt</c>), never uploaded, published or sent to the cloud database. A file is read through
/// <see cref="PicassoSceneText.ReadFile"/>, so a file edited by hand or taken from someone else is checked like any
/// other untrusted text before anything uses it.
/// </summary>
public sealed class PicassoSceneStore
{
	public const string ScenesFolder = "picasso/scenes";
	public const string WorldsFolder = "picasso/worlds";

	static string Folder( bool worlds ) => worlds ? WorldsFolder : ScenesFolder;

	/// <summary>A file name made from a scene's name: letters, digits, spaces, dashes and underscores.</summary>
	public static string FileNameOf( string name )
	{
		var b = new System.Text.StringBuilder();
		var clean = PicassoSceneRules.CleanName( name );
		for ( int i = 0; i < clean.Length; i++ )
		{
			var c = clean[i];
			b.Append( char.IsLetterOrDigit( c ) && c < 128 || c == ' ' || c == '-' || c == '_' ? c : '_' );
		}
		var made = b.ToString().Trim();
		return made == "" ? "Scene" : made;
	}

	/// <summary>The saved files' names (without the folder or ".txt"), newest name order.</summary>
	public List<string> Names( bool worlds )
	{
		var names = new List<string>();
		var data = FileSystem.Data;
		if ( !data.DirectoryExists( Folder( worlds ) ) ) return names;
		foreach ( var file in data.FindFile( Folder( worlds ), "*.txt", false ) )
			names.Add( file.EndsWith( ".txt" ) ? file.Substring( 0, file.Length - 4 ) : file );
		names.Sort();
		return names;
	}

	public PicassoSceneRead Read( string name, bool worlds )
	{
		var path = Folder( worlds ) + "/" + FileNameOf( name ) + ".txt";
		var data = FileSystem.Data;
		if ( !data.FileExists( path ) )
		{
			var missing = new PicassoSceneRead();
			missing.Problem = "This file is gone.";
			return missing;
		}
		return PicassoSceneText.ReadFile( data.ReadAllText( path ) );
	}

	/// <summary>The file's text as it is (for an undo of a delete); "" when there is none.</summary>
	public string Text( string name, bool worlds )
	{
		var path = Folder( worlds ) + "/" + FileNameOf( name ) + ".txt";
		return FileSystem.Data.FileExists( path ) ? FileSystem.Data.ReadAllText( path ) : "";
	}

	/// <summary>Writes <paramref name="file"/> under its name; returns why it couldn't ("" when written).</summary>
	public string Write( PicassoSceneFile file, bool worlds )
	{
		var text = PicassoSceneText.WriteFile( file );
		if ( text.Length > PicassoSceneRules.MostFileCharacters ) return "This scene is too large to save. Delete some paint or characters' looks.";
		return WriteText( file.Name, text, worlds );
	}

	public string WriteText( string name, string text, bool worlds )
	{
		var data = FileSystem.Data;
		if ( !data.DirectoryExists( Folder( worlds ) ) ) data.CreateDirectory( Folder( worlds ) );
		data.WriteAllText( Folder( worlds ) + "/" + FileNameOf( name ) + ".txt", text );
		return "";
	}

	public void Delete( string name, bool worlds )
	{
		var path = Folder( worlds ) + "/" + FileNameOf( name ) + ".txt";
		if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
	}
}
