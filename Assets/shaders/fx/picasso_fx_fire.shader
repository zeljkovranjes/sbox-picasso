// Picasso fx "Fire": a flame flipbook (fx_fire_sheet.png: 8 × 8 frames of a Houdini pyro fire) played over each
// particle's life and smoothed between frames with its motion vectors (fx_fire_motion.png: where each pixel moves to
// in the next frame), so 64 frames look like a full-rate flame at any speed. Adds light. ShaderAmount: how many
// times the flame plays over a particle's life (0 once, 1 four times).
// Level of detail (D_PICASSO_LOD): 0 full (motion-vector blend, soft fade against the world); 1 drops the motion
// vectors (a plain cross-fade between frames) and the soft fade; 2 drops the blend (the nearest frame).
HEADER
{
	Description = "Picasso fx: motion-vector flipbook fire";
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
	// The PS blend states stand: without this, S_TRANSLUCENT makes common/pixel.hlsl blend SRC_ALPHA over them, and the
	// premultiplied output (alpha 0 where it adds light) draws nothing
	#define BLEND_MODE_ALREADY_SET 1
	#include "common/shared.hlsl"
}

struct VertexInput
{
	#include "fx/picasso_fx_input.hlsl"
};

struct PixelInput
{
	#include "fx/picasso_fx_pixelinput.hlsl"
};

VS
{
	// The flipbook's flames rise: the sprite's roll is not applied
	#define FX_UPRIGHT 1
	#include "fx/picasso_fx_vs.hlsl"

	PixelInput MainVs( VertexInput v )
	{
		return FxBillboard( v );
	}
}

PS
{
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, ONE );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ONE );
	RenderState( DstBlendAlpha, INV_SRC_ALPHA );
	RenderState( DepthWriteEnable, false );
	RenderState( CullMode, NONE );
	#define S_TRANSLUCENT 1

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"
	#include "fx/picasso_fx_ps.hlsl"

	CreateInputTexture2D( FireSheet, Srgb, 8, "", "_fire", "Fx,10/10", Default4( 1.0, 0.6, 0.2, 1.0 ) );
	CreateInputTexture2D( MotionSheet, Linear, 8, "", "_motion", "Fx,10/20", Default4( 0.5, 0.5, 0.0, 1.0 ) );
	Texture2D g_tFireSheet < Channel( RGBA, Box( FireSheet ), Srgb ); OutputFormat( BC7 ); SrgbRead( true ); >;
	Texture2D g_tMotionSheet < Channel( RGBA, Box( MotionSheet ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;

	// Frames across the sheet; the largest motion the motion sheet encodes (a share of one frame); brightness over tint
	float g_flSheetColumns < Attribute( "SheetColumns" ); Default( 8.0 ); >;
	float g_flMotionRange < Attribute( "MotionRange" ); Default( 0.1 ); >;
	float g_flFireGlow < Attribute( "FireGlow" ); Default( 1.6 ); >;

	float4 Frame( float2 vUv, float flFrame )
	{
		return g_tFireSheet.Sample( g_sFxClamp, FxSheetUv( vUv, flFrame, g_flSheetColumns ) );
	}

	float2 Motion( float2 vUv, float flFrame )
	{
		float2 vEncoded = g_tMotionSheet.Sample( g_sFxClamp, FxSheetUv( vUv, flFrame, g_flSheetColumns ) ).rg;
		return ( vEncoded * 2.0 - 1.0 ) * g_flMotionRange;
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flFrames = g_flSheetColumns * g_flSheetColumns;
		float flPlays = 1.0 + floor( g_flFxAmount * 3.0 + 0.5 );
		float flFrame = frac( saturate( i.vLife.x ) * flPlays * 0.9999 + i.vLife.y * step( 1.5, flPlays ) ) * flFrames;
		float flNext = flFrame + 1.0;
		float flT = frac( flFrame );

		#if ( D_PICASSO_LOD == 0 )
			// Each frame is pushed along its motion towards the moment between them
			float2 vFrom = Motion( vUv, flFrame );
			float2 vTo = Motion( vUv, flNext );
			float4 vFire = lerp( Frame( vUv - vFrom * flT, flFrame ), Frame( vUv + vTo * ( 1.0 - flT ), flNext ), flT );
		#elif ( D_PICASSO_LOD == 1 )
			float4 vFire = lerp( Frame( vUv, flFrame ), Frame( vUv, flNext ), flT );
		#else
			float4 vFire = Frame( vUv, flFrame + 0.5 );
		#endif

		float flAlpha = vFire.a * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD == 0 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		return FxOutput( i, vFire.rgb * i.vVertexColor.rgb * g_flFireGlow, flAlpha );
	}
}
