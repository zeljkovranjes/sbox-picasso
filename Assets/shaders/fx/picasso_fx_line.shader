// Picasso fx "Line": the lines an effect draws (a drawn shape's strokes, hatching and tubes; tracers), each a flat
// band of its tint facing the camera round the line (FxRibbon in picasso_fx_vs.hlsl), or lying flat along the side a
// record carries (a fill's rows: record 3's xyz, zero for camera-facing; PicassoFxBands.Side), drawn from records
// (PicassoFxLines). Glowing lines add light (FxAdditive 1), the others cover by their tint's alpha. No texture, no
// lighting, no level of detail.
HEADER
{
	Description = "Picasso fx: effect lines (camera-facing bands)";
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
		// A fill row lies along its own side, so rows tile the shape's plane edge to edge
		float3 vFlat = g_FxRecords[ (uint)( v.vLife.x + 0.5 ) * 4 + 3 ].xyz;
		if ( dot( vFlat, vFlat ) < 0.25 ) return FxRibbon( v );
		bool bShown = FxFetch( v, true );
		float flLength = length( v.vVelocityWs );
		float3 vAlong = flLength > 0.0001 ? v.vVelocityWs / flLength : g_vCameraUpDirWs;
		float3 vSide = normalize( vFlat );
		float3 vPositionWs = v.vCentreWs + vSide * v.vCorner.x * v.vCorner.z;
		float2 vUv = float2( v.vCorner.y, 0.5 - v.vCorner.x * 0.5 );
		return FxHide( FxFinish( v, vPositionWs, vUv, vAlong, vSide, 0.0 ), bShown );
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

	#include "common/pixel.hlsl"
	#include "fx/picasso_fx_ps.hlsl"

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float flAlpha = i.vVertexColor.a * FxNearFade( i );
		clip( flAlpha - 0.002 );
		return FxOutput( i, i.vVertexColor.rgb, flAlpha );
	}
}
