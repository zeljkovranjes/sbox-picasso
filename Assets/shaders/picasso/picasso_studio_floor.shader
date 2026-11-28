// The Picasso studio's floor: a dark, slightly glossy stage (lit by the studio lights, taking your character's shadow
// and, through the renderer's screen-space reflections, a faint reflection of him), with a fine grid that fades with
// distance from him, a soft warm pool of light round his feet, and haze that thickens with distance from the camera
// until the floor becomes the backdrop behind it (picasso_studio.hlsl): no hard edge anywhere.
// Level of detail (D_PICASSO_LOD, set by PicassoShaderLodSystem through PicassoMenuStage):
// 0 full; 1 drops the fine grid and the sheen (matte, so screen-space reflection skips it too); 2 also drops the major
// grid and the backdrop's horizon in the haze (picasso_studio.hlsl), leaving a matte floor, the pool and the haze.
HEADER
{
	Description = "Picasso studio floor: grid, light pool, haze into the backdrop";
}

FEATURES
{
	#include "common/features.hlsl"
}

MODES
{
	Forward();
	Depth( S_MODE_DEPTH );
	ToolsShadingComplexity( "tools_shading_complexity.shader" );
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

	// Every value below is a constant node of the same name in the Houdini reference graph (see the Menu CLAUDE.md),
	// with the same default; the menu sets them per frame (PicassoMenuStage)
	// Where your character stands (the grid and the pool are centred there)
	float3 StudioCentre < Attribute( "StudioCentre" ); Default3( 0, 0, 0 ); >;
	float3 FloorColour < Attribute( "FloorColour" ); Default3( 0.016, 0.015, 0.014 ); >;
	float FloorRoughness < Attribute( "FloorRoughness" ); Default( 0.3 ); >;
	// Beyond this (inches from him) the floor turns matte, so only the floor near him reflects
	float FloorReflectReach < Attribute( "FloorReflectReach" ); Default( 150.0 ); >;
	// The grid glows (dark theme) or darkens the floor (light theme)
	float3 GridColour < Attribute( "GridColour" ); Default3( 0.05, 0.05, 0.05 ); >;
	float GridInk < Attribute( "GridInk" ); Default( 0.0 ); >;
	float GridStep < Attribute( "GridStep" ); Default( 8.0 ); >;
	float GridMajorEvery < Attribute( "GridMajorEvery" ); Default( 8.0 ); >;
	float GridReach < Attribute( "GridReach" ); Default( 90.0 ); >;
	float3 PoolColour < Attribute( "PoolColour" ); Default3( 0.035, 0.0315, 0.0273 ); >;
	float PoolRadius < Attribute( "PoolRadius" ); Default( 46.0 ); >;
	float HazeStart < Attribute( "HazeStart" ); Default( 140.0 ); >;
	float HazeDistance < Attribute( "HazeDistance" ); Default( 380.0 ); >;

	// gridlines_*: anti-aliased lines every `step` inches: 1 on a line, 0 between, kept about a pixel wide at any
	// distance (the reference's `pixel` footprint is this fwidth)
	float GridLines( float2 vPos, float flStep, float flWidth )
	{
		float2 vCell = vPos / flStep;
		float2 vDeriv = max( fwidth( vCell ), 0.0001 );
		float2 vWrapped = abs( frac( vCell - 0.5 ) - 0.5 ) / vDeriv;
		float flLine = 1.0 - saturate( min( vWrapped.x, vWrapped.y ) / flWidth );
		// Lines thinner than a pixel fade instead of shimmering
		return flLine * saturate( 1.5 - max( vDeriv.x, vDeriv.y ) * 6.0 );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 vPositionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		float2 vFromCentre = vPositionWs.xy - StudioCentre.xy;
		float flReach = length( vFromCentre );

		// The grid, fading out from him; the major lines a little stronger (only those at level 1, none at 2)
	#if ( D_PICASSO_LOD == 2 )
		float flGrid = 0.0;
	#elif ( D_PICASSO_LOD == 1 )
		float flNear = exp( -( flReach * flReach ) / max( GridReach * GridReach, 1.0 ) );
		float flGrid = GridLines( vFromCentre, GridStep * GridMajorEvery, 1.1 ) * flNear;
	#else
		float flNear = exp( -( flReach * flReach ) / max( GridReach * GridReach, 1.0 ) );
		float flMajor = GridLines( vFromCentre, GridStep * GridMajorEvery, 1.1 );
		float flMinor = GridLines( vFromCentre, GridStep, 0.8 );
		float flGrid = max( flMinor * 0.45, flMajor ) * flNear;
	#endif

		Material m = Material::From( i );
		m.Albedo = FloorColour * ( 1.0 - GridInk * flGrid );
		m.Normal = float3( 0, 0, 1 );
	#if ( D_PICASSO_LOD >= 1 )
		m.Roughness = 1.0;
	#else
		m.Roughness = lerp( FloorRoughness, 1.0, smoothstep( FloorReflectReach * 0.5, FloorReflectReach, flReach ) );
	#endif
		m.Metalness = 0;
		m.AmbientOcclusion = 1;

		// The pool of light round his feet
		float flPool = exp( -( flReach * flReach ) / max( PoolRadius * PoolRadius, 1.0 ) );
		m.Emission = GridColour * flGrid + PoolColour * flPool;

		float4 vColour = ShadingModelStandard::Shade( i, m );
		if ( DepthNormals::WantsDepthNormals() ) return vColour;

		// Haze: thickens with distance from the camera into the backdrop behind
		float flDistance = length( vPositionWs - g_vCameraPositionWs );
		float flHaze = 1.0 - exp( -max( flDistance - HazeStart, 0.0 ) / max( HazeDistance, 1.0 ) );
		vColour.rgb = lerp( vColour.rgb, StudioBackdrop( vPositionWs ), flHaze );
		return vColour;
	}
}
