/// <summary>
/// Stickers as kept and sent: the placements in layer order (first at the bottom). Kept per character for the body and
/// cosmetics (<see cref="Character"/>, the body model they were placed on) and once for weapons; sent to other players
/// as one set carrying both, with every design it uses that isn't stock packed inline and the scripts of the effects
/// its stickers name (<see cref="Scripts"/>).
/// </summary>
public sealed class PicassoStickerSet
{
	public const int Version1 = 1;
	/// <summary>The most stickers a set holds (body, cosmetics and weapons together).</summary>
	public const int MostPlacements = 48;
	/// <summary>The most effect scripts a sent set carries, and their size.</summary>
	public const int MostScripts = 4;
	public const int MostScriptLength = 16384;

	public int Version { get; set; } = Version1;
	public string Character { get; set; } = "";
	public List<PicassoStickerPlacement> Placements { get; set; } = new List<PicassoStickerPlacement>();
	/// <summary>The scripts of effects its stickers name, when sent (other players don't have your effects library).</summary>
	public List<PicassoEffectShare> Scripts { get; set; } = new List<PicassoEffectShare>();

	public PicassoStickerSet Copy()
	{
		var set = new PicassoStickerSet();
		set.Version = Version;
		set.Character = Character;
		foreach ( var p in Placements ) set.Placements.Add( p.Copy() );
		foreach ( var s in Scripts ) set.Scripts.Add( Share( s.Name, s.Source ) );
		return set;
	}

	/// <summary>
	/// A copy held to the limits: at most <see cref="MostPlacements"/> placements, each sanitized, the unusable dropped;
	/// at most <see cref="MostScripts"/> named scripts of at most <see cref="MostScriptLength"/> characters.
	/// </summary>
	public PicassoStickerSet Sanitized()
	{
		var set = new PicassoStickerSet();
		set.Character = ( Character ?? "" ).Length > 260 ? "" : Character ?? "";
		foreach ( var p in Placements ?? new List<PicassoStickerPlacement>() )
		{
			if ( set.Placements.Count >= MostPlacements ) break;
			var clean = p is null ? null : p.Sanitized();
			if ( clean is not null ) set.Placements.Add( clean );
		}

		foreach ( var s in Scripts ?? new List<PicassoEffectShare>() )
		{
			if ( set.Scripts.Count >= MostScripts ) break;
			if ( s is null || ( s.Name ?? "" ) == "" || ( s.Name ?? "" ).Length > PicassoStickerDesign.MostNameLength ) continue;
			if ( ( s.Source ?? "" ).Length > MostScriptLength ) continue;
			set.Scripts.Add( Share( s.Name, s.Source ?? "" ) );
		}

		return set;
	}

	/// <summary>An effect script by name ("" for none).</summary>
	public string ScriptOf( string name )
	{
		foreach ( var s in Scripts )
		{
			if ( s.Name == name ) return s.Source ?? "";
		}

		return "";
	}

	static PicassoEffectShare Share( string name, string source )
	{
		var share = new PicassoEffectShare();
		share.Name = name;
		share.Source = source;
		return share;
	}
}
