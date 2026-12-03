/// <summary>
/// Engine-free checks of "Use this look for every … I spawn" and "Back to original": the per-kind defaults store
/// (set, update, clear, the cap, bad identities, a round trip with awkward text), a design carrying only design fields,
/// and Plain keeping what a thing is while dropping every design.
/// </summary>
public static class PicassoSceneDefaultsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new PicassoSceneDefaults();

		// A balloon's design: tint, finish-free, code with awkward characters; its place and physics never kept
		var balloon = new PicassoSceneItem();
		balloon.Kind = PicassoSceneRules.Prop;
		balloon.Source = "entity:entities/balloon/balloon.prefab";
		balloon.Name = "Balloon";
		balloon.X = 120f;
		balloon.Frozen = false;
		balloon.Tint = "#ff2040";
		balloon.Skin = "Prop.Color = Color.Parse( \"#ff2040\" ); a=b; c%d\nnext";
		balloon.Effects = "fx;1";
		var design = PicassoSceneDefaults.DesignOf( balloon );
		Check( failures, "design keeps the tint", design.Tint == "#ff2040" );
		Check( failures, "design keeps the code", design.Skin == balloon.Skin );
		Check( failures, "design drops the place", design.X == 0f );
		Check( failures, "design keeps what it is", design.Source == balloon.Source );

		var text = PicassoSceneText.WriteItem( design, true );
		Check( failures, "set", store.Set( balloon.Source, text ) == "" );
		Check( failures, "of", store.Of( balloon.Source ) == text );
		Check( failures, "update keeps one", store.Set( balloon.Source, text + "x" ) == "" && store.Idents.Count == 1 );
		store.Set( balloon.Source, text );

		// Bad identities and the cap
		Check( failures, "no kind refused", store.Set( "models/box.vmdl", "x" ) != "" );
		Check( failures, "semicolon refused", store.Set( "prop:a;b", "x" ) != "" );
		Check( failures, "too large refused", store.Set( "prop:big.vmdl", new string( 'x', PicassoSceneDefaults.MostDesign + 1 ) ) != "" );
		for ( int i = 0; i < PicassoSceneDefaults.MostDefaults + 5; i++ ) store.Set( "prop:models/p" + i + ".vmdl", "d" );
		Check( failures, "cap holds", store.Idents.Count == PicassoSceneDefaults.MostDefaults );

		// Round trip, then the design read back puts the tint and code on a fresh spawn of the same thing
		var back = PicassoSceneDefaults.Read( store.Write() );
		Check( failures, "round trip count", back.Idents.Count == store.Idents.Count );
		var read = PicassoSceneText.ReadItem( back.Of( balloon.Source ) );
		var fresh = new PicassoSceneItem();
		fresh.Kind = PicassoSceneRules.Prop;
		fresh.Source = balloon.Source;
		fresh.X = 999f;
		PicassoSceneDefaults.CopyDesign( read, fresh );
		Check( failures, "applied tint", fresh.Tint == "#ff2040" );
		Check( failures, "applied code", fresh.Skin == balloon.Skin );
		Check( failures, "applied effects", fresh.Effects == "fx;1" );
		Check( failures, "applied keeps the place", fresh.X == 999f );

		// Clear: new ones come out as made
		back.Clear( balloon.Source );
		Check( failures, "cleared", back.Of( balloon.Source ) == "" );

		// Plain: what it is and how it stands, no design
		var plain = PicassoSceneRules.Plain( balloon );
		Check( failures, "plain keeps source", plain.Source == balloon.Source && plain.X == 120f && !plain.Frozen );
		Check( failures, "plain has no design", !PicassoSceneRules.IsDesigned( plain ) );
		Check( failures, "balloon is designed", PicassoSceneRules.IsDesigned( balloon ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( what );
	}
}
