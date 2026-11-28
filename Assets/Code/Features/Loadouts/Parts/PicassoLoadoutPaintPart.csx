/// <summary>Body paint (its pictures, base and strokes where they fit), of the character it was made on.</summary>
public sealed class PicassoLoadoutPaintPart : PicassoLoadoutPart
{
	public override string Key() => "paint";
	public override string Title() => "Paint";
	public override string Icon() => "/ui/badges/paint.svg";
	public override int Order() => 25;
	public override bool ForCharacter() => true;
	public override string Capability() => PicassoAdminCapability.Paint;

	public override string Export( Scene scene )
	{
		var paint = scene.GetSystem<PicassoBodyPaintSystem>();
		return paint is not null && paint.HasPaint ? paint.Export() : "";
	}

	public override string Apply( Scene scene, string text )
	{
		var paint = scene.GetSystem<PicassoBodyPaintSystem>();
		if ( paint is null ) return "";
		// "" takes all paint off; an unchanged paint isn't imported again (the export is smaller than what you have)
		if ( (text ?? "") == (paint.HasPaint ? paint.Export() : "") ) return "";
		paint.Import( text ?? "" );
		return "";
	}

	public override string Describe( string text ) => (text ?? "") == "" ? "No paint" : "Paint";
}
