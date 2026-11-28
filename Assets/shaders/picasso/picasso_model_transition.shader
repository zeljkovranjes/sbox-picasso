// The character-switch transition (PicassoModelsTransition, PicassoTurntable): a glitch swap drawn by an overlay. The
// body keeps its own materials the whole time; two bone-merged copies of each renderer (PicassoGlitchSwap) wear this one
// translucent material and redraws the body's place on screen from the picture already there (the frame buffer copy)
// and the depth buffer, which tells the body's pixels (inside the bodies' box, Mask) from the scene behind:
// - dropout: blocks of the body (Drop of them, a grid of about 40 to a body height) are holes: the copy draws the
//   scene behind there, rebuilt from the nearest screen pixels beside the body on the same row, so the body falls
//   apart into a sparse mosaic; after the swap the other blocks are the holes, so the new body re-forms from the old
//   one's;
// - slices: bands of the body (by height) shift sideways and a few stretch (the pixel-sort tear). The tear copy
//   (Tear 1) moves its bands, stretching out towards their shift, and draws only where they moved; the copy in place
//   (Tear 0) never moves, so a limb a band moved off is still covered. Each pixel shows the body's picture from where
//   its band came from, or the scene behind where that is not the body;
// - the body's own picture, moshed (macroblocks taken from a little way off), a few blocks channel-tinted red or
//   cyan, scanlined, with grain; the blocks at the dropout's edge glow white in the mood's colour, pixel-sort streaks
//   glow, and a red and cyan fringe lines the sliced silhouette (the RGB split; it also plays the settle).
// Everything is measured in the body's frame (FrameBottom, FrameHeight, FrameCentre: the old body's bounds, kept for
// both bodies), so any model of any size works and the pattern carries over the swap; Mask is the box round both
// bodies and what they carry, from the frame. The copy is drawn a little towards the camera so it lies over the
// body it copies.
// Veil (reduce motion, and level of detail 2): no glitch at all, only the body's picture softened (a blur), rising to
// whole at the swap and back: a calm fade that hides the change.
// Plain (F_GLITCH_PLAIN, materials/models/picasso_model_transition_plain.vmat): no frame buffer copy and no depth, for
// previews and for glitches past the screen-copy budget (PicassoGlitchBudget): the dropout blocks are near-black, the
// kept blocks keep the body with the tints, scanlines and glowing edges over it, and while Cover is whole the body is
// a mosaic of the same palette (grey, white, a few red and cyan) with the dropout dark; the veil is a flat dark fade.
// Ported from the Houdini look-development network (picasso_glitch_swap.hipnc: /obj/proxy_bodies/vs_port_* for the
// slices, /img/picasso_glitch/ps_port for the pixel part); the textures are its layers tex_a and tex_b.
// Level of detail (D_PICASSO_LOD, set by PicassoShaderLodSystem through PicassoGlitchSwap.SetLevel):
// 0 full; 1 drops the datamosh, the channel tints, the pixel-sort streaks, the scanlines, the grain and the sliced
// fringe (a rim fringe instead); 2 is the veil only.
HEADER
{
	Description = "Picasso model transition: glitch swap overlay (dropout mosaic, slices, datamosh, RGB split, scanlines)";
}

FEATURES
{
	#include "common/features.hlsl"
	Feature( F_GLITCH_PLAIN, 0..1, "Glitch" );
}

MODES
{
	Forward();
}

