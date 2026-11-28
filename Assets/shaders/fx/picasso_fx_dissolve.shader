// Picasso fx "Dissolve": a solid puff that erodes away over its life along Houdini noise (fx_noise.png: R fractal
// noise, G cellular erosion), with a hot glowing rim where it is breaking up, like ash or embers burning out. The
// erosion starts at birth and has eaten it all when it dies. ShaderAmount: how wide and bright the burning edge is.
// Level of detail (D_PICASSO_LOD): 0 full (noise and erosion mixed, glowing edge, soft fade against the world);
// 1 drops the erosion channel (noise alone, same edge); 2 also drops the glowing edge and the soft fade (a hard cut).
HEADER
{
	Description = "Picasso fx: noise dissolve with a burning edge";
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

	CreateInputTexture2D( Puff, Linear, 8, "", "_puff", "Fx,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/20", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tPuff < Channel( RGBA, Box( Puff ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// The burning edge's colour, multiplied with the particle's tint, and how bright it glows
	float3 g_vEdgeColour < Attribute( "EdgeColour" ); Default3( 1.0, 0.55, 0.18 ); >;
	float g_flEdgeGlow < Attribute( "EdgeGlow" ); Default( 4.0 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flShape = smoothstep( 0.05, 0.5, g_tPuff.Sample( g_sFxClamp, vUv ).a );
		float2 vNoiseUv = vUv * 0.6 + i.vLife.y * float2( 7.13, 3.71 );
		float4 vNoise = g_tNoise.Sample( g_sFxWrap, vNoiseUv );

		#if ( D_PICASSO_LOD == 0 )
			float flField = lerp( vNoise.r, vNoise.g, 0.45 );
		#else
			float flField = vNoise.r;
		#endif

		// The shape's edge erodes first: the field is lower towards the rim
		flField = flField * 0.8 + flShape * 0.2;
		float flCut = saturate( i.vLife.x ) * 1.02;
		float flAbove = flField - flCut;
		float flAlpha = i.vVertexColor.a * FxNearFade( i ) * step( 0.02, flShape );
		clip( flAbove );

		float3 vColour = i.vVertexColor.rgb;
		#if ( D_PICASSO_LOD < 2 )
			float flWidth = lerp( 0.02, 0.12, g_flFxAmount );
			float flEdge = 1.0 - saturate( flAbove / flWidth );
			vColour = lerp( vColour, vColour * g_vEdgeColour * g_flEdgeGlow * ( 0.5 + g_flFxAmount ), flEdge * flEdge );
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		return FxOutput( i, vColour, flAlpha );
	}
}
