// Picasso paint: a painted canvas laid over the skin or an item (materials/picasso_paint.vmat, drawn on a bone-merged
// copy of what it paints, PicassoPaintLayer): lit and translucent, its colour and coverage from the canvas (g_tColor,
// straight alpha), and its finishes from three maps of the same size (PicassoPaintFinishMaps): gloss as roughness in
// g_tNormal's blue, metalness in g_tMetalness, glow in g_tSelfIllumMask (lit in the paint's own colour,
// g_flSelfIllumBrightness a power of two). The slots and values keep the names of the complex shader it replaces.
// Level of detail (D_PICASSO_LOD, set by PicassoShaderLodSystem on each renderer that wears paint): 0 full; 1 drops
// the metalness map (metal strokes draw as glossy paint); 2 is flat: colour and glow on a matte surface, no gloss or
// metal maps read.
// Depth: the paint lies exactly on what it copies, so it is drawn a hair nearer the camera along its own view ray (the
// same pixel, a nearer depth): otherwise the copy and the surface under it tie in depth, and which one wins changes
// from pixel to pixel and with the camera's distance (the paint flickers, fights the skin and goes as you zoom).
HEADER
{
	Description = "Picasso paint: translucent lit canvas with gloss, metal and glow finishes";
}

FEATURES
{
	#include "common/features.hlsl"
}

MODES
{
	Forward();
}

COMMON
{
	#define BLEND_MODE_ALREADY_SET 1
	#include "common/shared.hlsl"
}

struct VertexInput
{
	#include "common/vertexinput.hlsl"
};

struct PixelInput
{
	#include "common/pixelinput.hlsl"
};

VS
{
	#include "common/vertex.hlsl"

	// How far the paint is lifted toward the camera: this share of its distance from the camera, plus a floor (inches).
	// Enough to win every tie with what it lies on, too little to show through clothes worn close over it
	static const float PaintLiftPerInch = 0.0002;
	static const float PaintLiftLeast = 0.002;

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		float3 toCamera = g_vCameraPositionWs.xyz - o.vPositionWs.xyz;
		float distance = max( length( toCamera ), 0.001 );
		o.vPositionPs = Position3WsToPs( o.vPositionWs.xyz + toCamera * ( PaintLiftPerInch + PaintLiftLeast / distance ) );
		return FinalizeVertex( o );
	}
}

