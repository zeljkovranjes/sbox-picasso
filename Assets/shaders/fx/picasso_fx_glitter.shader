// Picasso fx "Glitter": each particle is a tiny facet that flashes a four-point star (fx_glint.png) when it turns to
// catch the light: its flash depends on its own seed, the time and the direction you look from, so glitter
// twinkles as you move round it. Fine sparkles of Houdini noise (fx_noise.png) glint inside the star. Adds light.
// ShaderAmount: how often each facet flashes (0 rare glints, 1 constant twinkle).
// Level of detail (D_PICASSO_LOD): 0 full (view-dependent twinkle, star, fine sparkles); 1 drops the fine sparkles;
// 2 also drops the twinkle (each facet glows steadily).
HEADER
{
	Description = "Picasso fx: glitter (view-dependent twinkling glints)";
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

	CreateInputTexture2D( Glint, Linear, 8, "", "_glint", "Fx,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/20", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tGlint < Channel( RGBA, Box( Glint ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// How bright a flash is over the tint, and the glow a facet keeps between flashes
	float g_flFlash < Attribute( "GlitterFlash" ); Default( 4.0 ); >;
	float g_flRest < Attribute( "GlitterRest" ); Default( 0.15 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float4 vGlint = g_tGlint.Sample( g_sFxClamp, i.vTextureCoords.xy );
		float flSeed = i.vLife.y;

		#if ( D_PICASSO_LOD == 2 )
			float flFlash = 0.6;
		#else
			// A facet normal per particle; it flashes when the view lines up with it, and it wobbles in time
			float3 vFacet = normalize( float3( FxHash( float2( flSeed, 1.7 ) ) - 0.5, FxHash( float2( flSeed, 4.1 ) ) - 0.5, FxHash( float2( flSeed, 8.3 ) ) - 0.5 ) );
			float3 vView = normalize( g_vCameraPositionWs - FxWorldPosition( i ) );
			float flLine = dot( vFacet, vView ) * 0.5 + 0.5;
			float flWobble = sin( g_flTime * ( 2.0 + 5.0 * flSeed ) + flSeed * 40.0 ) * 0.5 + 0.5;
			float flSharp = lerp( 24.0, 4.0, g_flFxAmount );
			float flFlash = pow( saturate( frac( flLine * 3.0 + flWobble * 0.6 ) ), flSharp ) + g_flRest;
		#endif

		float flStar = vGlint.a;
		#if ( D_PICASSO_LOD == 0 )
			float flFine = g_tNoise.Sample( g_sFxWrap, i.vTextureCoords.xy * 0.5 + flSeed * 9.1 + g_flTime * 0.07 ).b;
			flStar *= 0.75 + 0.5 * step( 0.8, flFine );
		#endif

		float flGlow = flStar * flFlash;
		float flAlpha = saturate( flGlow ) * i.vVertexColor.a * FxNearFade( i );
		clip( flAlpha - 0.002 );
		return FxOutput( i, i.vVertexColor.rgb * vGlint.r * g_flFlash * max( flFlash, 0.25 ), flAlpha );
	}
}
