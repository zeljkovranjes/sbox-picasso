/// <summary>
/// Engine-free checks of sticker undo across your set and weapon skins (each step gives back what it changed, redo
/// puts it again, a new step forgets the redo) and of designs a skin carries as code (packed for showing, the same as
/// the design packs; code that doesn't read packs to nothing).
/// </summary>
public static class PicassoStickerHistoryTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Steps( failures );
		Carried( failures );
		return failures;
	}

	static PicassoStickerPlacement Placed( string name, float x )
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = name;
		p.Target = PicassoStickerPlacement.TargetWeapon;
		p.Px = x;
		return p;
	}

	static void Steps( List<string> failures )
	{
		var history = new PicassoStickerHistory();
		var set = new PicassoStickerSet();
		set.Placements.Add( Placed( "Star", 1f ) );
		history.Keep( set );
		var skin = new List<PicassoStickerPlacement>();
		skin.Add( Placed( "Picasso holo", 2f ) );
		history.KeepSkin( "weapons/a.vmdl", 1, skin );
		// Kept as copies: changing the originals changes no step
		skin[0].Px = 9f;
		set.Placements.Clear();

		var next = history.NextUndo;
		if ( next is null || !next.OnSkin || next.Key != "weapons/a.vmdl" || next.Skin != 1 ) failures.Add( "the last step isn't the skin's" );
		var now = PicassoStickerStep.OfSkin( "weapons/a.vmdl", 1, skin );
		var back = history.Undo( now );
		if ( back is null || back.Stickers.Count != 1 || back.Stickers[0].Px != 2f ) failures.Add( "undo doesn't give the skin's stickers back as they were" );
		if ( history.NextRedo is null || history.NextRedo.Stickers[0].Px != 9f ) failures.Add( "redo doesn't keep the skin's stickers as they were undone" );

		var setNext = history.NextUndo;
		if ( setNext is null || setNext.OnSkin ) failures.Add( "the first step isn't the set's" );
		var setBack = history.Undo( PicassoStickerStep.OfSet( set ) );
		if ( setBack is null || setBack.Set.Placements.Count != 1 ) failures.Add( "undo doesn't give the set back" );
		if ( history.CanUndo ) failures.Add( "steps left after undoing both" );

		var again = history.Redo( PicassoStickerStep.OfSet( setBack.Set ) );
		if ( again is null || again.OnSkin || again.Set.Placements.Count != 0 ) failures.Add( "redo doesn't put the set's step again" );
		history.Keep( set );
		if ( history.CanRedo ) failures.Add( "a new step keeps what could be redone" );
		for ( var i = 0; i < PicassoStickerHistory.MostSteps + 5; i++ ) history.KeepSkin( "k", 0, skin );
		if ( history.Steps != PicassoStickerHistory.MostSteps ) failures.Add( $"{history.Steps} steps kept, not {PicassoStickerHistory.MostSteps}" );
	}

	static void Carried( List<string> failures )
	{
		var designs = new PicassoStickerDesigns();
		var name = designs.Stock.Names()[0];
		var code = designs.Stock.CodeOf( name );
		var packed = designs.PackCode( code );
		if ( packed == "" )
		{
			failures.Add( $"stock {name}'s code packs to nothing" );
			return;
		}

		var p = Placed( packed, 0f );
		p.Packed = true;
		var shown = designs.Of( p );
		var own = designs.Stock.DesignOf( name );
		if ( shown is null || own is null || shown.Layers.Count != own.Layers.Count || shown.Material != own.Material ) failures.Add( $"{name} carried as code doesn't show as itself" );
		if ( designs.PackCode( "Sticker.Layer( nothing );" ) != "" ) failures.Add( "code that doesn't read packs" );
		if ( designs.PackCode( "" ) != "" ) failures.Add( "no code packs" );
	}
}
