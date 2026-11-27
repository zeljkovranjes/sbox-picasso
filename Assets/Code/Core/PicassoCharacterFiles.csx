/// <summary>
/// Where a character's own things are kept in your local data: one folder per player model (by the MD5 of its path,
/// lower case), so each character has its own look, cosmetics, paint and outfits, and switching character switches
/// them. Saves made before characters had their own (picasso/&lt;name&gt;.json) go to the first character they load on.
/// </summary>
public sealed class PicassoCharacterFiles
{
	const string Root = "picasso/characters/";
	const string LegacyFolder = "picasso/";

	/// <summary>The folder of the character <paramref name="model"/> (a model path).</summary>
	public static string FolderOf( string model ) => Root + (model ?? "").ToLowerInvariant().Md5();

	/// <summary>The path of <paramref name="name"/> (e.g. "look.json") in the folder of <paramref name="model"/>.</summary>
	public static string PathOf( string model, string name ) => FolderOf( model ) + "/" + name;

	/// <summary>
	/// The text saved as <paramref name="name"/> for <paramref name="model"/>, or null for none. A save from before
	/// characters had their own is taken for this one and moved into its folder.
	/// </summary>
	public static string Read( string model, string name )
	{
		var path = PathOf( model, name );
		if ( FileSystem.Data.FileExists( path ) ) return FileSystem.Data.ReadAllText( path );

		var legacy = LegacyFolder + name;
		if ( !FileSystem.Data.FileExists( legacy ) ) return null;

		var text = FileSystem.Data.ReadAllText( legacy );
		Write( model, name, text );
		FileSystem.Data.DeleteFile( legacy );
		return text;
	}

	/// <summary>Saves <paramref name="text"/> as <paramref name="name"/> for <paramref name="model"/>.</summary>
	public static void Write( string model, string name, string text )
	{
		FileSystem.Data.CreateDirectory( FolderOf( model ) );
		FileSystem.Data.WriteAllText( PathOf( model, name ), text );
	}
}
