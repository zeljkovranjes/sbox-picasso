// Picasso fx "Rim": each particle is a glowing bubble or orb: a sphere drawn on the quad, bright at its rim where it
// is seen edge on (fresnel) and faint through its middle, with a slow shimmer of Houdini noise (fx_noise.png) over
// the rim. Adds light. ShaderAmount: how thin and sharp the rim is (0 a soft glowing ball, 1 a thin bubble).
// Level of detail (D_PICASSO_LOD): 0 full (rim, inner glow, shimmer); 1 drops the shimmer; 2 also drops the inner
// glow (the rim alone).
HEADER
{
	Description = "Picasso fx: fresnel rim orbs and bubbles";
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

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// How bright the rim glows over the tint, and how much of the middle shows
	float g_flRimGlow < Attribute( "RimGlow" ); Default( 2.2 ); >;
	float g_flInner < Attribute( "RimInner" ); Default( 0.25 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vCorner = i.vTextureCoords.zw;
		float flR2 = dot( vCorner, vCorner );
		clip( 1.0 - flR2 );

		// The sphere's normal's share towards the camera, 1 in the middle, 0 at the edge
		float flFacing = sqrt( saturate( 1.0 - flR2 ) );
		float flPower = lerp( 1.2, 6.0, g_flFxAmount );
		float flRim = pow( 1.0 - flFacing, flPower );
		// Soften the outermost pixel so the silhouette doesn't alias
		flRim *= saturate( ( 1.0 - flR2 ) * 24.0 );

		#if ( D_PICASSO_LOD == 0 )
			float2 vNoiseUv = vCorner * 0.35 + i.vLife.y * float2( 5.3, 2.9 ) + float2( g_flTime * 0.05, -g_flTime * 0.04 );
			float flShimmer = g_tNoise.Sample( g_sFxWrap, vNoiseUv ).r;
			flRim *= 0.6 + 0.8 * flShimmer;
		#endif

		float flGlow = flRim * g_flRimGlow;
		#if ( D_PICASSO_LOD < 2 )
			flGlow += g_flInner * flFacing * flFacing;
		#endif

		float flAlpha = saturate( flGlow ) * i.vVertexColor.a * FxNearFade( i );
		clip( flAlpha - 0.002 );
		return FxOutput( i, i.vVertexColor.rgb * max( flGlow, 1.0 ), flAlpha );
	}
}