COMMON
{
	#define BLEND_MODE_ALREADY_SET 1
	#include "common/shared.hlsl"

	// The body's frame (world inches): the old body's bounds, kept for both bodies
	float g_flFrameBottom < Attribute( "FrameBottom" ); Default( 0.0 ); >;
	float g_flFrameHeight < Attribute( "FrameHeight" ); Default( 72.0 ); >;
	float3 g_vFrameCentre < Attribute( "FrameCentre" ); Default3( 0.0, 0.0, 36.0 ); >;
	// The box round both bodies and what they carry (Mask): half a body height round the centre line across, from the
	// floor to a quarter above the old body's top, so a taller or wider new body is inside it too
	float3 GlitchMaskMins() { float h = max( g_flFrameHeight, 1.0 ); return float3( g_vFrameCentre.xy - h * 0.5, g_flFrameBottom ); }
	float3 GlitchMaskMaxs() { float h = max( g_flFrameHeight, 1.0 ); return float3( g_vFrameCentre.xy + h * 0.5, g_flFrameBottom + h * 1.25 ); }

	// The timeline (PicassoGlitchTimeline), 0 to 1 unless said
	float g_flSlice < Attribute( "Slice" ); Default( 0.0 ); >;
	float g_flSort < Attribute( "Sort" ); Default( 0.0 ); >;
	// The pattern's step (a whole number, 12 a second while it plays)
	float g_flSeed < Attribute( "Seed" ); Default( 0.0 ); >;
	// Plain: the share of the body's blocks drawn as the mosaic (1 hides the whole silhouette)
	float g_flCover < Attribute( "Cover" ); Default( 0.0 ); >;
	// Which of a renderer's two copies (PicassoGlitchSwap): 0 stays exactly over the body and draws the glitch there,
	// 1 has its slice bands moved and draws only where they moved (the tear past the silhouette)
	float g_flTear < Attribute( "Tear" ); Default( 0.0 ); >;

	CreateInputTexture2D( GlitchA, Linear, 8, "", "_glitcha", "Glitch,10/10", Default4( 0.5, 0.5, 0.0, 0.5 ) );
	CreateInputTexture2D( GlitchB, Linear, 8, "", "_glitchb", "Glitch,10/20", Default4( 0.5, 0.5, 0.5, 0.0 ) );
	// a: macroblocks, slice bands, pixel-sort streaks, grain; b: datamosh vectors (rg), dropout order, sort ramp
	Texture2D g_tGlitchA < Channel( RGBA, Box( GlitchA ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;
	Texture2D g_tGlitchB < Channel( RGBA, Box( GlitchB ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;

	// The camera's right across the screen
	float3 GlitchRight()
	{
		return normalize( cross( g_vCameraDirWs, g_vCameraUpDirWs ) );
	}

	// One band's shift (inches) and stretch, for height share v: 9 to 14 bands, a pick of them active
	float2 GlitchSlice( float v )
	{
		float flBands = floor( 9.0 + 6.0 * frac( g_flSeed * 0.37 ) );
		float flBand = floor( v * flBands );
		float flRow = frac( ( flBand + 0.5 ) / flBands * 0.22 + g_flSeed * 0.311 );
		float4 vA = g_tGlitchA.SampleLevel( g_sPointWrap, float2( frac( 0.37 + g_flSeed * 0.173 ), flRow ), 0 );
		float flValue = vA.g;
		float flActive = smoothstep( 1.0 - g_flSlice * 0.55, 1.02 - g_flSlice * 0.55, frac( flValue * 7.31 ) );
		float flShift = ( frac( flValue * 13.7 ) - 0.5 ) * 2.0 * flActive * g_flSlice * g_flFrameHeight * 0.13;
		float flStretch = 1.0 + g_flSort * flActive * ( frac( flValue * 3.7 ) > 0.7 ? 1.0 : 0.0 ) * 0.6;
		return float2( flShift, flStretch );
	}

	// How far a point at height share v, x body heights across from the centre, moves across (inches). Whole bands
	// (bShift: the plain variant before its mosaic covers the body) shift and stretch; otherwise a band only stretches
	// out towards its shift, from the centre line, so it still covers where it was and its pixels pick the picture
	// from where the band came from.
	float GlitchMove( float v, float x, bool bShift )
	{
		float2 vSlice = GlitchSlice( v );
		float flHeight = max( g_flFrameHeight, 1.0 );
		if ( bShift ) return x * flHeight * ( vSlice.y - 1.0 ) + vSlice.x;
		float flOut = abs( vSlice.x ) / ( flHeight * 0.13 ) * 1.4;
		return x * flHeight * ( ( vSlice.y - 1.0 ) + ( x * vSlice.x > 0.0 ? flOut : 0.0 ) );
	}
}

struct VertexInput
{
	#include "common/vertexinput.hlsl"
};

struct PixelInput
{
	#include "common/pixelinput.hlsl"
	// The scene behind is read on each row from just outside the Mask on the left and on the right (clip space)
	float4 vSideLeftPs : TEXCOORD12;
	float4 vSideRightPs : TEXCOORD13;
	// x: the height share; y: how far the vertex moved across; zw: where it was in the body's frame on screen
	// (across and up, in body heights from the centre)
	float4 vGlitch : TEXCOORD14;
	// Where it was before it moved (clip space): the plain variant's moved slabs
	float4 vSourcePs : TEXCOORD15;
};

VS
{
	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );
	StaticCombo( S_GLITCH_PLAIN, F_GLITCH_PLAIN, Sys( ALL ) );

	#include "common/vertex.hlsl"

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		float3 vRight = GlitchRight();
		float flHeight = max( g_flFrameHeight, 1.0 );
		float3 vFromCentre = o.vPositionWs.xyz - g_vFrameCentre;
		float flV = ( o.vPositionWs.z - g_flFrameBottom ) / flHeight;
		float2 vBody = float2( dot( vFromCentre, vRight ), dot( vFromCentre, g_vCameraUpDirWs ) ) / flHeight;
		o.vSourcePs = Position3WsToPs( o.vPositionWs.xyz );

		// The Mask's sides across the screen, a little out
		o.vSideLeftPs = Position3WsToPs( g_vFrameCentre - vRight * flHeight * 0.55 );
		o.vSideRightPs = Position3WsToPs( g_vFrameCentre + vRight * flHeight * 0.55 );

		float flMoved = 0.0;
	#if ( D_PICASSO_LOD < 2 )
		if ( g_flTear > 0.5 && ( g_flSlice > 0.0 || g_flSort > 0.0 ) )
		{
			flMoved = GlitchMove( flV, vBody.x, S_GLITCH_PLAIN && g_flCover < 0.999 );
			o.vPositionWs.xyz += vRight * flMoved;
		}
	#endif
		// Towards the camera along the view ray (the copy stays where it is on screen), more where a band moved
		float3 vToCamera = normalize( g_vCameraPositionWs - o.vPositionWs.xyz );
		o.vPositionWs.xyz += vToCamera * ( flHeight * 0.006 + abs( flMoved ) * 0.6 );
		o.vPositionPs = Position3WsToPs( o.vPositionWs.xyz );
		o.vGlitch = float4( flV, flMoved, vBody );
		return FinalizeVertex( o );
	}
}

PS
{
	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	// Premultiplied: a pixel is redrawn whole (alpha 1), the fringe, edges and streaks are added (alpha 0)
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, ONE );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ONE );
	RenderState( DstBlendAlpha, INV_SRC_ALPHA );
	RenderState( BlendOpAlpha, ADD );
	// Every copy draws over the whole body, whatever lies in front of its own part (a hat over the head, paint over
	// the skin): what a pixel shows is decided on screen, so the copies of all parts draw the same there
	RenderState( DepthEnable, false );
	RenderState( DepthWriteEnable, false );
	#define S_TRANSLUCENT 1

	#include "common/pixel.hlsl"
	#include "common/classes/Depth.hlsl"

	// Plain: no frame buffer copy (previews, and glitches past the screen-copy budget)
	StaticCombo( S_GLITCH_PLAIN, F_GLITCH_PLAIN, Sys( ALL ) );
	BoolAttribute( bWantsFBCopyTexture, S_GLITCH_PLAIN == 0 );
	Texture2D g_tFrameBufferCopyTexture < Attribute( "FrameBufferCopyTexture" ); SrgbRead( false ); >;

	// The share of the body's blocks that are holes
	float g_flDrop < Attribute( "Drop" ); Default( 0.0 ); >;
	// 1 after the swap: the other blocks are the holes
	float g_flSwapped < Attribute( "Swapped" ); Default( 0.0 ); >;
	float g_flMosh < Attribute( "Mosh" ); Default( 0.0 ); >;
	// The RGB split (negative while the settle swings back)
	float g_flSplit < Attribute( "Split" ); Default( 0.0 ); >;
	float g_flScan < Attribute( "Scan" ); Default( 0.0 ); >;
	float g_flEdge < Attribute( "Edge" ); Default( 0.0 ); >;
	// Reduce motion: the veil only
	float g_flCalm < Attribute( "Calm" ); Default( 0.0 ); >;
	// The veil's strength (reduce motion, level of detail 2)
	float g_flVeil < Attribute( "Veil" ); Default( 0.0 ); >;
	float3 g_vMoodColour < Attribute( "MoodColour" ); Default3( 1.0, 0.9, 0.78 ); >;
	// Frame-capture checks only (never set in play): 1 draws the holes pure green and the body's kept blocks pure red,
	// so a capture can count how much of the silhouette is gone; 2 (screen variant) draws everywhere a copy reaches,
	// blue where the depth says body (inside the Mask) and yellow where not
	float g_flProbe < Attribute( "Probe" ); Default( 0.0 ); >;

	float4 GlitchA( float2 uv ) { return g_tGlitchA.Sample( g_sPointWrap, float2( uv.x, -uv.y ) ); }
	float4 GlitchB( float2 uv ) { return g_tGlitchB.Sample( g_sPointWrap, float2( uv.x, -uv.y ) ); }

	float3 Screen( float2 uv, float flMip )
	{
		return g_tFrameBufferCopyTexture.SampleLevel( g_sTrilinearMirror, uv * g_vFrameBufferCopyInvSizeAndUvScale.zw, flMip ).rgb;
	}

	// The body's picture softened: eight taps round the pixel, a sixtieth of the body's height out
	float3 Veiled( float2 uv, float2 vPerBody )
	{
		float3 vSum = Screen( uv, 2.0 ) * 2.0;
		[unroll]
		for ( int k = 0; k < 8; k++ )
		{
			float a = k * 0.785398;
			vSum += Screen( uv + float2( cos( a ), sin( a ) ) * vPerBody * 0.016, 2.0 );
		}
		return vSum / 10.0;
	}

	// Whether the screen shows one of the bodies (or what they carry) at uv: the depth there lies in the Mask, above
	// the floor
	float IsBody( float2 uv )
	{
		float2 vPixel = clamp( uv, 0.0, 0.9999 ) / g_vInvViewportSize.xy;
		float3 vWs = Depth::GetWorldPosition( vPixel );
		float3 vMins = GlitchMaskMins();
		float3 vIn = step( vMins, vWs ) * step( vWs, GlitchMaskMaxs() );
		return vIn.x * vIn.y * vIn.z * step( vMins.z + 1.0, vWs.z );
	}

	// Screen uv of a clip-space position
	float2 ScreenUv( float4 vPs )
	{
		float2 uv = vPs.xy / vPs.w * 0.5 + 0.5;
		return float2( uv.x, 1.0 - uv.y );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 vPositionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		float3 vRight = GlitchRight();
		float flHeight = max( g_flFrameHeight, 1.0 );
		float2 vBody = i.vGlitch.zw;

		// This pixel on screen, and one body height in screen uv
		float2 vHere = i.vPositionSs.xy * g_vInvViewportSize.xy;
		float flPerPixel = max( length( float2( ddx( vBody.y ), ddy( vBody.y ) ) ), 1e-5 );
		float2 vPerBody = g_vInvViewportSize.xy / flPerPixel;

		// The tear copy draws only where its bands moved (the copy in place draws the rest, and the veil)
		if ( g_flTear > 0.5 ) clip( abs( i.vGlitch.y ) - flHeight * 0.002 );

	#if ( D_PICASSO_LOD == 2 )
		bool bVeil = true;
	#else
		bool bVeil = g_flCalm > 0.5;
	#endif
		if ( bVeil )
		{
			clip( g_flVeil - 0.002 );
	#if S_GLITCH_PLAIN
			return float4( g_vMoodColour * 0.08 * g_flVeil, g_flVeil );
	#else
			return float4( Veiled( vHere, vPerBody ) * g_flVeil, g_flVeil );
	#endif
		}

		// This pixel's place in the body's frame (where the copy is now: the blocks stay put on screen), and its band
		float flMovedBy = i.vGlitch.y;
		float2 vCell = float2( vBody.x + flMovedBy / flHeight, vBody.y );
		float flMoved = 0.0;
		float2 vSlice = float2( 0.0, 1.0 );
	#if ( D_PICASSO_LOD < 2 )
		if ( g_flSlice > 0.0 || g_flSort > 0.0 )
		{
			bool bShift = S_GLITCH_PLAIN && g_flCover < 0.999;
			float flWanted = GlitchMove( i.vGlitch.x, vBody.x, bShift );
			// Only the tear copy is moved; the copy in place draws its band's picture where it is
			flMoved = g_flTear > 0.5 && abs( flWanted ) > flHeight * 0.002 ? 1.0 : 0.0;
			vSlice = GlitchSlice( i.vGlitch.x );
	#if S_GLITCH_PLAIN
			// Seams: while whole bands shift (the body still shows under them), a tear triangle that would stretch
			// across a band line is cut off there, so each band moves whole
			if ( bShift && g_flTear > 0.5 ) clip( flHeight * 0.006 + abs( flWanted ) * 0.02 - abs( flWanted - flMovedBy ) );
	#endif
		}
	#endif

		float2 vSeed = float2( frac( g_flSeed * 0.137 ), frac( g_flSeed * 0.291 ) );
		float2 vTex = vCell * 0.62 + vSeed;
		float2 vFixed = vCell * 0.62 + 0.5;
		float4 vA = GlitchA( vTex );
		float4 vB = GlitchB( vTex );

		// Dropout: the old body loses Drop of its blocks; after the swap the new one has the other blocks back first
		float flOrder = frac( GlitchB( vFixed ).b + GlitchA( vFixed ).r );
		float flField = g_flSwapped > 0.5 ? 1.0 - flOrder : flOrder;
		float flKeep = g_flDrop <= 0.0 ? 1.0 : ( flField >= g_flDrop ? 1.0 : 0.0 );
		float flEdged = g_flDrop <= 0.0 ? 0.0 : 1.0 - saturate( ( flField - g_flDrop ) / 0.03 );
		float flScanLine = 0.5 + 0.5 * sin( i.vPositionSs.y * 1.5707963 );

		// Glows: the pixel-sort streaks and the dropout's edge blocks
		float3 vGlow = g_vMoodColour * flEdged * g_flEdge * 0.9;
	#if ( D_PICASSO_LOD == 0 )
		float4 vStreak = GlitchA( float2( vCell.x * 0.15 + g_flSeed * 0.1, vCell.y * 0.9 ) );
		vGlow += g_vMoodColour * g_flSort * pow( vStreak.b, 3.0 ) * 0.8;
	#endif
		float flChannel = frac( vA.r * 5.3 ) >= 1.0 - abs( g_flSplit ) * 0.2 ? 1.0 : 0.0;
		float3 vTint = frac( vA.r * 11.7 ) > 0.5 ? float3( 1.25, 0.25, 0.3 ) : float3( 0.25, 0.9, 1.25 );

	#if S_GLITCH_PLAIN
		// The fringe on the rim (by the view normal)
		float3 vView = normalize( g_vCameraPositionWs - vPositionWs );
		float3 vNormal = normalize( i.vNormalWs );
		float flRim = pow( 1.0 - saturate( dot( vNormal, vView ) ), 3.0 );
		float3 vFringe = dot( vNormal, vRight ) * sign( g_flSplit ) > 0.0 ? float3( 1.0, 0.1, 0.15 ) : float3( 0.1, 0.7, 1.0 );
		float3 vAdded = vFringe * flRim * abs( g_flSplit ) * 0.6;
		float3 vDark = 0.012 + g_vMoodColour * 0.01 * flScanLine;
		if ( g_flProbe > 0.5 ) return flKeep < 0.5 ? float4( 0.0, 1.0, 0.0, 1.0 ) : float4( 1.0, 0.0, 0.0, 1.0 );
		if ( flKeep < 0.5 ) return float4( vDark, 1.0 );
		if ( g_flCover < 0.999 && flMoved < 0.5 )
		{
			// The body shows: scanlines darken it, a few blocks are tinted, the edge blocks glow
			float flShade = g_flScan * 0.22 * flScanLine;
			float3 vOver = vTint * 0.12 * flChannel + vGlow + vAdded;
			clip( flShade + dot( vOver, 1.0 ) - 0.002 );
			return float4( vOver, flShade );
		}
		// The mosaic: grey blocks of the palette, a few tinted, the edge blocks glowing
		float3 vColour = g_vMoodColour * lerp( 0.08, 0.45, vA.g * vA.g );
		vColour = lerp( vColour, vColour * vTint * 1.4, flChannel );
		vColour *= 1.0 - g_flScan * 0.22 * flScanLine;
		vColour += ( vA.a - 0.5 ) * 0.05 * g_flMosh;
		return float4( max( vColour, 0.0 ) + vGlow + vAdded, 1.0 );
	#else
		// Where this pixel's band came from (the band shifted by vSlice.x and stretched by vSlice.y from the centre)
		float flFrom = ( vCell.x - vSlice.x / flHeight ) / vSlice.y;
		float2 vSource = float2( vHere.x + ( flFrom - vCell.x ) * vPerBody.x, vHere.y );
		float flHereBody = IsBody( vHere );
		float flSourceBody = IsBody( vSource );
		float flShown = flSourceBody * flKeep;
		if ( g_flProbe > 1.5 ) return flHereBody > 0.5 ? float4( 0.0, 0.0, 1.0, 1.0 ) : float4( 1.0, 1.0, 0.0, 1.0 );
		// Not the body, and nothing of it moved here: the scene behind is already on screen
		clip( flShown + flHereBody - 0.5 );
		if ( g_flProbe > 0.5 ) return flShown < 0.5 ? float4( 0.0, 1.0, 0.0, 1.0 ) : float4( 1.0, 0.0, 0.0, 1.0 );

		if ( flShown < 0.5 )
		{
			// A hole: the scene behind, rebuilt from the nearest screen pixels on this row that aren't the bodies, left
			// and right (looked for out to a third of a body height, else just outside the Mask), blended by distance
			float2 vLeft = ScreenUv( i.vSideLeftPs );
			float2 vRightSide = ScreenUv( i.vSideRightPs );
			float3 vLeftColour = Screen( float2( vLeft.x, vHere.y ), 1.0 );
			float3 vRightColour = Screen( float2( vRightSide.x, vHere.y ), 1.0 );
			float flLeftAway = max( vHere.x - vLeft.x, 1e-4 );
			float flRightAway = max( vRightSide.x - vHere.x, 1e-4 );
			float flStep = vPerBody.x * 0.03;
			bool bLeft = false;
			bool bRight = false;
			[loop]
			for ( int k = 1; k <= 11; k++ )
			{
				float2 vL = float2( vHere.x - flStep * k, vHere.y );
				float2 vR = float2( vHere.x + flStep * k, vHere.y );
				if ( !bLeft && IsBody( vL ) < 0.5 ) { vLeftColour = Screen( vL, 0.0 ); flLeftAway = flStep * k; bLeft = true; }
				if ( !bRight && IsBody( vR ) < 0.5 ) { vRightColour = Screen( vR, 0.0 ); flRightAway = flStep * k; bRight = true; }
				if ( bLeft && bRight ) break;
			}
			float3 vBehind = lerp( vLeftColour, vRightColour, flLeftAway / ( flLeftAway + flRightAway ) );
			return float4( vBehind, 1.0 );
		}

		// The fringe: the sliced silhouette's sides, red on the right, cyan on the left (swapped in the settle)
	#if ( D_PICASSO_LOD == 0 )
		float2 vNear = float2( vPerBody.x * 0.0037, 0.0 );
		float flSides = IsBody( vSource + vNear ) - IsBody( vSource - vNear );
		float3 vFringe = ( flSides < 0.0 ) == ( g_flSplit >= 0.0 ) ? float3( 1.0, 0.1, 0.15 ) : float3( 0.1, 0.7, 1.0 );
		vGlow += vFringe * abs( flSides ) * abs( g_flSplit ) * 0.6;
		float flShade = g_flScan * 0.22 * flScanLine;
		float flMosh = vA.r >= 1.0 - g_flMosh * 0.45 ? 1.0 : 0.0;
	#else
		float3 vView = normalize( g_vCameraPositionWs - vPositionWs );
		float3 vNormal = normalize( i.vNormalWs );
		float flRim = pow( 1.0 - saturate( dot( vNormal, vView ) ), 3.0 );
		float3 vFringe = dot( vNormal, vRight ) * sign( g_flSplit ) > 0.0 ? float3( 1.0, 0.1, 0.15 ) : float3( 0.1, 0.7, 1.0 );
		vGlow += vFringe * flRim * abs( g_flSplit ) * 0.6;
		float flShade = 0.0;
		float flMosh = 0.0;
		flChannel = 0.0;
	#endif

		// The body's own picture where it stays put: only scanlines over it and the glows added, never redrawn (the
		// screen's copy is a little off the final picture)
		if ( abs( vSource.x - vHere.x ) < g_vInvViewportSize.x * 0.5 && flMosh + flChannel < 0.5 )
		{
			clip( flShade + dot( vGlow, 1.0 ) - 0.002 );
			return float4( vGlow, flShade );
		}

		// Moved, moshed (some macroblocks take their picture from a little way off) or tinted: redrawn from the screen
		float2 uv = vSource + ( vB.rg - 0.5 ) * 0.10 * g_flMosh * flMosh * vPerBody;
		float3 vColour = Screen( uv, 0.0 );
		vColour = lerp( vColour, vColour * vTint, flChannel );
		vColour *= 1.0 - flShade;
		vColour = max( vColour + ( vA.a - 0.5 ) * 0.05 * g_flMosh * flMosh, 0.0 );
		return float4( vColour + vGlow, 1.0 );
	#endif
	}
}
