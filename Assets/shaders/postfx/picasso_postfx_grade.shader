// Picasso look, pass 2 of 2 (PicassoPostFxSystem): the player's colour grade, lens and film over their own camera in
// one full-screen pass, after the engine's post-processing and before the UI. In order: AMD FidelityFX Contrast
// Adaptive Sharpening (CAS, MIT licence: the 5-tap, per-channel form of CasFilter's no-scaling path), a radial colour
// fringe, exposure and white balance (linear light), then in display space: a soft highlight shoulder, contrast,
// teal-and-orange split toning, saturation, vibrance, a faded (matte) black, the vignette and animated film grain.
// Every value at 0 leaves the picture as it was. Sources and licences: Assets/shaders/LICENSES.md.
HEADER
{
	Description = "Picasso look: colour grade, sharpening, lens and film grain";
}

MODES
{
	Default();
	Forward();
}

COMMON
{
	#include "postprocess/shared.hlsl"
}

struct VertexInput
{
	float3 vPositionOs : POSITION < Semantic( PosXyz ); >;
	float2 vTexCoord : TEXCOORD0 < Semantic( LowPrecisionUv ); >;
};

struct PixelInput
{
	float4 vPosition : SV_Position;
	float2 vUv : TEXCOORD0;
};

VS
{
	PixelInput MainVs( VertexInput i )
	{
		PixelInput o;
		o.vPosition = float4( i.vPositionOs.xy, 0.0, 1.0 );
		o.vUv = i.vTexCoord;
		return o;
	}
}

