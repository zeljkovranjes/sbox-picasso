// Colour helpers for the Picasso fx high-quality shaders (Billow, Blaze, Plasma, Electric, Aurora): hue turns,
// a fire's glow by temperature, vividness. Linear colour in, linear colour out. Original Picasso code.
#ifndef PICASSO_FX_COLOUR_HLSL
#define PICASSO_FX_COLOUR_HLSL

float FxLuma( float3 c )
{
	return dot( c, float3( 0.2126, 0.7152, 0.0722 ) );
}

// Turns a colour's hue by flTurns (1 = all the way round), about the grey axis (Rodrigues' rotation)
float3 FxHueTurn( float3 c, float flTurns )
{
	float s, k;
	sincos( flTurns * 6.2831853, s, k );
	float3 vAxis = float3( 0.57735, 0.57735, 0.57735 );
	return c * k + cross( vAxis, c ) * s + vAxis * dot( vAxis, c ) * ( 1.0 - k );
}

// How far from grey a colour is: 0 grey or white, 1 a pure hue
float FxChroma( float3 c )
{
	float flMax = max( c.r, max( c.g, c.b ) );
	float flMin = min( c.r, min( c.g, c.b ) );
	return flMax > 0.0001 ? ( flMax - flMin ) / flMax : 0.0;
}

// More saturated by flAmount (0 as is), brightness kept
float3 FxVivid( float3 c, float flAmount )
{
	float l = FxLuma( c );
	return max( lerp( l.xxx, c, 1.0 + flAmount ), 0.0 );
}

// A flame's glow by its heat (0 cold .. 1 white hot): dark red, orange, yellow, then white, brighter than 1 at the
// hot end so the core blooms. A hand-fitted ramp that follows the look of black-body colours.
float3 FxGlowOfHeat( float t )
{
	t = saturate( t );
	float3 c = float3( saturate( t * 2.2 ), saturate( t * 2.2 - 0.6 ), saturate( t * 3.0 - 2.0 ) );
	c = c * c;
	return c * ( 0.6 + 3.4 * t * t * t );
}

#endif
