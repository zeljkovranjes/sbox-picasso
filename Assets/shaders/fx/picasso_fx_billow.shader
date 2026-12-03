// Picasso fx "Billow" (high quality smoke, the upgrade of Lit smoke): a soft puff whose billows keep rolling: Houdini
// noise (fx_noise.png) moved through a slow flow field with two cross-faded phases (the flow-map technique of Alex
// Vlachos, "Water Flow in Portal 2", SIGGRAPH 2010), so the wisps drift without ever stretching. Its edge breaks up
// and its thin parts erode away as it ages. Lit by the scene's lights through a smooth dome normal (a normal bumped
// by the billows drew a crinkled, rocky surface in the editor, 2026-12-03), denser cores darker and a touch cooler
// than its sunlit rim. Covers what is behind it (or adds, when the layer adds). ShaderAmount: how dense the smoke is
// (0 wispy, 1 thick). Original Picasso code (Assets/shaders/LICENSES.md).
// Level of detail (D_PICASSO_LOD): 0 full (two flow phases, soft fade against the world); 1 one evenly scrolled
// phase; 2 unlit (a tint shaded from the top), one phase standing still, no soft fade.
HEADER
{
	Description = "Picasso fx: billowing lit smoke (flow-mapped noise)";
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

	// Flow cycles a second, and how much of the puff its age erodes away by the end of its life (0..1)
	float g_flBillowFlow < Attribute( "BillowFlow" ); Default( 0.3 ); >;
	float g_flBillowErode < Attribute( "BillowErode" ); Default( 0.6 ); >;

	// The billows at uv: two octaves of the noise's smooth channel, moved along the flow field by flPhase (0..1 of a cycle)
	float Billows( float2 vUv, float2 vDrift, float flPhase, float flOffset )
	{
		float2 vAt = vUv + vDrift * flPhase + flOffset;
		return g_tNoise.Sample( g_sFxWrap, vAt ).r * 0.68 + g_tNoise.Sample( g_sFxWrap, vAt * 2.13 + 0.37 ).r * 0.32;
	}

	// Two phases half a cycle apart, each faded out as it jumps back: drift that never stretches (Vlachos 2010)
	float FlowedBillows( float2 vUv, float2 vDrift, float flCycle )
	{
		float flA = frac( flCycle );
		float flB = frac( flCycle + 0.5 );
		float flWeightA = 1.0 - abs( flA * 2.0 - 1.0 );
		return lerp( Billows( vUv, vDrift, flB, 0.5 ), Billows( vUv, vDrift, flA, 0.0 ), flWeightA );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float2 vCorner = i.vTextureCoords.zw;
		float flAge = saturate( i.vLife.x );
		float flSeed = i.vLife.y;

		// Each particle reads its own stretch of the noise; the flow field is the noise itself, much larger and slower
		float2 vBase = vUv * 0.6 + flSeed * float2( 7.31, 3.17 );
		float2 vDrift = ( g_tNoise.Sample( g_sFxWrap, vBase * 0.35 + float2( 0.13, 0.71 ) ).gr - 0.5 ) * 0.5;
		float flCycle = g_flTime * g_flBillowFlow + flSeed;

		#if ( D_PICASSO_LOD == 0 )
			float flBillows = FlowedBillows( vBase, vDrift, flCycle );
		#elif ( D_PICASSO_LOD == 1 )
			// One phase, scrolled evenly (seamless: the noise repeats every 16 cycles of this scroll)
			float flBillows = Billows( vBase, float2( 0.125, -0.0625 ), frac( flCycle / 16.0 ) * 16.0, 0.0 );
		#else
			float flBillows = Billows( vBase, float2( 0.0, 0.0 ), 0.0, 0.0 );
		#endif

		// The puff's edge pushed in and out by its billows, more ragged as it ages; then its thin parts erode
		float flR = length( vCorner );
		float flEdge = flR * ( 1.0 + ( flBillows - 0.5 ) * lerp( 0.55, 1.1, flAge ) );
		float flShape = 1.0 - smoothstep( 0.3, 1.0, flEdge );
		float flErode = flAge * g_flBillowErode;
		float flDensity = saturate( ( flShape * ( 0.5 + flBillows ) - flErode ) / max( 1.0 - flErode, 0.05 ) );
		flDensity = saturate( flDensity * lerp( 0.6, 1.7, g_flFxAmount ) );

		float flAlpha = flDensity * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD < 2 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		// Denser cores sit in their own shadow: darker and a little cooler than the rim
		float flCore = flShape * flDensity;
		float3 vAlbedo = i.vVertexColor.rgb * lerp( float3( 1.0, 1.0, 1.0 ), float3( 0.55, 0.58, 0.64 ), flCore );

		#if ( D_PICASSO_LOD == 2 )
			float flTop = saturate( vCorner.y * 0.5 + 0.5 );
			return FxOutput( i, vAlbedo * ( 0.55 + 0.45 * flTop ), flAlpha );
		#else
			float3 vFacing = -g_vCameraDirWs;
			// A dome over the quad (x right, y up, z towards the camera)
			float3 vNormalTs = float3( vCorner * 0.85, sqrt( saturate( 1.0 - flR * flR * 0.72 ) ) + 0.15 );
			vNormalTs = normalize( vNormalTs );
			float3 vNormal = normalize( vNormalTs.x * i.vRightWs + vNormalTs.y * i.vUpWs + vNormalTs.z * vFacing );

			Material m = Material::Init();
			m.Albedo = vAlbedo;
			m.Normal = vNormal;
			m.GeometricNormal = vFacing;
			m.Roughness = 1.0;
			m.Metalness = 0.0;
			m.AmbientOcclusion = lerp( 1.0, 0.7, flCore );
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
