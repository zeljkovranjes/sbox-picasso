// Picasso fx "Lit smoke": a puff of smoke that blooms and thins over its life (fx_smoke_sheet.png: 8 × 8 frames of a
// Houdini pyro puff, normals in RGB, density in A), lit by the scene's lights through its own normals, so it takes
// the key light's side and its shadowed side like real smoke. Covers what is behind it (not added light) and fades
// where it meets the world. ShaderAmount: how dense the smoke is (0 wispy, 1 thick).
// Level of detail (D_PICASSO_LOD): 0 full (normal-mapped lighting, frames blended); 1 drops the normal map (lit as
// a flat card) and the frame blend; 2 drops the scene lighting (an unlit tint shaded from the top by the normal map's
// up channel) and the soft fade against the world.
HEADER
{
	Description = "Picasso fx: lit smoke (normal-mapped flipbook)";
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

	CreateInputTexture2D( SmokeSheet, Linear, 8, "", "_smoke", "Fx,10/10", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	Texture2D g_tSmokeSheet < Channel( RGBA, Box( SmokeSheet ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// Frames across (and down) the sheet, and how many of them a particle's life plays
	float g_flSheetColumns < Attribute( "SheetColumns" ); Default( 8.0 ); >;

	float4 SampleSmoke( float2 vUv, float flFrame )
	{
		return g_tSmokeSheet.Sample( g_sFxClamp, FxSheetUv( vUv, flFrame, g_flSheetColumns ) );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flFrames = g_flSheetColumns * g_flSheetColumns;
		float flFrame = saturate( i.vLife.x ) * ( flFrames - 1.0 );

		#if ( D_PICASSO_LOD == 0 )
			float4 vSmoke = lerp( SampleSmoke( vUv, flFrame ), SampleSmoke( vUv, min( flFrame + 1.0, flFrames - 1.0 ) ), frac( flFrame ) );
		#else
			float4 vSmoke = SampleSmoke( vUv, flFrame + 0.5 );
		#endif

		float flDensity = saturate( vSmoke.a * lerp( 0.55, 1.6, g_flFxAmount ) );
		float flAlpha = flDensity * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD < 2 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		float3 vNormalTs = vSmoke.rgb * 2.0 - 1.0;
		float3 vFacing = -g_vCameraDirWs;

		#if ( D_PICASSO_LOD == 2 )
			// Unlit: the smoke's top catches more light than its underside
			float3 vColour = i.vVertexColor.rgb * ( 0.55 + 0.45 * saturate( vNormalTs.y * 0.5 + 0.5 ) );
			return FxOutput( i, vColour, flAlpha );
		#else
			#if ( D_PICASSO_LOD == 0 )
				float3 vNormal = normalize( vNormalTs.x * i.vRightWs + vNormalTs.y * i.vUpWs + max( vNormalTs.z, 0.2 ) * vFacing );
			#else
				float3 vNormal = vFacing;
			#endif

			Material m = Material::Init();
			m.Albedo = i.vVertexColor.rgb;
			m.Normal = vNormal;
			m.GeometricNormal = vFacing;
			m.Roughness = 1.0;
			m.Metalness = 0.0;
			m.AmbientOcclusion = 1.0;
			m.Opacity = 1.0;
			m.Emission = float3( 0.0, 0.0, 0.0 );
			m.WorldTangentU = i.vRightWs;
			m.WorldTangentV = i.vUpWs;
			m.WorldPosition = FxWorldPosition( i );
			m.WorldPositionWithOffset = i.vPositionWithOffsetWs;
			m.ScreenPosition = i.vPositionSs;

			// Shade lights and fogs it; premultiply after
			float4 vLit = ShadingModelStandard::Shade( m );
			return float4( vLit.rgb * flAlpha, flAlpha * ( 1.0 - g_flFxAdditive ) );
		#endif
	}
}
