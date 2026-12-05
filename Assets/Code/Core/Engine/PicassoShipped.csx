/// <summary>
/// The addon's own materials and shaders, only where this machine has them. A player whose game lacks the addon's
/// files (joined a server hosted from the editor, or the package not mounted) gets the engine's error material from
/// <c>Material.Load</c>, and <c>Material.Create</c> on a missing shader draws the same red checker; on a skinned copy it
/// stays in the bind pose, beside the body. Callers take null as "not here" and fall back to an engine material or draw
/// nothing.
/// </summary>
public static class PicassoShipped
{
	const string ErrorShader = "shaders/error.shader";

	/// <summary>Whether the compiled file of <paramref name="path"/> (a .vmat or .shader) is here.</summary>
	public static bool Has( string path ) => !string.IsNullOrEmpty( path ) && FileSystem.Mounted.FileExists( path + "_c" );

	/// <summary>A copy of material <paramref name="path"/>, or null when it or its shader isn't here.</summary>
	public static Material Copy( string path ) => Has( path ) ? CopyOf( Material.Load( path ) ) : null;

	/// <summary>A copy of a loaded shipped <paramref name="material"/>, or null when it or its shader isn't here.</summary>
	public static Material CopyOf( Material material )
	{
		if ( material is null || material.ShaderName == ErrorShader || !Has( material.ShaderName ) ) return null;
		return material.CreateCopy();
	}

	/// <summary>A new material on <paramref name="shader"/>, or null when the shader isn't here.</summary>
	public static Material Create( string name, string shader ) => Has( shader ) ? Material.Create( name, shader ) : null;
}
