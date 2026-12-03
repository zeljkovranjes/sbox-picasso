// What both Picasso look passes (picasso_postfx_grade.shader, picasso_postfx_style.shader) share: the frame they read
// (the engine's "ColorBuffer" copy, linear), taps of it in display (gamma) space, luminance, a hash and a soft clip.
// Grading and styling work in display space, where "half as bright" looks half as bright.
#ifndef PICASSO_POSTFX_COMMON_HLSL
#define PICASSO_POSTFX_COMMON_HLSL

Texture2D g_tPostColour < Attribute( "ColorBuffer" ); SrgbRead( true ); >;

// One screen pixel in uv
float2 PostTexel()
{
	return 1.0 / max( g_vRenderTargetSize.xy, float2( 1.0, 1.0 ) );
}

// The frame at uv, in display space (0..1)
float3 PostTap( float2 vUv )
{
	return SrgbLinearToGamma( saturate( g_tPostColour.SampleLevel( g_sBilinearClamp, vUv, 0 ).rgb ) );
}

// The frame at uv without filtering (pixel art, CRT texels)
float3 PostTapPoint( float2 vUv )
{
	return SrgbLinearToGamma( saturate( g_tPostColour.SampleLevel( g_sPointClamp, vUv, 0 ).rgb ) );
}

// Rec. 709 luma of a display-space colour
float PostLuma( float3 c )
{
	return dot( c, float3( 0.2126, 0.7152, 0.0722 ) );
}

// "Hash without Sine" (hash12, hash22) by David Hoskins, MIT licence (Assets/shaders/LICENSES.md):
// a 0..1 value from a 2D point, with no sine, so it looks the same on every GPU.
float PostHash12( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * 0.1031 );
	p3 += dot( p3, p3.yzx + 33.33 );
	return frac( ( p3.x + p3.y ) * p3.z );
}

float2 PostHash22( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * float3( 0.1031, 0.1030, 0.0973 ) );
	p3 += dot( p3, p3.yzx + 33.33 );
	return frac( ( p3.xx + p3.yz ) * p3.zy );
}

// Bends values above flKnee towards 1 instead of clipping them (brightened highlights keep their shape)
float3 PostSoftClip( float3 c, float flKnee )
{
	float3 vOver = max( c - flKnee, 0.0 );
	float flRoom = 1.0 - flKnee;
	return min( c, flKnee ) + vOver / ( 1.0 + vOver / flRoom );
}

#endif
