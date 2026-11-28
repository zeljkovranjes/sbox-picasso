/// <summary>
/// A player model as the admin picks or sees it: the model selector's <c>PicassoModelChoice</c> fields (Source,
/// Ident, Model, Kind, Title) plus the package's tags and its picture, without naming the selector's types (the admin
/// works with or without the Models feature). Plain data.
/// </summary>
public sealed class PicassoAdminModelPick
{
	public string Source { get; set; } = "";
	public string Ident { get; set; } = "";
	public string Model { get; set; } = "";
	public string Kind { get; set; } = "";
	public string Title { get; set; } = "";
	public string Tags { get; set; } = "";
	public string Thumb { get; set; } = "";

	/// <summary>Its name: the title, else the package ident, else the path's file name.</summary>
	public string Name
	{
		get
		{
			if ( (Title ?? "") != "" ) return Title;
			if ( (Ident ?? "") != "" ) return Ident;
			var path = Model ?? "";
			var slash = path.LastIndexOf( '/' );
			var file = slash >= 0 ? path.Substring( slash + 1 ) : path;
			var dot = file.IndexOf( '.' );
			return dot > 0 ? file.Substring( 0, dot ) : file;
		}
	}

	/// <summary>
	/// The pick read from what the admin typed: "org.name" is a package, "mount://…vmdl" a mounted game's model, a
	/// "….vmdl" path the game's own; null when it is none of these (URLs and the like are refused).
	/// </summary>
	public static PicassoAdminModelPick Typed( string text )
	{
		var typed = (text ?? "").Trim();
		var lower = typed.ToLowerInvariant();
		var pick = new PicassoAdminModelPick();
		if ( PicassoAdminModelRule.IsPackage( lower ) )
		{
			pick.Source = PicassoAdminModelRules.SourceWorkshop;
			pick.Ident = lower;
		}
		else if ( lower.StartsWith( "mount://" ) && PicassoAdminModelRule.IsModelPath( lower ) )
		{
			pick.Source = PicassoAdminModelRules.SourceMount;
			pick.Model = typed;
		}
		else if ( PicassoAdminModelRule.IsModelPath( lower ) )
		{
			pick.Source = PicassoAdminModelRules.SourceModel;
			pick.Model = typed;
		}
		else return null;
		return pick;
	}
}
