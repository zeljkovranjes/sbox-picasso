// Picasso fx "Plasma" (high quality energy): each particle is a ball of energy: a white-hot core, tendrils swirling
// round it (ridges of Houdini noise, fx_noise.png, read in polar coordinates and turned over time) and a bright
// shell, all brighter than white so they bloom. Its colour is the tint made more vivid, its hue drifting along the
// tendrils. Adds light. ShaderAmount: how fast it swirls and how thin and sharp the tendrils are.
// Original Picasso code (Assets/shaders/LICENSES.md).
// Level of detail (D_PICASSO_LOD): 0 full (two noise octaves, hue drift); 1 one octave; 2 the core and shell only.
HEADER
{
	Description = "Picasso fx: swirling HDR plasma orbs";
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
	#include "fx/picasso_fx_colour.hlsl"

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// How bright the core, tendrils and shell glow over the tint
	float g_flPlasmaCore < Attribute( "PlasmaCore" ); Default( 2.5 ); >;
	float g_flPlasmaTendrils < Attribute( "PlasmaTendrils" ); Default( 1.8 ); >;
	float g_flPlasmaShell < Attribute( "PlasmaShell" ); Default( 0.7 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vCorner = i.vTextureCoords.zw;
		float flR = length( vCorner );
		clip( 1.0 - flR );
		float flAge = saturate( i.vLife.x );
		float flSeed = i.vLife.y;

		float flCore = exp( -flR * flR * 7.0 );
		float flShell = smoothstep( 0.72, 0.97, flR ) * ( 1.0 - smoothstep( 0.97, 1.0, flR ) );
		float flGlow = flCore * g_flPlasmaCore + flShell * g_flPlasmaShell;
		float flTwist = 0.5;

		#if ( D_PICASSO_LOD < 2 )
			// Polar noise: round the ball twice per noise tile (seamless), outwards along the radius
			float flAround = atan2( vCorner.y, vCorner.x ) / 6.2831853 * 2.0;
			float flSpin = g_flTime * lerp( 0.05, 0.35, g_flFxAmount );
			float2 vPolar = float2( flAround + flSpin + flSeed * 3.7, flR * 0.7 - g_flTime * 0.15 + flSeed );
			float n = g_tNoise.Sample( g_sFxWrap, vPolar ).r;
			#if ( D_PICASSO_LOD == 0 )
				float n2 = g_tNoise.Sample( g_sFxWrap, vPolar * float2( 1.0, 2.0 ) + float2( -flSpin * 1.7, 0.31 ) ).g;
				flTwist = n * 0.6 + n2 * 0.4;
			#else
				flTwist = n;
			#endif
			float flRidge = pow( 1.0 - abs( flTwist * 2.0 - 1.0 ), lerp( 3.0, 10.0, g_flFxAmount ) );
			flGlow += flRidge * g_flPlasmaTendrils * ( 1.0 - smoothstep( 0.8, 1.0, flR ) ) * ( 1.0 - flCore * 0.5 );
		#endif

		float3 vTint = FxVivid( i.vVertexColor.rgb, 0.35 );
		#if ( D_PICASSO_LOD == 0 )
			vTint = max( FxHueTurn( vTint, ( flTwist - 0.5 ) * 0.18 ), 0.0 );
		#endif
		float3 vColour = vTint * flGlow + flCore * flCore * 1.5;

		float flLife = saturate( flAge * 10.0 ) * ( 1.0 - smoothstep( 0.7, 1.0, flAge ) );
		float flAlpha = saturate( flGlow ) * flLife * i.vVertexColor.a * FxNearFade( i );
		clip( flAlpha - 0.002 );
		return FxOutput( i, vColour, flAlpha );
	}
}
