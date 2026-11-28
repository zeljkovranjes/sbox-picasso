/// <summary>The Customize look (skin, body groups, face shapes, part colours) of the character it was made on.</summary>
public sealed class PicassoLoadoutLookPart : PicassoLoadoutPart
{
	public override string Key() => "look";
	public override string Title() => "Look";
	public override string Icon() => "/ui/badges/customize.svg";
	public override int Order() => 10;
	public override bool ForCharacter() => true;
	public override string Capability() => PicassoAdminCapability.Look;

	public override string Export( Scene scene )
	{
		var looks = scene.GetSystem<PicassoLookSystem>();
		return looks is null ? "" : Json.Serialize( looks.Look );
	}

	public override string Apply( Scene scene, string text )
	{
		var looks = scene.GetSystem<PicassoLookSystem>();
		if ( looks is null ) return "";
		PicassoLook look = null;
		try
		{
			look = (text ?? "") == "" ? new PicassoLook() : Json.Deserialize<PicassoLook>( text );
		}
		catch ( Exception e )
		{
			return "The look couldn't be read: " + e.Message;
		}
		looks.Wear( look ?? new PicassoLook() );
		return "";
	}

	public override string Describe( string text ) => (text ?? "").Length > 2 ? "Look" : "";
}
