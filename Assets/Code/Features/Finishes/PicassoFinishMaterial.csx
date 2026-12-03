/// <summary>
/// Puts a finish on a copy of <see cref="MaterialPath"/> (<c>shaders/picasso/picasso_finish.shader</c>). Weapon skins'
/// surfaces (<see cref="PicassoItemSurface"/>) use it for any finish whose <see cref="PicassoItemFinish.Extras"/> are
/// active: they make the copy once, set their own colour, metalness, glow and pattern on it as on the engine's
/// materials, then call <see cref="Apply"/> for the rest. Everything that moves runs in the shader from the engine's
/// clock, so nothing is set per frame. <see cref="Make"/> is the whole recipe for a material that stands alone (props,
/// the editor's material ball).
/// </summary>
public static class PicassoFinishMaterial
{
	/// <summary>The material every finish copy starts from (its layer textures bound).</summary>
	public const string MaterialPath = "materials/picasso_finish.vmat";

	/// <summary>The surface basis that means this material (beside Shiny, Plain, Glass and the skins' Glow).</summary>
	public const string Basis = "Studio";

	/// <summary>The roughness a finish without its own starts at: shiny or plain.</summary>
	public const float ShinyRoughness = 0.25f;
	public const float PlainRoughness = 0.6f;

	/// <summary>
	/// Sets <paramref name="finish"/>'s roughness (<paramref name="roughness"/>, below 0 for its base's own) and every
	/// extra (iridescence, holographic, layer, motion) on <paramref name="material"/>. A handful of values; call when the
	/// finish changes, not per frame.
	/// </summary>
	public static void Apply( Material material, PicassoItemFinish finish, float roughness )
	{
		if ( material is null || finish is null ) return;
		var extras = finish.Extras;
		var plain = finish.Base == PicassoItemFinish.Plain;
		material.Set( "g_flFinishRoughness", roughness >= 0f ? Math.Clamp( roughness, 0.02f, 1f ) : plain ? PlainRoughness : ShinyRoughness );
		material.Set( "g_flIridescence", extras.Iridescence );
		material.Set( "g_flFilm", extras.Film );
		material.Set( "g_flHolographic", extras.Holographic );
		material.Set( "g_flFinishLayer", (float)extras.Layer );
		material.Set( "g_vLayerColour", ColourOf( extras.LayerColour ) );
		material.Set( "g_flLayerAmount", extras.LayerAmount );
		material.Set( "g_flLayerScale", extras.LayerScale );
		material.Set( "g_flLayerMode", (float)extras.LayerMode );
		material.Set( "g_flMotion", (float)extras.Motion );
		material.Set( "g_flSpeed", extras.Speed );
		material.Set( "g_flDirection", extras.Direction );
	}

	/// <summary>A new material for <paramref name="finish"/> alone (its colour, metalness and glow too); null when the base material won't load.</summary>
	public static Material Make( PicassoItemFinish finish )
	{
		var made = Material.Load( MaterialPath )?.CreateCopy();
		if ( made is null ) return null;
		Fill( made, finish );
		return made;
	}

	/// <summary>Sets all of <paramref name="finish"/> on a material made by <see cref="Make"/> (the editor's ball, changed in place).</summary>
	public static void Fill( Material material, PicassoItemFinish finish )
	{
		if ( material is null || finish is null ) return;
		var colour = ColourOf( finish.Colour );
		material.Set( "g_vColorTint", colour );
		material.Set( "g_flMetalness", Math.Clamp( finish.Metalness, 0f, 1f ) );
		var glow = Math.Clamp( finish.Glow, 0f, 1f );
		material.Set( "g_vSelfIllumTint", new Color( colour.r * glow, colour.g * glow, colour.b * glow ) );
		Apply( material, finish, finish.Roughness );
	}

	/// <summary>"#rrggbb" as a colour (white when it isn't one).</summary>
	public static Color ColourOf( string hex )
	{
		if ( hex is null || hex.Length != 7 || hex[0] != '#' ) return Color.White;
		var code = new PicassoItemCode();
		return new Color( code.Channel( hex, 0 ), code.Channel( hex, 1 ), code.Channel( hex, 2 ) );
	}
}
