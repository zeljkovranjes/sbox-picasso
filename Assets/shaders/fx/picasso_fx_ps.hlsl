// The Picasso fx billboard shaders' pixel side: the layer's values (set by PicassoFxShaderDrawer on its scene
// object), samplers, the soft fade where a particle meets the world, flipbook frames and the blended output.
// Output is premultiplied (blend ONE, INV_SRC_ALPHA): FxAdditive 1 adds light, 0 covers what is behind.
#ifndef PICASSO_FX_PS_HLSL
#define PICASSO_FX_PS_HLSL

// The layer's ShaderAmount (0..1): what it means is each shader's (its header says)
float g_flFxAmount < Attribute( "FxAmount" ); Default( 0.5 ); >;
// 1 adds light (glows), 0 covers (smoke); the layer's Solid makes it 0
float g_flFxAdditive < Attribute( "FxAdditive" ); Default( 1.0 ); >;
// Inches over which a particle fades out where it meets the world behind it, and in front of the camera
float g_flFxSoftness < Attribute( "FxSoftness" ); Default( 6.0 ); >;
float g_flFxNearFade < Attribute( "FxNearFade" ); Default( 6.0 ); >;

SamplerState g_sFxWrap < Filter( BILINEAR ); AddressU( WRAP ); AddressV( WRAP ); >;
SamplerState g_sFxClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;

float3 FxWorldPosition( PixelInput i )
{
	return i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
}

// 0 where the particle touches the world behind it, 1 a softness or more in front of it
float FxDepthFade( PixelInput i )
{
	float3 vScene = Depth::GetWorldPosition( i.vPositionSs.xy );
	float flGap = dot( vScene - FxWorldPosition( i ), g_vCameraDirWs );
	return saturate( flGap / max( g_flFxSoftness, 0.01 ) );
}

// 0 at the camera, 1 a near fade beyond it: particles never pop against the lens
float FxNearFade( PixelInput i )
{
	float flDepth = dot( FxWorldPosition( i ) - g_vCameraPositionWs, g_vCameraDirWs );
	return saturate( ( flDepth - 2.0 ) / max( g_flFxNearFade, 0.01 ) );
}

// A cheap hash: 0..1 from a 2D point
float FxHash( float2 p )
{
	p = frac( p * float2( 123.34, 456.21 ) );
	p += dot( p, p + 45.32 );
	return frac( p.x * p.y );
}

// uv (0..1 in one frame) of frame n of a square sheet of flColumns × flColumns frames, row-major from the top-left,
// inset half a texel of a 128px frame so neighbours never bleed in
float2 FxSheetUv( float2 vUv, float flFrame, float flColumns )
{
	float flCount = flColumns * flColumns;
	float n = fmod( floor( flFrame ) + flCount, flCount );
	float2 vCell = float2( fmod( n, flColumns ), floor( n / flColumns ) );
	return ( vCell + clamp( vUv, 0.004, 0.996 ) ) / flColumns;
}

// The colour out: fogged (covering particles; added light isn't fogged), premultiplied, its additive share
float4 FxOutput( PixelInput i, float3 vColour, float flAlpha )
{
	flAlpha = saturate( flAlpha );
	float3 vOut = vColour;
	if ( g_bFogEnabled && g_flFxAdditive < 0.5 )
		vOut = Fog::Apply( FxWorldPosition( i ), i.vPositionSs.xy, vOut );
	return float4( vOut * flAlpha, flAlpha * ( 1.0 - g_flFxAdditive ) );
}

#endif
