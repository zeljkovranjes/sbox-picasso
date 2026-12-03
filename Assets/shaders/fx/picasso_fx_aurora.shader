// Picasso fx "Aurora" (high quality ribbons, the upgrade of Ribbon): a band of northern lights through a layer's points
// (a trail's path, or a sprite layer's sprites in birth order), facing the camera: curtains of light rays across it
// (Houdini noise, fx_noise.png, stretched across the band) that waver and drift along it, a crisp bright fold near
// one edge fading softly towards the other, the tint made vivid at the fold and turning to its neighbouring hue
// across. Brighter than white at the fold, so it blooms. Thins away towards its old end. Adds light. ShaderAmount:
// how fast the curtains drift. Original Picasso code (Assets/shaders/LICENSES.md).
// Level of detail (D_PICASSO_LOD): 0 full (wavering rays, hue turn, soft fade against the world); 1 rays without the
// waver, no soft fade; 2 a smooth coloured band.
HEADER
{
	Description = "Picasso fx: aurora ribbons and trails (camera-facing strip)";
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
	#include "fx/picasso_fx_colour.hlsl"

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// How bright the fold glows over the tint, and how far the hue turns across the band (turns of the colour wheel)
	float g_flAuroraFold < Attribute( "AuroraFold" ); Default( 1.5 ); >;
	float g_flAuroraHue < Attribute( "AuroraHue" ); Default( 0.22 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flAcross = vUv.y;
		float flFlow = g_flTime * lerp( 0.1, 0.8, g_flFxAmount );

		#if ( D_PICASSO_LOD == 2 )
			float flRays = 0.5;
		#else
			#if ( D_PICASSO_LOD == 0 )
				float flWaver = g_tNoise.Sample( g_sFxWrap, float2( vUv.x * 0.15 - flFlow * 0.3, 0.37 ) ).r * 0.6;
			#else
				float flWaver = 0.0;
			#endif
			// Stretched across the band, the noise reads as rays
			float flRays = g_tNoise.Sample( g_sFxWrap, float2( vUv.x * 0.9 + flWaver - flFlow, flAcross * 0.08 + 0.5 ) ).g;
			flRays = saturate( flRays * 1.4 - 0.2 );
			flRays *= flRays;
		#endif

		// Crisp near one edge, soft towards the other, brightest along the fold
		float flBand = smoothstep( 0.0, 0.2, flAcross ) * ( 1.0 - smoothstep( 0.5, 1.0, flAcross ) );
		float flFold = ( flAcross - 0.22 ) / 0.08;
		flFold = exp( -flFold * flFold );

		float3 vLow = FxVivid( i.vVertexColor.rgb, 0.4 );
		#if ( D_PICASSO_LOD == 0 )
			float3 vHigh = max( FxHueTurn( vLow, g_flAuroraHue ), 0.0 );
		#else
			float3 vHigh = vLow;
		#endif
		float3 vColour = lerp( vLow, vHigh, smoothstep( 0.2, 0.9, flAcross ) ) * ( 0.6 + flRays * 2.2 ) * ( 1.0 + g_flAuroraFold * flFold );

		// Older points (life 1) thin away to nothing
		float flLife = 1.0 - saturate( i.vLife.x );
		float flAlpha = flBand * ( 0.35 + 0.65 * flRays ) * flLife * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD == 0 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );
		return FxOutput( i, vColour, flAlpha );
	}
}
