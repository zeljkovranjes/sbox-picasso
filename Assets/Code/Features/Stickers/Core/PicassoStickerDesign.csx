/// <summary>
/// A sticker as made: its name, the layers printed on it (shapes in colours), what it is printed on
/// (<see cref="PicassoStickerMaterials"/>) and how (tint; how strong the holo or sparkle is; the holo pattern's scale;
/// how dense the flakes; how bright its cut edge), its die-cut border (a width in sticker units and a colour), what it
/// does when things happen (<see cref="Reactions"/>) and the effects worn on it (<see cref="Effects"/>). Read and
/// written as code by <see cref="PicassoStickerCode"/>, drawn by <see cref="PicassoStickerRaster"/>.
/// </summary>
public sealed class PicassoStickerDesign
{
	public const int MostLayers = 24;
	public const int MostReactions = 8;
	public const int MostEffects = 4;
	public const float MostBorder = 0.15f;
	public const int MostNameLength = 32;

	public string Name { get; set; } = "";
	public int Material { get; set; }
	public string Tint { get; set; } = "#ffffff";
	/// <summary>How strong the holo rainbow, sparkle or shine is, 0 to 1.</summary>
	public float Strength { get; set; } = 1f;
	/// <summary>The holo pattern's or flakes' scale, 0.25 to 4.</summary>
	public float Pattern { get; set; } = 1f;
	/// <summary>How dense the glitter flakes are, 0 to 1.</summary>
	public float Flakes { get; set; } = 0.5f;
	/// <summary>How bright the cut edge catches the light, 0 to 1.</summary>
	public float Edge { get; set; } = 0.3f;
	public float Border { get; set; }
	public string BorderColour { get; set; } = "#ffffff";
	public List<PicassoStickerLayer> Layers { get; set; } = new List<PicassoStickerLayer>();
	public List<PicassoStickerReaction> Reactions { get; set; } = new List<PicassoStickerReaction>();
	public List<PicassoStickerAttach> Effects { get; set; } = new List<PicassoStickerAttach>();

	public PicassoStickerLayer AddLayer( PicassoShape shape, string colour )
	{
		var layer = new PicassoStickerLayer();
		layer.Shape = shape;
		layer.Colour = colour;
		Layers.Add( layer );
		return layer;
	}

	/// <summary>Whether it has a second image (a lenticular one with layers on its back).</summary>
	public bool HasBack()
	{
		if ( Material != PicassoStickerMaterials.Lenticular ) return false;
		foreach ( var layer in Layers )
		{
			if ( layer.Back ) return true;
		}

		return false;
	}

	public PicassoStickerDesign Copy()
	{
		var d = new PicassoStickerDesign();
		d.Name = Name;
		d.Material = Material;
		d.Tint = Tint;
		d.Strength = Strength;
		d.Pattern = Pattern;
		d.Flakes = Flakes;
		d.Edge = Edge;
		d.Border = Border;
		d.BorderColour = BorderColour;
		foreach ( var l in Layers ) d.Layers.Add( l.Copy() );
		foreach ( var r in Reactions ) d.Reactions.Add( r.Copy() );
		foreach ( var e in Effects ) d.Effects.Add( e.Copy() );
		return d;
	}

	/// <summary>
	/// A copy held to the limits: name cut, material known, numbers finite and in range, colours valid (white
	/// otherwise), at most <see cref="MostLayers"/> layers (each shape sanitized), reactions with known events and
	/// actions, at most <see cref="MostEffects"/> effects.
	/// </summary>
	public PicassoStickerDesign Sanitized()
	{
		var d = new PicassoStickerDesign();
		d.Name = Cut( Name, MostNameLength );
		d.Material = Material >= 0 && Material < PicassoStickerMaterials.Count ? Material : 0;
		d.Tint = PicassoStickerMaterials.IsColour( Tint ) ? Tint.ToLowerInvariant() : "#ffffff";
		d.Strength = Range( Strength, 0f, 1f, 1f );
		d.Pattern = Range( Pattern, 0.25f, 4f, 1f );
		d.Flakes = Range( Flakes, 0f, 1f, 0.5f );
		d.Edge = Range( Edge, 0f, 1f, 0.3f );
		d.Border = Range( Border, 0f, MostBorder, 0f );
		d.BorderColour = PicassoStickerMaterials.IsColour( BorderColour ) ? BorderColour.ToLowerInvariant() : "#ffffff";
		foreach ( var l in Layers )
		{
			if ( d.Layers.Count >= MostLayers ) break;
			var layer = new PicassoStickerLayer();
			layer.Shape = ( l.Shape ?? new PicassoShape() ).Sanitized();
			layer.Colour = PicassoStickerMaterials.IsColour( l.Colour ) ? l.Colour.ToLowerInvariant() : "#ffffff";
			layer.Opacity = Range( l.Opacity, 0f, 1f, 1f );
			layer.Foil = l.Foil;
			layer.Back = l.Back;
			d.Layers.Add( layer );
		}

		foreach ( var r in Reactions )
		{
			if ( d.Reactions.Count >= MostReactions ) break;
			if ( !PicassoStickerReaction.IsEvent( r.Event ) || !PicassoStickerReaction.IsAction( r.Action ) ) continue;
			var reaction = r.Copy();
			reaction.Key = Cut( r.Key, 1 ).ToLowerInvariant();
			reaction.Value = Cut( r.Value, MostNameLength );
			reaction.Seconds = Range( r.Seconds, 0.05f, PicassoStickerReaction.MostSeconds, 0.5f );
			d.Reactions.Add( reaction );
		}

		foreach ( var e in Effects )
		{
			if ( d.Effects.Count >= MostEffects ) break;
			var attach = e.Copy();
			attach.Effect = Cut( e.Effect, MostNameLength );
			attach.X = Range( e.X, -1.2f, 1.2f, 0f );
			attach.Y = Range( e.Y, -1.2f, 1.2f, 0f );
			if ( attach.Effect != "" ) d.Effects.Add( attach );
		}

		return d;
	}

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}

	static float Range( float value, float low, float high, float otherwise )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return otherwise;
		return Math.Clamp( value, low, high );
	}
}
