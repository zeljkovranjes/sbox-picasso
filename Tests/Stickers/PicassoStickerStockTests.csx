/// <summary>
/// Engine-free checks of the stock library and of placing: every stock sticker reads with no mistakes, round-trips
/// through code and packing, draws something, names are unique, there are at least 30 across all eight materials; a
/// placement's box rows put its point in the middle of the box, run x into the surface, y across and z up (mirror and
/// turn too), map onto another model's bounds, and placements are held to their limits.
/// </summary>
public static class PicassoStickerStockTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Stock( failures );
		Frames( failures );
		Placements( failures );
		return failures;
	}

	static void Stock( List<string> failures )
	{
		var stock = new PicassoStickerStock();
		var names = stock.Names();
		if ( names.Count < 30 ) failures.Add( $"only {names.Count} stock stickers" );
		var seen = new HashSet<string>();
		var materials = new HashSet<int>();
		var code = new PicassoStickerCode();
		var pack = new PicassoShapePack();
		foreach ( var name in names )
		{
			if ( !seen.Add( name ) ) failures.Add( $"stock name twice: {name}" );
			var source = stock.CodeOf( name );
			var design = code.Read( source );
			if ( code.Errors.Count > 0 )
			{
				failures.Add( $"stock {name}: {code.Errors[0]}" );
				continue;
			}

			if ( design.Name != name ) failures.Add( $"stock {name} reads as {design.Name}" );
			if ( design.Layers.Count == 0 ) failures.Add( $"stock {name} has no layers" );
			materials.Add( design.Material );
			var written = code.Write( design, "Sticker" );
			if ( code.Write( code.Read( written ), "Sticker" ) != written ) failures.Add( $"stock {name} code round trip" );
			var packed = pack.PackDesign( design );
			var back = pack.UnpackDesign( packed );
			if ( back is null || pack.PackDesign( back ) != packed ) failures.Add( $"stock {name} pack round trip" );
			var raster = new PicassoStickerRaster();
			raster.Begin( design, 48 );
			raster.Run();
			var covered = 0;
			for ( var i = 3; i < raster.Colour.Length; i += 4 )
			{
				if ( raster.Colour[i] > 128 ) covered++;
			}

			if ( covered < 48 * 48 / 10 ) failures.Add( $"stock {name} draws too little ({covered} pixels)" );
			if ( raster.Errors.Count > 0 ) failures.Add( $"stock {name}: {raster.Errors[0]}" );
			if ( design.Material == PicassoStickerMaterials.Lenticular && !design.HasBack() ) failures.Add( $"lenticular {name} has no back" );
		}

		if ( materials.Count != PicassoStickerMaterials.Count ) failures.Add( $"stock covers {materials.Count} of {PicassoStickerMaterials.Count} materials" );
		if ( stock.DesignOf( "Nope" ) is not null ) failures.Add( "unknown stock should be null" );
		if ( stock.DesignOf( "Lucky star" ) is null ) failures.Add( "Lucky star should be stock" );
	}

	static float[] Box( float[] rows, float x, float y, float z )
	{
		return new float[]
		{
			rows[0] * x + rows[1] * y + rows[2] * z + rows[3],
			rows[4] * x + rows[5] * y + rows[6] * z + rows[7],
			rows[8] * x + rows[9] * y + rows[10] * z + rows[11],
		};
	}

	static void Near( List<string> failures, string what, float got, float want )
	{
		if ( Math.Abs( got - want ) > 0.001f ) failures.Add( $"{what}: got {got}, wanted {want}" );
	}

	static void Frames( List<string> failures )
	{
		var p = new PicassoStickerPlacement();
		p.Px = 10f; p.Py = 2f; p.Pz = 30f;
		// A wall facing +x
		p.Nx = 1f; p.Ny = 0f; p.Nz = 0f;
		p.Size = 4f;
		var rows = PicassoStickerFrame.Rows( p );
		var middle = Box( rows, 10f, 2f, 30f );
		Near( failures, "middle x", middle[0], 0f );
		Near( failures, "middle y", middle[1], 0f );
		Near( failures, "middle z", middle[2], 0f );
		// Into the wall (−x) is +x in the box; half the art's width up (+z) is up the box by 1 / (2 × extent)
		var inside = Box( rows, 9f, 2f, 30f );
		if ( inside[0] <= 0f ) failures.Add( "x should run into the surface" );
		var up = Box( rows, 10f, 2f, 32f );
		Near( failures, "up", up[2], 2f / ( 4f * PicassoStickerRaster.Extent ) );
		// Seen from the front (from +x, looking back along −x, y to the left as s&box has it), the viewer's right is +y
		var right = Box( rows, 10f, 4f, 30f );
		if ( right[1] <= 0f ) failures.Add( $"across should run to the viewer's right, got {right[1]}" );
		p.Mirror = true;
		var mirrored = Box( PicassoStickerFrame.Rows( p ), 10f, 4f, 30f );
		if ( mirrored[1] >= 0f ) failures.Add( "a mirror should flip across" );
		p.Mirror = false;
		p.Turn = 90f;
		var turned = Box( PicassoStickerFrame.Rows( p ), 10f, 2f, 32f );
		if ( Math.Abs( turned[2] ) > 0.001f || Math.Abs( turned[1] ) < 0.1f ) failures.Add( "a quarter turn should put up across" );
		// A floor facing up still gets a frame
		var floor = new PicassoStickerPlacement();
		floor.Nx = 0f; floor.Ny = 0f; floor.Nz = 1f;
		var f = PicassoStickerFrame.Rows( floor );
		var down = Box( f, 0f, 0f, -1f );
		if ( down[0] <= 0f ) failures.Add( "a floor sticker presses down" );
		// PointOf: the art's top middle lies up the surface by half the size
		p.Turn = 0f;
		var top = PicassoStickerFrame.PointOf( p, 0f, 1f );
		Near( failures, "point of the top", top[2], 32f );
		Near( failures, "point stays on the plane", top[0], 10f );
		// Mapped onto a model twice the size: the same share of the way along maps to the same place in the box
		var from = new float[] { 0f, -5f, 0f, 20f, 5f, 40f };
		var to = new float[] { 0f, -10f, 0f, 40f, 10f, 80f };
		var mapped = PicassoStickerFrame.Mapped( rows, from, to );
		var there = Box( mapped, 20f, 4f, 60f );
		Near( failures, "mapped middle x", there[0], 0f );
		Near( failures, "mapped middle y", there[1], 0f );
		Near( failures, "mapped middle z", there[2], 0f );
	}

	static void Placements( List<string> failures )
	{
		var p = new PicassoStickerPlacement();
		p.Sticker = "Lucky star";
		p.Target = PicassoStickerPlacement.TargetWeapon;
		p.Key = "weapons/m4a1/w_m4a1.vmdl";
		p.Nx = float.NaN; p.Ny = 3f; p.Nz = 4f;
		p.Size = 100f;
		p.Wear = 2f;
		p.Material = 42;
		var s = p.Sanitized();
		if ( s is null ) { failures.Add( "placement should sanitize" ); return; }
		Near( failures, "normal y", s.Ny, 0.6f );
		Near( failures, "normal z", s.Nz, 0.8f );
		if ( s.Size != PicassoStickerPlacement.MaxSize || s.Wear != 1f || s.Material != -1 ) failures.Add( "placement limits" );
		var bad = p.Copy();
		bad.Target = 9;
		if ( bad.Sanitized() is not null ) failures.Add( "an unknown target should be refused" );
		var empty = p.Copy();
		empty.Sticker = "";
		if ( empty.Sanitized() is not null ) failures.Add( "a placement needs a sticker" );
	}
}
