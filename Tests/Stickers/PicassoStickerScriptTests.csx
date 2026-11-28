/// <summary>
/// Engine-free checks of stickers in scripts: effect scripts' <c>Stickers.*</c> calls queue the right calls (action,
/// value, seconds, sticker), and appearance code writes stickers and reads them back unchanged.
/// </summary>
public static class PicassoStickerScriptTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		EffectCalls( failures );
		Appearance( failures );
		return failures;
	}

	static void EffectCalls( List<string> failures )
	{
		var library = new PicassoFxLibrary();
		var program = new PicassoFxCompiler( library ).Compile( "Stickers.Flash( 0.4 );\nStickers.Glow( 2, 1 );\nStickers.Run( 1.5 );\nStickers.Material( \"Gold\", 2, 3 );\nStickers.Colour( Color.Red, 1 );\nStickers.Border( \"Sparks\", 1 );\n" );
		if ( !program.IsGood )
		{
			failures.Add( $"sticker calls don't compile: {program.Errors[0]}" );
			return;
		}

		var effect = new PicassoFxEffect();
		var machine = new PicassoFxMachine( library, program, effect );
		if ( !machine.Build( 30000 ) )
		{
			failures.Add( $"sticker calls fault: {machine.Fault}" );
			return;
		}

		var calls = effect.StickerCalls;
		if ( calls.Count != 6 )
		{
			failures.Add( $"{calls.Count} sticker calls queued, not 6" );
			return;
		}

		if ( calls[0].Action != "Flash" || calls[0].Index != -1 || Math.Abs( calls[0].Seconds - 0.4f ) > 0.001f ) failures.Add( "Flash call wrong" );
		if ( calls[1].Action != "Glow" || calls[1].Index != 0 ) failures.Add( "Glow on sticker 1 isn't index 0" );
		if ( calls[2].Action != "BorderRun" ) failures.Add( "Run isn't BorderRun" );
		if ( calls[3].Action != "Material" || calls[3].Value != "Gold" || calls[3].Index != 2 ) failures.Add( "Material call wrong" );
		if ( calls[4].Action != "Colour" || calls[4].Value != "#ff0000" ) failures.Add( $"Colour call wrong: {calls[4].Value}" );
		if ( calls[5].Action != "Effect" || !calls[5].Border || calls[5].Value != "Sparks" ) failures.Add( "Border call wrong" );
	}

	static void Appearance( List<string> failures )
	{
		var appearance = new PicassoAppearance();
		var p = new PicassoStickerPlacement();
		p.Sticker = "Picasso holo";
		p.Target = PicassoStickerPlacement.TargetWeapon;
		p.Key = "weapons/physgun/w_physgun.vmdl";
		p.Px = 4.25f;
		p.Pz = 1.5f;
		p.Nz = 1f;
		p.Size = 2.5f;
		p.Turn = 15f;
		p.Wear = 0.3f;
		p.Mirror = true;
		p.Material = PicassoStickerMaterials.Gold;
		p.Seed = 77;
		appearance.Stickers.Add( p );
		var code = new PicassoAppearanceWriter().Write( appearance, null );
		if ( !code.Contains( "Sticker( \"Picasso holo\" )" ) ) failures.Add( "appearance code doesn't write the sticker" );
		var result = new PicassoAppearanceReader().Read( code, null );
		if ( !result.IsGood )
		{
			failures.Add( $"appearance stickers don't read back: {result.FirstError()}" );
			return;
		}

		if ( result.Appearance.Stickers.Count != 1 )
		{
			failures.Add( $"{result.Appearance.Stickers.Count} stickers read back" );
			return;
		}

		var q = result.Appearance.Stickers[0];
		if ( q.Sticker != p.Sticker || q.Target != p.Target || q.Key != p.Key || q.Px != p.Px || q.Pz != p.Pz || q.Size != p.Size || q.Turn != p.Turn || q.Wear != p.Wear || !q.Mirror || q.Material != p.Material || q.Seed != p.Seed )
			failures.Add( "a sticker changes on its way through appearance code" );
	}
}