PS
{
	#include "postprocess/common.hlsl"
	#include "postfx/picasso_postfx_common.hlsl"

	// Stops of exposure (-2..2), and -1..1 for the rest unless noted
	float g_flExposure < Attribute( "PostExposure" ); Default( 0.0 ); >;
	float g_flContrast < Attribute( "PostContrast" ); Default( 0.0 ); >;
	float g_flSaturation < Attribute( "PostSaturation" ); Default( 0.0 ); >;
	float g_flVibrance < Attribute( "PostVibrance" ); Default( 0.0 ); >;
	float g_flWarmth < Attribute( "PostWarmth" ); Default( 0.0 ); >;
	float g_flTint < Attribute( "PostTint" ); Default( 0.0 ); >;
	// 0..1
	float g_flSplit < Attribute( "PostSplitTone" ); Default( 0.0 ); >;
	float g_flFade < Attribute( "PostFade" ); Default( 0.0 ); >;
	float g_flVignette < Attribute( "PostVignette" ); Default( 0.0 ); >;
	float g_flGrain < Attribute( "PostGrain" ); Default( 0.0 ); >;
	float g_flSharpen < Attribute( "PostSharpen" ); Default( 0.0 ); >;
	float g_flFringe < Attribute( "PostFringe" ); Default( 0.0 ); >;

	// CAS (no scaling, per channel) over the cross b, d, e, f, h round the pixel, in display space
	float3 Sharpened( float2 vUv, float2 vTexel )
	{
		float3 b = PostTap( vUv + float2( 0.0, -vTexel.y ) );
		float3 d = PostTap( vUv + float2( -vTexel.x, 0.0 ) );
		float3 e = PostTap( vUv );
		float3 f = PostTap( vUv + float2( vTexel.x, 0.0 ) );
		float3 h = PostTap( vUv + float2( 0.0, vTexel.y ) );

		float3 vMin = min( min( min( d, e ), min( f, b ) ), h );
		float3 vMax = max( max( max( d, e ), max( f, b ) ), h );
		// Smooth distance to the signal's limits over its peak, shaped by a square root
		float3 vAmp = sqrt( saturate( min( vMin, 1.0 - vMax ) / max( vMax, 0.0001 ) ) );
		// The negative lobe: -1/8 (light) to -1/5 (full)
		float flPeak = -1.0 / lerp( 8.0, 5.0, saturate( g_flSharpen ) );
		float3 w = vAmp * flPeak;
		return saturate( ( e + ( b + d + f + h ) * w ) / ( 1.0 + 4.0 * w ) );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = CalculateViewportUv( i.vPosition.xy );
		float2 vTexel = PostTexel();
		float4 vSource = g_tPostColour.SampleLevel( g_sBilinearClamp, vUv, 0 );

		float3 c = g_flSharpen > 0.001 ? Sharpened( vUv, vTexel ) : SrgbLinearToGamma( saturate( vSource.rgb ) );

		// Colour fringe: red and blue pulled apart towards the frame's edges (up to 6 pixels at the corners)
		if ( g_flFringe > 0.001 )
		{
			float2 vShift = ( vUv - 0.5 ) * g_flFringe * 12.0 * vTexel * length( ( vUv - 0.5 ) * 2.0 );
			c.r = PostTap( vUv + vShift ).r;
			c.b = PostTap( vUv - vShift ).b;
		}

		// Exposure and white balance in linear light; white balance keeps the brightness
		float3 l = SrgbGammaToLinear( c ) * exp2( g_flExposure );
		float flBefore = PostLuma( l );
		l *= float3( 1.0 + 0.3 * g_flWarmth, 1.0 - 0.15 * g_flTint, 1.0 - 0.3 * g_flWarmth );
		l *= flBefore / max( PostLuma( l ), 0.0001 );
		c = SrgbLinearToGamma( PostSoftClip( max( l, 0.0 ), 0.8 ) );

		// Contrast: towards a smooth S-curve, or towards mid grey
		if ( g_flContrast >= 0.0 )
			c = lerp( c, c * c * ( 3.0 - 2.0 * c ), g_flContrast );
		else
			c = lerp( c, float3( 0.5, 0.5, 0.5 ), -g_flContrast * 0.5 );

		// Split toning: cool shadows, warm highlights, brightness kept
		float flLuma = PostLuma( c );
		if ( g_flSplit > 0.001 )
		{
			float3 vTeal = float3( -0.07, 0.015, 0.09 );
			float3 vOrange = float3( 0.09, 0.02, -0.08 );
			c += g_flSplit * lerp( vTeal, vOrange, smoothstep( 0.15, 0.85, flLuma ) );
			c += flLuma - PostLuma( c );
		}

		// Saturation (all colours alike), then vibrance (dull colours most, vivid ones barely)
		c = lerp( flLuma.xxx, c, 1.0 + g_flSaturation );
		float flChroma = saturate( max( c.r, max( c.g, c.b ) ) - min( c.r, min( c.g, c.b ) ) );
		c = lerp( flLuma.xxx, c, 1.0 + g_flVibrance * ( 1.0 - flChroma ) );
		c = saturate( c );

		// Matte: blacks lifted, whites eased
		float flBlack = 0.13 * g_flFade;
		float flWhite = 1.0 - 0.04 * g_flFade;
		c = flBlack + ( flWhite - flBlack ) * c;

		// Vignette, round on any screen shape
		float2 vFromMiddle = ( vUv - 0.5 ) * float2( g_vRenderTargetSize.x / max( g_vRenderTargetSize.y, 1.0 ), 1.0 );
		c *= 1.0 - g_flVignette * smoothstep( 0.35, 1.0, length( vFromMiddle ) * 1.15 );

		// Film grain, strongest in the mid tones, a new pattern every frame (24 a second)
		if ( g_flGrain > 0.001 )
		{
			float flFrame = floor( g_flTime * 24.0 );
			float2 vPixel = i.vPosition.xy;
			float flNoise = PostHash12( vPixel + flFrame * float2( 37.0, 17.0 ) ) + PostHash12( vPixel * 1.7 + flFrame * float2( 11.0, 53.0 ) ) - 1.0;
			float flMid = 1.0 - abs( PostLuma( c ) * 2.0 - 1.0 ) * 0.6;
			c += flNoise * g_flGrain * 0.14 * flMid;
		}

		return float4( SrgbGammaToLinear( saturate( c ) ), vSource.a );
	}
}
