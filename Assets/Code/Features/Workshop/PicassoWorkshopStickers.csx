/// <summary>
/// The workshop's one line to stickers (Features/Stickers' <c>PicassoStickerSystem</c>): publishing a design the
/// Stickers tool offers, what a shared design holds, and keeping one in your designs. A sticker share's item is its
/// design's code (<c>PicassoStickerCode.Write( design, "Sticker" )</c>). Every sticker call lives in this file and nowhere
/// else in the workshop. Each method that does something returns what to tell the player.
/// </summary>
public sealed class PicassoWorkshopStickers
{
	/// <summary>The publish wizard's choice for the offered design.</summary>
	public const string OfferedChoice = "offered";

	// The design the Stickers tool last offered to publish lives on PicassoMenuSystem (Breen keeps no mutable static field)

	/// <summary>The name of the design offered by <see cref="Publish"/>; "" for none.</summary>
	public static string OfferedName()
	{
		var system = PicassoMenuSystem.Current();
		return system is null ? "" : system.OfferedStickerName;
	}

	/// <summary>The code of the design offered by <see cref="Publish"/>; "" for none.</summary>
	public static string OfferedCode()
	{
		var system = PicassoMenuSystem.Current();
		return system is null ? "" : system.OfferedStickerCode;
	}

	/// <summary>
	/// Opens the Workshop's publish wizard on a sticker design: <paramref name="name"/> to list it under and
	/// <paramref name="code"/>, its code (<c>new PicassoStickerCode().Write( design, "Sticker" )</c>).
	/// </summary>
	public static void Publish( string name, string code )
	{
		var system = PicassoMenuSystem.Current();
		if ( system is null ) return;
		system.OfferedStickerName = name ?? "";
		system.OfferedStickerCode = code ?? "";
		var menu = Game.ActiveScene.GetAllComponents<PicassoMenu>().FirstOrDefault();
		if ( menu is null ) return;
		menu.OpenPublish( PicassoShareRules.StickerKind, OfferedChoice );
	}

	/// <summary>The design in <paramref name="code"/>, made safe; null when it can't be read.</summary>
	public static PicassoStickerDesign Read( string code )
	{
		if ( string.IsNullOrWhiteSpace( code ) ) return null;
		var reader = new PicassoStickerCode();
		var design = reader.Read( code );
		return design is null || reader.Errors.Count > 0 ? null : design.Sanitized();
	}

	/// <summary>Everything inside a sticker's code, a line each, for its page.</summary>
	public static List<string> Details( string code )
	{
		var lines = new List<string>();
		var design = Read( code );
		if ( design is null )
		{
			lines.Add( "Its contents couldn't be read." );
			return lines;
		}
		lines.Add( "Material: " + PicassoStickerMaterials.TitleOf( design.Material ) );
		lines.Add( "Layers: " + design.Layers.Count );
		if ( design.Reactions.Count > 0 ) lines.Add( "Reactions: " + design.Reactions.Count );
		if ( design.Effects.Count > 0 ) lines.Add( "Effects: " + design.Effects.Count );
		return lines;
	}

	/// <summary>Keeps the sticker in <paramref name="code"/> among your designs (shared as <paramref name="shareName"/>).</summary>
	public static string Keep( string code, string shareName )
	{
		var stickers = Game.ActiveScene.GetSystem<PicassoStickerSystem>();
		if ( stickers is null ) return "Stickers aren't available here.";
		var design = Read( code );
		if ( design is null ) return "“" + shareName + "” couldn't be read.";
		var kept = stickers.SaveDesign( design, "" );
		if ( string.IsNullOrEmpty( kept ) ) return "“" + shareName + "” couldn't be kept (you may have the most designs).";
		return "“" + kept + "” is in your sticker designs: place it from Stickers.";
	}
}
