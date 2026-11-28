// The Picasso studio's backdrop: the inside of a large shell round the stage, unlit, drawn with the soft radial
// gradient behind your character and the faint horizon glow (picasso_studio.hlsl) instead of plain black.
// Level of detail (D_PICASSO_LOD, set by PicassoShaderLodSystem through PicassoMenuStage): 0 and 1 full (it is one
// gradient already); 2 drops the horizon glow, as the floor's haze does at the same level so the two still meet.
HEADER
{
	Description = "Picasso studio backdrop: radial gradient and horizon glow";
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
	#include "common/shared.hlsl"
}

struct VertexInput
{
	#include "common/vertexinput.hlsl"
};

struct PixelInput
{
	#include "common/pixelinput.hlsl"
};

VS
{
	#include "common/vertex.hlsl"

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		return FinalizeVertex( o );
	}
}

PS
{
	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"
	#include "picasso/picasso_studio.hlsl"

	RenderState( CullMode, NONE );
	RenderState( DepthWriteEnable, false );

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 vPositionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		return float4( StudioBackdrop( vPositionWs ), 1.0 );
	}
}