PS
{
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, SRC_ALPHA );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ONE );
	RenderState( DstBlendAlpha, INV_SRC_ALPHA );
	RenderState( BlendOpAlpha, ADD );
	#define S_TRANSLUCENT 1
	// Painted texels write their (lifted) depth: a copy that draws the painted thing again in the translucent pass (a
	// garment's skin copy, its shade) comes later in no fixed order and would otherwise cover the paint at the
	// garment's own depth. Texels with no paint are clipped, so they write nothing
	#define DEPTH_STATE_ALREADY_SET 1
	RenderState( DepthEnable, true );
	RenderState( DepthFunc, GREATER_EQUAL );
	RenderState( DepthWriteEnable, true );

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"

	CreateInputTexture2D( TextureColor, Srgb, 8, "", "_color", "Paint,10/10", Default4( 1.0, 1.0, 1.0, 0.0 ) );
	CreateInputTexture2D( TextureNormal, Linear, 8, "", "_normal", "Paint,10/20", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	CreateInputTexture2D( TextureMetalness, Linear, 8, "", "_metal", "Paint,10/30", Default( 0.0 ) );
	CreateInputTexture2D( TextureSelfIllumMask, Linear, 8, "", "_selfillum", "Paint,10/40", Default( 0.0 ) );
	Texture2D g_tColor < Channel( RGBA, Box( TextureColor ), Srgb ); OutputFormat( BC7 ); SrgbRead( true ); >;
	Texture2D g_tNormal < Channel( RGBA, Box( TextureNormal ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;
	Texture2D g_tMetalness < Channel( R, Box( TextureMetalness ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tSelfIllumMask < Channel( R, Box( TextureSelfIllumMask ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	// The mirrored side (g_flPaintMirror 1): a model whose right side reuses its left side's texture at u - 1 (the
	// citizen's right arm, hand and foot) shows its own canvas there, read at u + 1, so each side keeps its own paint
	CreateInputTexture2D( TextureColorMirror, Srgb, 8, "", "_color", "Paint mirror,15/10", Default4( 1.0, 1.0, 1.0, 0.0 ) );
	CreateInputTexture2D( TextureNormalMirror, Linear, 8, "", "_normal", "Paint mirror,15/20", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	CreateInputTexture2D( TextureMetalnessMirror, Linear, 8, "", "_metal", "Paint mirror,15/30", Default( 0.0 ) );
	CreateInputTexture2D( TextureSelfIllumMaskMirror, Linear, 8, "", "_selfillum", "Paint mirror,15/40", Default( 0.0 ) );
	Texture2D g_tColorMirror < Channel( RGBA, Box( TextureColorMirror ), Srgb ); OutputFormat( BC7 ); SrgbRead( true ); >;
	Texture2D g_tNormalMirror < Channel( RGBA, Box( TextureNormalMirror ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;
	Texture2D g_tMetalnessMirror < Channel( R, Box( TextureMetalnessMirror ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tSelfIllumMaskMirror < Channel( R, Box( TextureSelfIllumMaskMirror ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	float g_flPaintMirror < Default( 0.0 ); Range( 0.0, 1.0 ); UiGroup( "Paint mirror,15/50" ); >;
	SamplerState g_sPaint < Filter( ANISO ); AddressU( CLAMP ); AddressV( CLAMP ); >;

	float3 g_vColorTint < UiType( Color ); Default3( 1.0, 1.0, 1.0 ); UiGroup( "Paint,20/10" ); >;
	float g_flRoughnessScaleFactor < Default( 1.0 ); Range( 0.0, 2.0 ); UiGroup( "Paint,20/30" ); >;
	// g_flOpacityScale comes with S_TRANSLUCENT
	float3 g_vSelfIllumTint < UiType( Color ); Default3( 1.0, 1.0, 1.0 ); UiGroup( "Paint,30/10" ); >;
	float g_flSelfIllumBrightness < Default( 0.0 ); Range( -10.0, 10.0 ); UiGroup( "Paint,30/20" ); >;
	float g_flSelfIllumScale < Default( 1.0 ); Range( 0.0, 16.0 ); UiGroup( "Paint,30/30" ); >;
	float g_flSelfIllumAlbedoFactor < Default( 1.0 ); Range( 0.0, 1.0 ); UiGroup( "Paint,30/40" ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 uv = i.vTextureCoords.xy;
		bool mirrored = g_flPaintMirror > 0.5 && uv.x < 0.0;
		if ( mirrored ) uv.x += 1.0;
		float4 colour = mirrored ? g_tColorMirror.Sample( g_sPaint, uv ) : g_tColor.Sample( g_sPaint, uv );
		float opacity = colour.a * g_flOpacityScale;
		clip( opacity - 0.002 );

		Material m = Material::Init( i );
		m.Albedo = colour.rgb * g_vColorTint;
		m.Normal = normalize( i.vNormalWs );
		m.AmbientOcclusion = 1.0;
		m.Opacity = opacity;
	#if ( D_PICASSO_LOD == 2 )
		m.Roughness = 1.0;
		m.Metalness = 0.0;
	#else
		m.Roughness = saturate( ( mirrored ? g_tNormalMirror.Sample( g_sPaint, uv ) : g_tNormal.Sample( g_sPaint, uv ) ).b * g_flRoughnessScaleFactor );
		#if ( D_PICASSO_LOD == 1 )
			m.Metalness = 0.0;
		#else
			m.Metalness = ( mirrored ? g_tMetalnessMirror.Sample( g_sPaint, uv ) : g_tMetalness.Sample( g_sPaint, uv ) ).r;
		#endif
	#endif

		// Glow: the mask lights the stroke in its own colour, brightness a power of two
		float glow = ( mirrored ? g_tSelfIllumMaskMirror.Sample( g_sPaint, uv ) : g_tSelfIllumMask.Sample( g_sPaint, uv ) ).r;
		m.Emission = glow * g_vSelfIllumTint * g_flSelfIllumScale * exp2( g_flSelfIllumBrightness ) * lerp( float3( 1, 1, 1 ), m.Albedo, g_flSelfIllumAlbedoFactor );

		return ShadingModelStandard::Shade( i, m );
	}
}
