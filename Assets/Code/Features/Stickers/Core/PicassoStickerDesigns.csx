/// <summary>
/// Finds the design a placement shows: a stock sticker by name, one of yours (<see cref="Library"/>) by name, or one
/// packed inline (another player's own design, a workshop sticker); with the placement's own material when it has one.
/// Also gets sets ready to send (your designs packed inline, so other players see them) and says which part of a
/// design its pictures depend on (<see cref="Pictured"/>: designs differing only in material, tint or reactions share
/// pictures).
/// </summary>
public sealed class PicassoStickerDesigns
{
	public PicassoStickerStock Stock { get; private set; } = new PicassoStickerStock();
	public PicassoStickerLibrary Library { get; set; } = new PicassoStickerLibrary();

	PicassoStickerCode _code = new PicassoStickerCode();
	PicassoShapePack _pack = new PicassoShapePack();
	Dictionary<string, PicassoStickerDesign> _read = new Dictionary<string, PicassoStickerDesign>();

	/// <summary>The design named or packed in <paramref name="p"/> (null when there is none), its material set when the placement picks one.</summary>
	public PicassoStickerDesign Of( PicassoStickerPlacement p )
	{
		var design = p.Packed ? Unpacked( p.Sticker ) : Named( p.Sticker );
		if ( design is null ) return null;
		if ( p.Material < 0 || p.Material == design.Material ) return design;
		var changed = design.Copy();
		changed.Material = p.Material;
		return changed;
	}

	/// <summary>A design by name: yours first, then stock; null for none.</summary>
	public PicassoStickerDesign Named( string name )
	{
		var at = Library.IndexOf( name ?? "" );
		if ( at >= 0 )
		{
			var saved = Library.Designs[at];
			var key = "own\n" + saved.Code;
			if ( _read.ContainsKey( key ) ) return _read[key];
			var design = _code.Read( saved.Code ).Sanitized();
			design.Name = saved.Name;
			Keep( key, design );
			return design;
		}

		return Stock.DesignOf( name );
	}

	PicassoStickerDesign Unpacked( string packed )
	{
		var key = "pack\n" + packed;
		if ( _read.ContainsKey( key ) ) return _read[key];
		var design = _pack.UnpackDesign( packed );
		Keep( key, design );
		return design;
	}

	void Keep( string key, PicassoStickerDesign design )
	{
		// A bounded cache: designs are small, but packed ones come from other players
		if ( _read.Count > 256 ) _read.Clear();
		_read[key] = design;
	}

	/// <summary>
	/// <paramref name="set"/> as others need it: each of your own designs packed inline (stock stays by name, others
	/// see the same stock), placements whose design can't be found dropped.
	/// </summary>
	public PicassoStickerSet ForSending( PicassoStickerSet set )
	{
		var sent = new PicassoStickerSet();
		sent.Character = set.Character;
		foreach ( var p in set.Placements )
		{
			if ( p.Packed || Stock.CodeOf( p.Sticker ) != "" && Library.IndexOf( p.Sticker ) < 0 )
			{
				sent.Placements.Add( p.Copy() );
				continue;
			}

			var design = Named( p.Sticker );
			if ( design is null ) continue;
			var copy = p.Copy();
			copy.Sticker = _pack.PackDesign( design );
			copy.Packed = true;
			sent.Placements.Add( copy );
		}

		return sent;
	}

	/// <summary>What a design's pictures depend on: its layers, border width and whether it is lenticular; the rest set to defaults.</summary>
	public static PicassoStickerDesign Pictured( PicassoStickerDesign design )
	{
		var d = new PicassoStickerDesign();
		d.Material = design.Material == PicassoStickerMaterials.Lenticular ? PicassoStickerMaterials.Lenticular : PicassoStickerMaterials.Paper;
		d.Border = design.Border;
		foreach ( var layer in design.Layers ) d.Layers.Add( layer );
		return d;
	}
}
