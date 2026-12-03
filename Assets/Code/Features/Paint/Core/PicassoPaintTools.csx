/// <summary>
/// The painting tools. The first seven as they always were (their names are in saved strokes and skin code): Brush
/// (soft, builds up), Airbrush (wide, feathered, a light mist that builds slowly), Spray (a scatter of fine dots), Marker
/// (a hard thin line), Glow (a bright core in a soft halo of the colour, like neon), Fill (the whole part), Eraser (soft,
/// takes paint away). Then Pencil (thin, hard, a little graphite grain), Calligraphy (a flat nib at 45 degrees: thick one
/// way, thin the other), Crayon (waxy, the paper's grain breaking it up), Watercolour (a wide, soft, thin wash with a
/// little grain), and the shapes' two: Outline (a shape's points joined corner to corner) and Shape (a shape filled).
/// </summary>
public sealed class PicassoPaintTools
{
	public List<PicassoPaintTool> All { get; set; } = new List<PicassoPaintTool>();

	public PicassoPaintTools()
	{
		Add( "brush", "Brush", 1f, true, 0f, 0.35f, 0.25f, false, false, false, false );
		Add( "airbrush", "Airbrush", 2f, false, 1f, 0.1f, 0.3f, false, false, false, false );
		Add( "spray", "Spray paint", 1.8f, false, 0f, 0.6f, 0.5f, true, false, false, false );
		Add( "marker", "Marker", 0.3f, false, 0f, 1f, 0.2f, false, false, false, false );
		Add( "glow", "Glow", 1.6f, false, 1f, 0.25f, 0.2f, false, false, false, true );
		Add( "fill", "Fill the part", 1f, false, 0f, 1f, 1f, false, false, true, false );
		Add( "eraser", "Eraser", 1f, true, 0f, 0.6f, 0.25f, false, true, false, false );
		Add( "pencil", "Pencil", 0.2f, false, 0.1f, 0.85f, 0.2f, false, false, false, false ).Grain = 0.3f;
		Add( "calligraphy", "Calligraphy pen", 1f, false, 0.1f, 1f, 0.06f, false, false, false, false ).Flat = 0.25f;
		Add( "crayon", "Crayon", 0.8f, false, 0.15f, 0.9f, 0.2f, false, false, false, false ).Grain = 0.65f;
		Add( "watercolour", "Watercolour", 1.4f, false, 0.75f, 0.12f, 0.15f, false, false, false, false ).Grain = 0.25f;
		Add( "outline", "Shape outline", 0.35f, false, 0.15f, 1f, 0.2f, false, false, false, false ).Outlines = true;
		Add( "shape", "Filled shape", 1f, false, 0f, 1f, 1f, false, false, false, false ).Solid = true;
	}

	/// <summary>The first tool, picked when the page opens.</summary>
	public PicassoPaintTool Default => All[0];

	/// <summary>The tool named so, or the default.</summary>
	public PicassoPaintTool Find( string name )
	{
		foreach ( var tool in All )
			if ( tool.Name == name ) return tool;
		return Default;
	}

	PicassoPaintTool Add( string name, string title, float sizeScale, bool soft, float feather, float flow, float spacing, bool scatters, bool erases, bool fills, bool glows )
	{
		var tool = new PicassoPaintTool();
		tool.Name = name;
		tool.Title = title;
		tool.SizeScale = sizeScale;
		tool.Soft = soft;
		tool.Feather = feather;
		tool.Flow = flow;
		tool.Spacing = spacing;
		tool.Scatters = scatters;
		tool.Erases = erases;
		tool.Fills = fills;
		tool.Glows = glows;
		All.Add( tool );
		return tool;
	}
}
