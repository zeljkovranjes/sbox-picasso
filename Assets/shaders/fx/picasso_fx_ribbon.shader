// Picasso fx "Ribbon": a flowing band of light through a layer's points (a trail's path, or a sprite layer's sprites
// in the order they were born), always turned to face the camera, with Houdini fibre strands (fx_ribbon.png) running
// along it and thinning towards its old end. Adds light. ShaderAmount: how fast the strands flow along it.
// Level of detail (D_PICASSO_LOD): 0 full (two strand layers flowing at different speeds, a bright core, soft fade
// against the world); 1 drops the second strand layer and the soft fade; 2 drops the strands (a smooth band).
HEADER
{
	Description = "Picasso fx: ribbons and trails (camera-facing strip, flowing strands)";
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
	#include "fx/picasso_fx_vs.hlsl"

	PixelInput MainVs( VertexInput v )
	{
		return FxRibbon( v );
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

	CreateInputTexture2D( Strands, Linear, 8, "", "_ribbon", "Fx,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	Texture2D g_tStrands < Channel( RGBA, Box( Strands ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// Strand repeats a second at ShaderAmount 1, and how bright the band's core glows over its tint
	float g_flFlow < Attribute( "RibbonFlow" ); Default( 1.5 ); >;
	float g_flCore < Attribute( "RibbonCore" ); Default( 1.8 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flAcross = 1.0 - abs( vUv.y * 2.0 - 1.0 );
		float flFlow = g_flTime * g_flFlow * ( 0.2 + g_flFxAmount );

		#if ( D_PICASSO_LOD == 2 )
			float flStrands = smoothstep( 0.0, 0.6, flAcross );
		#else
			float4 vA = g_tStrands.Sample( g_sFxWrap, float2( vUv.x - flFlow, vUv.y ) );
			#if ( D_PICASSO_LOD == 0 )
				float4 vB = g_tStrands.Sample( g_sFxWrap, float2( vUv.x * 0.63 - flFlow * 0.55 + 0.37, vUv.y ) );
				float flStrands = vA.a * 0.65 + vB.a * 0.35;
			#else
				float flStrands = vA.a;
			#endif
		#endif

		// Older points (life 1) thin away to nothing
		float flLife = 1.0 - saturate( i.vLife.x );
		float flAlpha = flStrands * flLife * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD == 0 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		float3 vColour = i.vVertexColor.rgb * ( 1.0 + g_flCore * pow( flAcross, 4.0 ) * flLife );
		return FxOutput( i, vColour, flAlpha );
	}
}
