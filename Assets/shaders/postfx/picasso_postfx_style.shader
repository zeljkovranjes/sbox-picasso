// Picasso look, pass 1 of 2 (PicassoPostFxSystem): the player's picture style over their own camera, one full-screen
// pass before the grade (picasso_postfx_grade.shader). D_PICASSO_POSTFX_STYLE picks the style, so each variant only
// costs its own taps:
//   0 none (a copy)     1 toon (banded light, ink edges)   2 oil paint (Kuwahara)   3 sketch (pencil hatching)
//   4 pixel art (blocks, ordered dither)   5 CRT (scanlines, aperture grille, curved glass; after Timothy Lottes's
//   public-domain CRT shader)   6 night vision   7 thermal   8 glitch   9 miniature (tilt-shift)   10 noir (black
//   and white, reds kept)   11 dream (soft glow)
// PostStyleAmount (0..1) mixes the style over the picture; PostStyleSize (0..1) is each style's one size knob (line
// weight, brush, pencil spacing, pixel size, scanline count, goggle mask, palette spread, slice height, blur, kept
// colour, glow radius). Sources and licences: Assets/shaders/LICENSES.md.
HEADER
{
	Description = "Picasso look: picture styles (toon, oil paint, sketch, pixel art, CRT and more)";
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

	DynamicCombo( D_PICASSO_POSTFX_STYLE, 0..11, Sys( ALL ) );

	float g_flStyleAmount < Attribute( "PostStyleAmount" ); Default( 1.0 ); >;
	float g_flStyleSize < Attribute( "PostStyleSize" ); Default( 0.5 ); >;

	// Sobel edge strength of the luma round vUv, flStep pixels apart. Each tap sits on a pixel corner, so the bilinear
	// filter averages 2 × 2 pixels: film grain and single-pixel noise (the engine's grain runs before this pass) don't
	// read as edges.
	float Edge( float2 vUv, float2 vTexel, float flStep )
	{
		float2 s = vTexel * flStep;
		vUv += vTexel * 0.5;
		float tl = PostLuma( PostTap( vUv + float2( -s.x, -s.y ) ) );
		float tc = PostLuma( PostTap( vUv + float2( 0.0, -s.y ) ) );
		float tr = PostLuma( PostTap( vUv + float2( s.x, -s.y ) ) );
		float ml = PostLuma( PostTap( vUv + float2( -s.x, 0.0 ) ) );
		float mr = PostLuma( PostTap( vUv + float2( s.x, 0.0 ) ) );
		float bl = PostLuma( PostTap( vUv + float2( -s.x, s.y ) ) );
		float bc = PostLuma( PostTap( vUv + float2( 0.0, s.y ) ) );
		float br = PostLuma( PostTap( vUv + float2( s.x, s.y ) ) );
		float gx = ( tr + 2.0 * mr + br ) - ( tl + 2.0 * ml + bl );
		float gy = ( bl + 2.0 * bc + br ) - ( tl + 2.0 * tc + tr );
		return sqrt( gx * gx + gy * gy );
	}

	// The picture averaged over the 4 × 4 pixels round vUv (four bilinear taps on pixel corners): the film grain the
	// engine adds before this pass would otherwise flicker across Toon's bands and Sketch's hatching thresholds
	float3 Calm( float2 vUv, float2 vTexel )
	{
		return ( PostTap( vUv + vTexel * float2( -1.5, -1.5 ) ) + PostTap( vUv + vTexel * float2( 0.5, -1.5 ) )
			+ PostTap( vUv + vTexel * float2( -1.5, 0.5 ) ) + PostTap( vUv + vTexel * float2( 0.5, 0.5 ) ) ) * 0.25;
	}

	// 4 × 4 ordered (Bayer) dither threshold, -0.5..0.5
	static const float c_flBayer[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };

	float Bayer4( float2 vCell )
	{
		uint x = (uint)vCell.x & 3u;
		uint y = (uint)vCell.y & 3u;
		return ( c_flBayer[y * 4u + x] + 0.5 ) / 16.0 - 0.5;
	}

	// Mean colour and luma variance of one Kuwahara quadrant: 4 × 4 taps, flStep pixels apart, towards vDir
	float4 Quadrant( float2 vUv, float2 vTexel, float2 vDir, float flStep )
	{
		float3 vSum = 0.0;
		float flSum = 0.0;
		float flSquares = 0.0;
		[unroll]
		for ( int y = 0; y < 4; y++ )
		{
			[unroll]
			for ( int x = 0; x < 4; x++ )
			{
				float3 c = PostTap( vUv + float2( x, y ) * vDir * vTexel * flStep );
				float l = PostLuma( c );
				vSum += c;
				flSum += l;
				flSquares += l * l;
			}
		}
		float flMean = flSum / 16.0;
		return float4( vSum / 16.0, flSquares / 16.0 - flMean * flMean );
	}

	// Heat palette: black, deep blue, violet, red, orange, yellow, white
	float3 Thermal( float t )
	{
		t = saturate( t ) * 6.0;
		float3 c0 = float3( 0.0, 0.0, 0.0 );
		float3 c1 = float3( 0.05, 0.0, 0.45 );
		float3 c2 = float3( 0.5, 0.0, 0.65 );
		float3 c3 = float3( 0.9, 0.05, 0.2 );
		float3 c4 = float3( 1.0, 0.45, 0.0 );
		float3 c5 = float3( 1.0, 0.9, 0.1 );
		float3 c6 = float3( 1.0, 1.0, 1.0 );
		if ( t < 1.0 ) return lerp( c0, c1, t );
		if ( t < 2.0 ) return lerp( c1, c2, t - 1.0 );
		if ( t < 3.0 ) return lerp( c2, c3, t - 2.0 );
		if ( t < 4.0 ) return lerp( c3, c4, t - 3.0 );
		if ( t < 5.0 ) return lerp( c4, c5, t - 4.0 );
		return lerp( c5, c6, t - 5.0 );
	}

	// Lottes's gaussian: exp2( flScale * x² )
	float Gaus( float x, float flScale )
	{
		return exp2( flScale * x * x );
	}

	float3 Styled( float2 vUv, float2 vPixel, float2 vTexel, float3 c )
	{
		float flSize = saturate( g_flStyleSize );

		#if ( D_PICASSO_POSTFX_STYLE == 1 )
			// Toon: light in five bands, colours a little richer, ink where the picture changes sharply (banded from the
			// calmed picture, so grain doesn't speckle the band edges)
			float3 vCalm = Calm( vUv, vTexel );
			float l = PostLuma( vCalm );
			float flBands = 5.0;
			float flBand = floor( l * flBands + 0.35 ) / flBands + 0.5 / flBands;
			float3 vToon = vCalm * ( flBand / max( l, 0.02 ) );
			float flToonLuma = PostLuma( vToon );
			vToon = lerp( flToonLuma.xxx, vToon, 1.2 );
			float flInk = smoothstep( 0.16, 0.4, Edge( vUv, vTexel, lerp( 1.5, 3.0, flSize ) ) );
			return saturate( vToon ) * ( 1.0 - 0.9 * flInk );

		#elif ( D_PICASSO_POSTFX_STYLE == 2 )
			// Oil paint: each pixel takes the calmest of the four quadrants round it (Kuwahara)
			float flStep = lerp( 1.0, 3.0, flSize );
			float4 q0 = Quadrant( vUv, vTexel, float2( -1.0, -1.0 ), flStep );
			float4 q1 = Quadrant( vUv, vTexel, float2( 1.0, -1.0 ), flStep );
			float4 q2 = Quadrant( vUv, vTexel, float2( -1.0, 1.0 ), flStep );
			float4 q3 = Quadrant( vUv, vTexel, float2( 1.0, 1.0 ), flStep );
			float4 vBest = q0;
			if ( q1.a < vBest.a ) vBest = q1;
			if ( q2.a < vBest.a ) vBest = q2;
			if ( q3.a < vBest.a ) vBest = q3;
			return vBest.rgb;

		#elif ( D_PICASSO_POSTFX_STYLE == 3 )
			// Sketch: warm paper, pencil hatching in the darks (crossed in the darkest), outlines; shade read from the
			// calmed picture, so grain doesn't break the hatching up
			float l = PostLuma( Calm( vUv, vTexel ) );
			float flSpacing = lerp( 4.0, 10.0, flSize );
			float2 p = vPixel + PostHash22( floor( vPixel / 64.0 ) ) * 3.0;
			float flHatch1 = step( frac( ( p.x + p.y ) / flSpacing ), 0.22 ) * ( 1.0 - smoothstep( 0.3, 0.5, l ) );
			float flHatch2 = step( frac( ( p.x - p.y ) / flSpacing ), 0.22 ) * ( 1.0 - smoothstep( 0.12, 0.25, l ) );
			float flLine = smoothstep( 0.14, 0.34, Edge( vUv, vTexel, 1.5 ) );
			float flPencil = saturate( max( max( flHatch1, flHatch2 ) * 0.5, flLine ) );
			float flGrain = PostHash12( vPixel ) * 0.06;
			float3 vPaper = float3( 0.96, 0.94, 0.89 ) - flGrain;
			return lerp( vPaper, float3( 0.22, 0.22, 0.25 ), flPencil );

		#elif ( D_PICASSO_POSTFX_STYLE == 4 )
			// Pixel art: big pixels, seven levels a channel with a light ordered dither between them
			float flBlock = floor( lerp( 2.0, 12.0, flSize ) + 0.5 );
			float2 vCell = floor( vPixel / flBlock );
			float3 vBlock = PostTapPoint( ( vCell * flBlock + flBlock * 0.5 ) * vTexel );
			float flLevels = 6.0;
			return floor( vBlock * flLevels + 0.5 + Bayer4( vCell ) * 0.75 ) / flLevels;

		#elif ( D_PICASSO_POSTFX_STYLE == 5 )
			// CRT: curved glass, a low-resolution picture drawn in gaussian scanlines through an aperture grille
			float2 vWarp = vUv * 2.0 - 1.0;
			vWarp *= 1.0 + float2( 0.031, 0.041 ) * vWarp.yx * vWarp.yx;
			float2 vScreen = vWarp * 0.5 + 0.5;
			if ( vScreen.x < 0.0 || vScreen.x > 1.0 || vScreen.y < 0.0 || vScreen.y > 1.0 ) return float3( 0.0, 0.0, 0.0 );
			float flLines = lerp( 300.0, 150.0, flSize );
			float2 vRes = float2( flLines * g_vRenderTargetSize.x / max( g_vRenderTargetSize.y, 1.0 ), flLines );
			float2 vPos = vScreen * vRes;
			float2 vCentre = floor( vPos ) + 0.5;
			float flDy = vPos.y - vCentre.y;
			// Three texels across the line, blurred horizontally (hardPix -3), and the lines above and below
			float3 vLine = 0.0;
			float3 vAbove = 0.0;
			float3 vBelow = 0.0;
			float flWeights = 0.0;
			[unroll]
			for ( int k = -1; k <= 1; k++ )
			{
				float w = Gaus( vPos.x - ( vCentre.x + k ), -3.0 );
				vLine += SrgbGammaToLinear( PostTapPoint( ( vCentre + float2( k, 0.0 ) ) / vRes ) ) * w;
				vAbove += SrgbGammaToLinear( PostTapPoint( ( vCentre + float2( k, -1.0 ) ) / vRes ) ) * w;
				vBelow += SrgbGammaToLinear( PostTapPoint( ( vCentre + float2( k, 1.0 ) ) / vRes ) ) * w;
				flWeights += w;
			}
			// Scanlines (hardScan -8), in linear light
			float3 vLight = ( vLine * Gaus( flDy, -8.0 ) + vAbove * Gaus( flDy + 1.0, -8.0 ) + vBelow * Gaus( flDy - 1.0, -8.0 ) ) / flWeights;
			// Aperture grille: every third column red, green or blue (maskDark 0.5, maskLight 1.5)
			float flColumn = frac( vPixel.x / 3.0 );
			float3 vMask = float3( 0.5, 0.5, 0.5 );
			if ( flColumn < 0.333 ) vMask.r = 1.5;
			else if ( flColumn < 0.666 ) vMask.g = 1.5;
			else vMask.b = 1.5;
			// 1.6 makes up what the scanline gaps (0.75) and the grille (0.83) take, so the screen keeps its brightness
			vLight *= vMask * 1.6;
			// The glass darkens towards its corners
			float2 vEdge = abs( vWarp );
			vLight *= 1.0 - 0.35 * dot( vEdge, vEdge ) * 0.5;
			return SrgbLinearToGamma( PostSoftClip( vLight, 0.8 ) );

		#elif ( D_PICASSO_POSTFX_STYLE == 6 )
			// Night vision: light amplified into green phosphor, noisy, through goggles as the size grows
			float l = PostLuma( c );
			float flGain = 1.0 - exp( -l * 4.0 );
			float flNoise = PostHash12( vPixel + floor( g_flTime * 30.0 ) * float2( 41.0, 23.0 ) ) - 0.5;
			float flScan = 0.93 + 0.07 * sin( vPixel.y * 1.7 + g_flTime * 4.0 );
			float3 vGreen = float3( 0.12, 1.0, 0.28 ) * saturate( flGain + flNoise * 0.18 ) * flScan;
			float2 vFromMiddle = ( vUv - 0.5 ) * float2( g_vRenderTargetSize.x / max( g_vRenderTargetSize.y, 1.0 ), 1.0 );
			float flRadius = lerp( 1.2, 0.48, flSize );
			float flMask = 1.0 - smoothstep( flRadius - 0.08, flRadius, length( vFromMiddle ) );
			return vGreen * flMask;

		#elif ( D_PICASSO_POSTFX_STYLE == 7 )
			// Thermal: brightness and warm colours read as heat, softened a little like a real sensor
			float3 vSoft = ( c * 2.0 + PostTap( vUv + float2( vTexel.x * 2.0, 0.0 ) ) + PostTap( vUv - float2( vTexel.x * 2.0, 0.0 ) )
				+ PostTap( vUv + float2( 0.0, vTexel.y * 2.0 ) ) + PostTap( vUv - float2( 0.0, vTexel.y * 2.0 ) ) ) / 6.0;
			float flHeat = PostLuma( vSoft ) * 0.75 + ( vSoft.r - vSoft.b ) * 0.35 + 0.08;
			float flSpread = lerp( 0.7, 1.6, flSize );
			return Thermal( ( flHeat - 0.5 ) * flSpread + 0.5 );

		#elif ( D_PICASSO_POSTFX_STYLE == 8 )
			// Glitch: slices jump sideways for a few frames at a time, colour channels torn apart
			float flRows = lerp( 48.0, 10.0, flSize );
			float flTick = floor( g_flTime * 9.0 );
			float flRow = floor( vUv.y * flRows );
			float flChance = PostHash12( float2( flRow, flTick ) );
			float flJump = flChance > 0.82 ? ( PostHash12( float2( flTick, flRow * 1.3 ) ) - 0.5 ) * 0.12 : 0.0;
			float flSplit = 0.004 + abs( flJump ) * 0.25;
			float2 vAt = float2( vUv.x + flJump, vUv.y );
			float3 vTorn = float3( PostTap( vAt + float2( flSplit, 0.0 ) ).r, PostTap( vAt ).g, PostTap( vAt - float2( flSplit, 0.0 ) ).b );
			// Now and then a slice inverts, and fine lines crawl
			if ( flChance > 0.985 ) vTorn = 1.0 - vTorn;
			vTorn *= 0.94 + 0.06 * step( 0.5, frac( vPixel.y * 0.5 + g_flTime * 7.0 ) );
			return vTorn;

		#elif ( D_PICASSO_POSTFX_STYLE == 9 )
			// Miniature: sharp across the middle band, blurred above and below, colours a little brighter
			float flAway = smoothstep( 0.08, 0.45, abs( vUv.y - 0.5 ) );
			float flRadius = flAway * lerp( 3.0, 12.0, flSize );
			float3 vBlur = c;
			if ( flRadius > 0.25 )
			{
				vBlur = 0.0;
				[unroll]
				for ( int k = 0; k < 12; k++ )
				{
					// Golden-angle spiral over a disc
					float r = sqrt( ( k + 0.5 ) / 12.0 ) * flRadius;
					float a = k * 2.39996;
					vBlur += PostTap( vUv + float2( cos( a ), sin( a ) ) * r * vTexel );
				}
				vBlur /= 12.0;
			}
			float l = PostLuma( vBlur );
			vBlur = lerp( l.xxx, vBlur, 1.35 );
			return saturate( lerp( vBlur, vBlur * vBlur * ( 3.0 - 2.0 * vBlur ), 0.35 ) );

		#elif ( D_PICASSO_POSTFX_STYLE == 10 )
			// Noir: hard black and white; the size keeps more of the reds in colour
			float l = PostLuma( c );
			float flGrey = saturate( ( l - 0.5 ) * 1.6 + 0.5 );
			flGrey = flGrey * flGrey * ( 3.0 - 2.0 * flGrey );
			float flRed = saturate( ( c.r - max( c.g, c.b ) ) * 4.0 - 0.3 ) * flSize;
			return lerp( flGrey.xxx, saturate( c * float3( 1.25, 0.85, 0.85 ) ), flRed );

		#elif ( D_PICASSO_POSTFX_STYLE == 11 )
			// Dream: the bright parts bloom softly outwards, colours turn pastel
			float flRadius = lerp( 4.0, 16.0, flSize );
			float3 vGlow = 0.0;
			[unroll]
			for ( int k = 0; k < 8; k++ )
			{
				float a = k * 0.785398 + 0.39;
				float3 vTapped = PostTap( vUv + float2( cos( a ), sin( a ) ) * flRadius * vTexel );
				vGlow += vTapped * smoothstep( 0.45, 0.9, PostLuma( vTapped ) );
			}
			vGlow /= 8.0;
			float3 vDream = 1.0 - ( 1.0 - c ) * ( 1.0 - vGlow * 1.4 );
			float l = PostLuma( vDream );
			return saturate( lerp( l.xxx, vDream, 0.8 ) * 0.92 + 0.07 );

		#else
			return c;
		#endif
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = CalculateViewportUv( i.vPosition.xy );
		float4 vSource = g_tPostColour.SampleLevel( g_sBilinearClamp, vUv, 0 );
		float3 c = SrgbLinearToGamma( saturate( vSource.rgb ) );
		float3 vStyled = Styled( vUv, i.vPosition.xy, PostTexel(), c );
		return float4( SrgbGammaToLinear( saturate( lerp( c, vStyled, saturate( g_flStyleAmount ) ) ) ), vSource.a );
	}
}
