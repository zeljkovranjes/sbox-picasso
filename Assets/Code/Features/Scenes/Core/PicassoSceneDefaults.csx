/// <summary>
/// "Use this look for every … I spawn": one player's design per kind of thing, engine-free. A thing's identity is its
/// source ("prop:models/…vmdl", "mount:…", "entity:…prefab", "npc:…"), the same for every copy the spawn menu or a tool
/// makes. A design is the item's design fields only (<see cref="DesignOf"/>: tint, material, finish, own effects,
/// weapon, code, look, animation, effects, cosmetics, paint), never its place or physics. Kept on the player's machine
/// (a file), sent to the host, which applies it to that player's later spawns of the same thing with the usual checks.
/// </summary>
public sealed class PicassoSceneDefaults
{
	public const int MostDefaults = 48;
	public const int MostIdent = 200;
	public const int MostDesign = 120000;

	public List<string> Idents { get; set; } = new List<string>();
	public List<string> Designs { get; set; } = new List<string>();

	/// <summary>The design kept for <paramref name="ident"/> (an item record), or "".</summary>
	public string Of( string ident )
	{
		var at = Idents.IndexOf( ident ?? "" );
		return at >= 0 ? Designs[at] : "";
	}

	/// <summary>Keeps <paramref name="design"/> for <paramref name="ident"/>; why not, in words, or "".</summary>
	public string Set( string ident, string design )
	{
		if ( !SafeIdent( ident ) ) return "This can't have a default look.";
		design = design ?? "";
		if ( design.Length > MostDesign ) return "This look is too large to keep as a default.";
		var at = Idents.IndexOf( ident );
		if ( at >= 0 )
		{
			Designs[at] = design;
			return "";
		}
		if ( Idents.Count >= MostDefaults ) return "You keep " + MostDefaults + " default looks already. Clear one first.";
		Idents.Add( ident );
		Designs.Add( design );
		return "";
	}

	public void Clear( string ident )
	{
		var at = Idents.IndexOf( ident ?? "" );
		if ( at < 0 ) return;
		Idents.RemoveAt( at );
		Designs.RemoveAt( at );
	}

	/// <summary>An identity a default may be kept for: a source with a kind before its colon, printable, not too long.</summary>
	public static bool SafeIdent( string ident )
	{
		if ( string.IsNullOrEmpty( ident ) || ident.Length > MostIdent || ident.IndexOf( ':' ) <= 0 ) return false;
		for ( int i = 0; i < ident.Length; i++ )
			if ( ident[i] < 32 || ident[i] == ';' || ident[i] == '\n' ) return false;
		return true;
	}

	/// <summary>Only <paramref name="item"/>'s design, as an item (kind and source kept so it reads back).</summary>
	public static PicassoSceneItem DesignOf( PicassoSceneItem item )
	{
		var design = new PicassoSceneItem();
		design.Kind = item.Kind;
		design.Source = item.Source;
		CopyDesign( item, design );
		return design;
	}

	/// <summary>Puts <paramref name="design"/>'s design fields on <paramref name="item"/> (its place and physics stay).</summary>
	public static void CopyDesign( PicassoSceneItem design, PicassoSceneItem item )
	{
		item.Tint = design.Tint;
		item.Material = design.Material;
		item.Finish = design.Finish;
		item.OwnFx = design.OwnFx;
		item.Weapon = design.Weapon;
		item.Skin = design.Skin;
		item.Look = design.Look;
		item.Animation = design.Animation;
		item.AnimationName = design.AnimationName;
		item.Effects = design.Effects;
		item.Cosmetics = design.Cosmetics;
		item.PaintCode = design.PaintCode;
	}

	// ---- Text: a line per default, "i=<ident>;d=<design record>;"

	public string Write()
	{
		var b = new System.Text.StringBuilder();
		for ( int i = 0; i < Idents.Count; i++ )
			b.Append( "i=" ).Append( PicassoSceneText.Escape( Idents[i] ) ).Append( ";d=" ).Append( PicassoSceneText.Escape( Designs[i] ) ).Append( ";\n" );
		return b.ToString();
	}

	public static PicassoSceneDefaults Read( string text )
	{
		var defaults = new PicassoSceneDefaults();
		if ( string.IsNullOrEmpty( text ) ) return defaults;
		var lines = text.Split( '\n' );
		for ( int i = 0; i < lines.Length; i++ )
		{
			if ( lines[i].Trim() == "" ) continue;
			var f = PicassoSceneText.Fields( lines[i] );
			defaults.Set( PicassoSceneText.Get( f, "i" ), PicassoSceneText.Get( f, "d" ) );
		}
		return defaults;
	}
}
