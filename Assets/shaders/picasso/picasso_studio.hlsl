// The Picasso studio's backdrop, shared by its floor and its backdrop shell so the floor fades into exactly the
// colour behind it: a soft radial gradient centred on your character (dark at the edges, warm round him) and a faint
// glow along the horizon behind him. Worked out from the view direction alone, so it holds at any resolution or
// camera distance. Colours are linear; the menu sets every value per frame (PicassoMenuStage). The horizon is
// dropped at the lowest level of detail (D_PICASSO_LOD 2).
// Ported from the Houdini reference graph's `bd_*` nodes (StudioBackdrop); see the Menu CLAUDE.md.
#ifndef PICASSO_STUDIO_HLSL
#define PICASSO_STUDIO_HLSL

float3 StudioFocus < Attribute( "StudioFocus" ); Default3( 0, 0, 39.6 ); >;
float3 StudioBackdropCentre < Attribute( "StudioBackdropCentre" ); Default3( 0.04, 0.036, 0.0312 ); >;
float3 StudioBackdropEdge < Attribute( "StudioBackdropEdge" ); Default3( 0.0035, 0.0038, 0.0048 ); >;
float StudioBackdropRadius < Attribute( "StudioBackdropRadius" ); Default( 0.18 ); >;
float3 StudioHorizonColour < Attribute( "StudioHorizonColour" ); Default3( 0.0312, 0.0344, 0.04 ); >;
float StudioHorizonHeight < Attribute( "StudioHorizonHeight" ); Default( -0.01 ); >;
float StudioHorizonSharpness < Attribute( "StudioHorizonSharpness" ); Default( 16.0 ); >;
float StudioHorizonFocus < Attribute( "StudioHorizonFocus" ); Default( 24.0 ); >;

// The backdrop seen along the view ray from the camera to a point
float3 StudioBackdrop( float3 vPointWs )
{
	// bd_ray, bd_to_focus
	float3 vRay = normalize( vPointWs - g_vCameraPositionWs );
	float3 vToFocus = normalize( StudioFocus - g_vCameraPositionWs );

	// bd_away, bd_radial, bd_gradient: 0 looking straight at your character, 1 at the radius (in 1 - cos of the angle)
	float flAway = saturate( ( 1.0 - dot( vRay, vToFocus ) ) / max( StudioBackdropRadius, 0.001 ) );
	float flRadial = 1.0 - flAway * flAway * ( 3.0 - 2.0 * flAway );
	float3 vColour = lerp( StudioBackdropEdge, StudioBackdropCentre, flRadial );

	// bd_toward, bd_horizon_focus, bd_band: a thin band at the ray's elevation, gathered behind your character; left
	// out at the lowest level of detail (D_PICASSO_LOD 2, declared by each shader that includes this)
#if ( D_PICASSO_LOD != 2 )
	float2 vFlatRay = normalize( vRay.xy + 0.0001 );
	float2 vFlatFocus = normalize( vToFocus.xy + 0.0001 );
	float flToward = saturate( dot( vFlatRay, vFlatFocus ) * 0.5 + 0.5 );
	float flBand = exp( -abs( vRay.z - StudioHorizonHeight ) * StudioHorizonSharpness );
	vColour += StudioHorizonColour * flBand * pow( flToward, StudioHorizonFocus );
#endif

	return vColour;
}

#endif
