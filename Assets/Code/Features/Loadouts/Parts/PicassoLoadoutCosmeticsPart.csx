/// <summary>
/// The cosmetics worn with their places, colours, finishes and brush strokes, your s&box avatar's own items among them
/// (with their edits), and which avatar items are taken off. An item that isn't here (a workshop cosmetic you don't
/// have, a deleted one) or that the server blocks is left out and named in the note. Older loadouts hold only the worn
/// list: applied, your avatar's items come back as made.
/// </summary>
public sealed class PicassoLoadoutCosmeticsPart : PicassoLoadoutPart
{
	public override string Key() => "cosmetics";
	public override string Title() => "Cosmetics";
	public override string Icon() => "/ui/badges/dresser.svg";
	public override int Order() => 20;
	public override string Capability() => PicassoAdminCapability.Cosmetics;

	public override string Export( Scene scene )
	{
		var dresser = scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null ) return "";
		var saved = new PicassoCosmetics();
		saved.Worn = dresser.Cosmetics.Worn;
		saved.Removed = dresser.AvatarRemoved;
		return Json.Serialize( saved );
	}

	public override string Apply( Scene scene, string text )
	{
		var dresser = scene.GetSystem<PicassoDresserSystem>();
		if ( dresser is null ) return "";
		var saved = Read( text );
		var rules = scene.GetSystem<PicassoServerRulesSystem>();
		var catalog = dresser.Catalog;
		var known = catalog is not null && catalog.Items is not null && catalog.Items.Count > 0;
		var kept = new List<PicassoCosmetic>();
		var missing = new List<string>();
		var blocked = "";
		foreach ( var cosmetic in saved.Worn )
		{
			var item = cosmetic.Item ?? "";
			if ( item == "" ) continue;
			if ( known && catalog.Resolve( item ) is null && !IsWorn( dresser, item ) )
			{
				missing.Add( NameOf( item ) );
				continue;
			}
			var why = rules is null ? "" : rules.ItemRefusal( PicassoAdminItemKind.Cosmetic, item, Connection.Local ) ?? "";
			if ( why != "" )
			{
				missing.Add( NameOf( item ) );
				blocked = why;
				continue;
			}
			kept.Add( cosmetic );
		}
		dresser.WearAll( kept );
		dresser.SetAvatarRemoved( saved.Removed );

		if ( missing.Count == 0 ) return "";
		var note = $"Cosmetics left out: {string.Join( ", ", missing )}";
		return note + (blocked != "" ? $" ({blocked})" : " (not installed here)") + ".";
	}

	public override string Describe( string text )
	{
		var saved = Read( text );
		var count = saved.Worn.Count;
		var worn = count == 0 ? "No cosmetics" : count == 1 ? "1 cosmetic" : $"{count} cosmetics";
		var off = saved.Removed.Count;
		return off == 0 ? worn : worn + $", {off} of your avatar's off";
	}

	// The section: {Worn, Removed}, or (older loadouts) the worn list alone
	static PicassoCosmetics Read( string text )
	{
		var empty = new PicassoCosmetics();
		if ( string.IsNullOrWhiteSpace( text ) ) return empty;
		try
		{
			var cosmetics = text.TrimStart().StartsWith( "[" )
				? Json.Deserialize<PicassoCosmetics>( "{\"Worn\":" + text + "}" )
				: Json.Deserialize<PicassoCosmetics>( text );
			if ( cosmetics is null ) return empty;
			if ( cosmetics.Worn is null ) cosmetics.Worn = new List<PicassoCosmetic>();
			if ( cosmetics.Removed is null ) cosmetics.Removed = new List<string>();
			return cosmetics;
		}
		catch ( Exception e )
		{
			Log.Warning( $"Picasso loadouts: couldn't read cosmetics: {e.Message}" );
		}
		return empty;
	}

	static bool IsWorn( PicassoDresserSystem dresser, string item )
	{
		foreach ( var cosmetic in dresser.Cosmetics.Worn )
			if ( cosmetic.Item == item ) return true;
		return false;
	}

	// "models/citizen_clothes/hat/beanie/beanie.clothing" → "beanie"
	static string NameOf( string item )
	{
		var name = item.Replace( '\\', '/' );
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.IndexOf( '.' );
		return dot > 0 ? name.Substring( 0, dot ) : name;
	}
}
