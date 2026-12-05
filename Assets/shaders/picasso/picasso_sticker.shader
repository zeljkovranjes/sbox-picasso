// Picasso stickers: up to eight CS:GO-style stickers pressed onto a model from its own space (a decal, not a card
// standing off it), drawn as a translucent copy of the model laid over it (the same mesh, bone-merged when it bends, so
// it sticks through every animation, in first person and on other players). Each sticker is a box in the model's space
// (rows X, Y, Z: model space to the box's, x into the surface, y across, z up, -0.5 to 0.5 each way) wrapped round
// curves as a real sticker is, with its print (colour, premultiplied), its field (R signed distance, G where the
// material shows), what it is printed on (paper, glossy, holo, glitter, glitter holo, foil, gold foil, lenticular) and
// how worn, its die-cut border, and what it is doing (a flash, a glow, a light running round its border, another
// material for a while). The materials live in picasso_sticker.hlsl, one function per block of the Houdini reference.
// Level of detail (D_PICASSO_LOD, set by PicassoShaderLodSystem through PicassoStickerOverlay): 0 full; 1 simplified
// materials (holo without its star and sparkle cells, glitter without twinkle, lenticular without parallax ridges,
// paper, laminate and foil without bumps; see picasso_sticker.hlsl); 2 the base print only: no material, no back
// picture, no bevel on the cut edge (reactions and wear still show).
// Depth: the copy lies exactly on the model it copies, so it is drawn a hair nearer the camera along its own view ray
// (the same pixel, a nearer depth), twice as far as picasso_paint lifts body and item paint, so stickers lie over paint
// too: otherwise the two tie in depth and whatever draws later wins, and no sticker shows. Where a sticker is, it writes
// that depth: paint and garment copies drawn after it in the translucent pass (no fixed order) can't cover it.
HEADER
{
	Description = "Picasso sticker: CS:GO-style stickers projected onto any model";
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
	#define BLEND_MODE_ALREADY_SET 1
	#include "common/shared.hlsl"
}

struct VertexInput
{
	#include "common/vertexinput.hlsl"
};

struct PixelInput
{
	#include "common/pixelinput.hlsl"

	// Where the surface is in the model's own space (the bind pose for a bent mesh) and which way it faces there:
	// stickers stick to the model, not to the world
	float3 vPositionOs : TEXCOORD8;
	float3 vNormalOs : TEXCOORD9;
};

VS
{
	#include "common/vertex.hlsl"

	// How far the stickers are lifted toward the camera: this share of their distance from it, plus a floor (inches).
	// Twice paint's (PaintLiftPerInch, PaintLiftLeast): enough to win every tie with what they lie on and the paint on it,
	// too little to show through clothes worn close over them
	static const float StickerLiftPerInch = 0.0004;
	static const float StickerLiftLeast = 0.004;

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		float3 toCamera = g_vCameraPositionWs.xyz - o.vPositionWs.xyz;
		float distance = max( length( toCamera ), 0.001 );
		o.vPositionPs = Position3WsToPs( o.vPositionWs.xyz + toCamera * ( StickerLiftPerInch + StickerLiftLeast / distance ) );
		o.vPositionOs = i.vPositionOs.xyz;
		float3 normalOs;
		float4 tangentUOs;
		VS_DecodeObjectSpaceNormalAndTangent( i, normalOs, tangentUOs );
		o.vNormalOs = normalOs;
		return FinalizeVertex( o );
	}
}

PS
{
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, SRC_ALPHA );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ONE );
	RenderState( DstBlendAlpha, INV_SRC_ALPHA );
	RenderState( BlendOpAlpha, ADD );
	#define S_TRANSLUCENT 1

	// Texels with no sticker are clipped, so they write no depth
	#define DEPTH_STATE_ALREADY_SET 1
	RenderState( DepthEnable, true );
	RenderState( DepthFunc, GREATER_EQUAL );
	RenderState( DepthWriteEnable, true );

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"
	#include "picasso/picasso_sticker.hlsl"

	// The sticker canvas runs over -Extent to Extent sticker units (room for a border round the -1 to 1 art), and the
	// field's R channel spans DistanceRange units: Features/Stickers/Core/PicassoStickerRaster
	#define StickerExtent 1.2
	#define StickerDistanceRange 0.6

	float g_flStickerCount < Attribute( "StickerCount" ); Default( 0.0 ); Range( 0.0, 8.0 ); >;
	SamplerState g_sSticker < Filter( ANISO ); AddressU( CLAMP ); AddressV( CLAMP ); >;

	Texture2D g_tStickerColour0 < Attribute( "StickerColour0" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo0 < Attribute( "StickerInfo0" ); SrgbRead( false ); >;
	float4 g_vStickerX0 < Attribute( "StickerX0" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY0 < Attribute( "StickerY0" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ0 < Attribute( "StickerZ0" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook0 < Attribute( "StickerLook0" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint0 < Attribute( "StickerTint0" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams0 < Attribute( "StickerParams0" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder0 < Attribute( "StickerBorder0" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx0 < Attribute( "StickerFx0" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour1 < Attribute( "StickerColour1" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo1 < Attribute( "StickerInfo1" ); SrgbRead( false ); >;
	float4 g_vStickerX1 < Attribute( "StickerX1" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY1 < Attribute( "StickerY1" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ1 < Attribute( "StickerZ1" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook1 < Attribute( "StickerLook1" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint1 < Attribute( "StickerTint1" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams1 < Attribute( "StickerParams1" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder1 < Attribute( "StickerBorder1" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx1 < Attribute( "StickerFx1" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour2 < Attribute( "StickerColour2" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo2 < Attribute( "StickerInfo2" ); SrgbRead( false ); >;
	float4 g_vStickerX2 < Attribute( "StickerX2" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY2 < Attribute( "StickerY2" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ2 < Attribute( "StickerZ2" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook2 < Attribute( "StickerLook2" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint2 < Attribute( "StickerTint2" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams2 < Attribute( "StickerParams2" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder2 < Attribute( "StickerBorder2" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx2 < Attribute( "StickerFx2" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour3 < Attribute( "StickerColour3" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo3 < Attribute( "StickerInfo3" ); SrgbRead( false ); >;
	float4 g_vStickerX3 < Attribute( "StickerX3" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY3 < Attribute( "StickerY3" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ3 < Attribute( "StickerZ3" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook3 < Attribute( "StickerLook3" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint3 < Attribute( "StickerTint3" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams3 < Attribute( "StickerParams3" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder3 < Attribute( "StickerBorder3" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx3 < Attribute( "StickerFx3" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour4 < Attribute( "StickerColour4" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo4 < Attribute( "StickerInfo4" ); SrgbRead( false ); >;
	float4 g_vStickerX4 < Attribute( "StickerX4" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY4 < Attribute( "StickerY4" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ4 < Attribute( "StickerZ4" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook4 < Attribute( "StickerLook4" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint4 < Attribute( "StickerTint4" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams4 < Attribute( "StickerParams4" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder4 < Attribute( "StickerBorder4" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx4 < Attribute( "StickerFx4" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour5 < Attribute( "StickerColour5" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo5 < Attribute( "StickerInfo5" ); SrgbRead( false ); >;
	float4 g_vStickerX5 < Attribute( "StickerX5" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY5 < Attribute( "StickerY5" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ5 < Attribute( "StickerZ5" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook5 < Attribute( "StickerLook5" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint5 < Attribute( "StickerTint5" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams5 < Attribute( "StickerParams5" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder5 < Attribute( "StickerBorder5" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx5 < Attribute( "StickerFx5" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour6 < Attribute( "StickerColour6" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo6 < Attribute( "StickerInfo6" ); SrgbRead( false ); >;
	float4 g_vStickerX6 < Attribute( "StickerX6" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY6 < Attribute( "StickerY6" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ6 < Attribute( "StickerZ6" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook6 < Attribute( "StickerLook6" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint6 < Attribute( "StickerTint6" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams6 < Attribute( "StickerParams6" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder6 < Attribute( "StickerBorder6" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx6 < Attribute( "StickerFx6" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	Texture2D g_tStickerColour7 < Attribute( "StickerColour7" ); SrgbRead( false ); >;
	Texture2D g_tStickerInfo7 < Attribute( "StickerInfo7" ); SrgbRead( false ); >;
	float4 g_vStickerX7 < Attribute( "StickerX7" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerY7 < Attribute( "StickerY7" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerZ7 < Attribute( "StickerZ7" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerLook7 < Attribute( "StickerLook7" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;
	float4 g_vStickerTint7 < Attribute( "StickerTint7" ); Default4( 1.0, 1.0, 1.0, 1.0 ); >;
	float4 g_vStickerParams7 < Attribute( "StickerParams7" ); Default4( 1.0, 0.5, 0.3, 0.0 ); >;
	float4 g_vStickerBorder7 < Attribute( "StickerBorder7" ); Default4( 1.0, 1.0, 1.0, 0.0 ); >;
	float4 g_vStickerFx7 < Attribute( "StickerFx7" ); Default4( 0.0, 0.0, 0.0, 0.0 ); >;

	// How much longer the way along a surface is than its straight projection, where the surface has turned so its
	// normal leans sideways by this much (the sine of the turn): the angle over its sine, 1 on a flat face
	float StickerUnrolled( float lean )
	{
		float s = min( abs( lean ), 0.999 );
		return s < 0.001 ? 1.0 : asin( s ) / s;
	}

	// A model-space direction along the surface, in world space: the screen step that moves that way in the model's
	// space, taken in the world (the derivatives are worked out once a pixel, outside any branch)
	float3 StickerWorldDirection( float3 directionOs, float3 dOsdx, float3 dOsdy, float3 dWsdx, float3 dWsdy )
	{
		float a = dot( dOsdx, dOsdx );
		float b = dot( dOsdx, dOsdy );
		float c = dot( dOsdy, dOsdy );
		float det = a * c - b * b;
		if ( abs( det ) < 1e-20 ) return 0.0;
		float px = dot( dOsdx, directionOs );
		float py = dot( dOsdy, directionOs );
		float sx = ( c * px - b * py ) / det;
		float sy = ( a * py - b * px ) / det;
		return dWsdx * sx + dWsdy * sy;
	}

	float StickerDistanceAt( Texture2D info, float2 uv, float2 gx, float2 gy )
	{
		return ( 0.5 - info.SampleGrad( g_sSticker, uv, gx, gy ).r ) * StickerDistanceRange;
	}

	// One sticker over what the stickers before it made (acc): its print and material where it is pressed on, faded
	// out where the surface turns away from it
	void StickerLayer( inout StickerSurface acc, float3 positionOs, float3 normalOs, float3 normalWs, float3 toEye,
		float3 dOsdx, float3 dOsdy, float3 dWsdx, float3 dWsdy,
		Texture2D colourTex, Texture2D infoTex, float4 rowX, float4 rowY, float4 rowZ, float4 look, float4 tint, float4 params, float4 border, float4 fx )
	{
		float3 p = float3( dot( rowX.xyz, positionOs ) + rowX.w, dot( rowY.xyz, positionOs ) + rowY.w, dot( rowZ.xyz, positionOs ) + rowZ.w );
		if ( abs( p.x ) > 0.5 || abs( p.y ) > 0.5 || abs( p.z ) > 0.5 ) return;

		// Only on faces turned towards where it is pressed from, fading as they turn away, and towards the box's ends
		float3 press = normalize( rowX.xyz );
		float pressedOn = smoothstep( 0.3, 0.6, -dot( normalOs, press ) );
		if ( pressedOn <= 0.0 ) return;
		pressedOn *= 1.0 - smoothstep( 0.38, 0.5, abs( p.x ) );

		// Unrolled over a curve, so the picture keeps its size along the surface as a real sticker wraps a barrel
		float2 lean = float2( dot( normalOs, normalize( rowY.xyz ) ), dot( normalOs, normalize( rowZ.xyz ) ) );
		float2 unroll = float2( StickerUnrolled( lean.x ), StickerUnrolled( lean.y ) );
		float2 uv = float2( 0.5 + p.y * unroll.x, 0.5 - p.z * unroll.y );
		if ( uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0 ) return;
		float2 gx = float2( dot( rowY.xyz, dOsdx ) * unroll.x, -dot( rowZ.xyz, dOsdx ) * unroll.y );
		float2 gy = float2( dot( rowY.xyz, dOsdy ) * unroll.x, -dot( rowZ.xyz, dOsdy ) * unroll.y );

		// Its print: front, and a lenticular sticker's back beside it in the same picture
	#if ( D_PICASSO_LOD == 2 )
		bool hasBack = false;
	#else
		bool hasBack = params.w > 0.5;
	#endif
		float2 frontUv = hasBack ? float2( uv.x * 0.5, uv.y ) : uv;
		float2 cgx = hasBack ? gx * float2( 0.5, 1.0 ) : gx;
		float2 cgy = hasBack ? gy * float2( 0.5, 1.0 ) : gy;
		float4 front = colourTex.SampleGrad( g_sSticker, frontUv, cgx, cgy );
		float4 back = hasBack ? colourTex.SampleGrad( g_sSticker, frontUv + float2( 0.5, 0.0 ), cgx, cgy ) : front;
		float4 info = infoTex.SampleGrad( g_sSticker, uv, gx, gy );

		// Its outline from the field: crisp at any distance; the die-cut border round it
		float d = ( 0.5 - info.r ) * StickerDistanceRange;
		float texel = ( abs( gx.x ) + abs( gx.y ) + abs( gy.x ) + abs( gy.y ) ) * 2.0 * StickerExtent;
		float fw = max( texel, 0.0005 );
		float borderWidth = look.w;
		float borderCover = borderWidth > 0.0 ? saturate( 0.5 - ( d - borderWidth ) / fw ) : 0.0;
		float artAlpha = hasBack ? max( front.a, back.a ) : front.a;
		float alpha = artAlpha + ( 1.0 - artAlpha ) * borderCover;
		if ( alpha <= 0.002 ) return;

		// The print in linear light (the canvas holds the colours as written, premultiplied), the border under it
		float3 borderColour = SrgbGammaToLinear( border.rgb );
		float3 frontPrint = SrgbGammaToLinear( front.rgb / max( front.a, 0.0001 ) );
		float3 backPrint = SrgbGammaToLinear( back.rgb / max( back.a, 0.0001 ) );
		float3 tintLinear = SrgbGammaToLinear( tint.rgb );
		float artShare = artAlpha / alpha;
		float3 print = lerp( borderColour, frontPrint, artShare ) * tintLinear;
		float3 printBack = lerp( borderColour, backPrint, artShare ) * tintLinear;
		float foil = lerp( 1.0, info.g, artShare );

		// The sticker's frame in the world: across and up along the surface, out of it
		float3 across = StickerWorldDirection( rowY.xyz, dOsdx, dOsdy, dWsdx, dWsdy );
		float3 up = StickerWorldDirection( rowZ.xyz, dOsdx, dOsdy, dWsdx, dWsdy );
		StickerFrame frame;
		frame.Out = normalWs;
		frame.Across = normalize( across - normalWs * dot( across, normalWs ) + float3( 1e-5, 0, 0 ) );
		frame.Up = normalize( up - normalWs * dot( up, normalWs ) - frame.Across * dot( up, frame.Across ) + float3( 0, 0, 1e-5 ) );
		float3 toLight = normalize( StickerKeyDirection + toEye * 0.6 );

		// What it is printed on (or, for a while, what a reaction turned it into)
		int material = (int)( ( fx.w > 0.5 ? fx.w - 1.0 : look.x ) + 0.5 );
		float strength = tint.a;
		float seed = look.z;
		StickerSurface s;
	#if ( D_PICASSO_LOD == 2 )
		s = StickerPrint( print, frame );
	#else
		if ( material == STICKER_GLOSSY ) s = StickerGlossy( print, uv, frame, seed );
		else if ( material == STICKER_HOLO ) s = StickerHolo( print, foil, uv, frame, toEye, toLight, strength, params.x, seed );
		else if ( material == STICKER_GLITTER ) s = StickerGlitter( print, foil, uv, frame, toEye, toLight, strength, params.y, seed, false );
		else if ( material == STICKER_GLITTER_HOLO ) s = StickerGlitter( print, foil, uv, frame, toEye, toLight, strength, params.y, seed, true );
		else if ( material == STICKER_FOIL ) s = StickerFoil( print, foil, uv, frame, toEye, toLight, strength, params.x, seed, float3( 0.92, 0.93, 0.95 ), 0.3, 0.5 );
		else if ( material == STICKER_GOLD ) s = StickerFoil( print, foil, uv, frame, toEye, toLight, strength, params.x, seed, float3( 1.0, 0.71, 0.29 ), 1.0, 0.45 );
		else if ( material == STICKER_LENTICULAR ) s = StickerLenticular( print, printBack, uv, frame, toEye, seed );
		else s = StickerPaper( print, uv, frame, seed );
	#endif

		// The cut edge: a thin bevel leaning outwards that catches the light
		float inside = borderWidth - d;
		float edge = StickerEdge( inside, 0.02 );
	#if ( D_PICASSO_LOD != 2 )
		float probe = 0.01;
		float dx = StickerDistanceAt( infoTex, uv + float2( probe, 0.0 ), gx, gy ) - StickerDistanceAt( infoTex, uv - float2( probe, 0.0 ), gx, gy );
		float dy = StickerDistanceAt( infoTex, uv - float2( 0.0, probe ), gx, gy ) - StickerDistanceAt( infoTex, uv + float2( 0.0, probe ), gx, gy );
		float3 outward = frame.Across * dx + frame.Up * dy;
		outward = dot( outward, outward ) > 1e-10 ? normalize( outward ) : 0.0;
		s.Normal = normalize( s.Normal + outward * edge * 0.8 );
		float fresnel = pow( 1.0 - saturate( dot( toEye, normalWs ) ), 3.0 );
		s.Emission += edge * params.z * ( 0.08 + 0.4 * fresnel ) * lerp( float3( 1, 1, 1 ), s.Albedo, s.Metalness );
	#endif

		// Reactions: a flash of its finish, its print lighting up, a light running round its border
		if ( fx.x > 0.0 )
			s.Emission += lerp( s.Albedo, float3( 1, 1, 1 ), 0.4 ) * fx.x * ( 1.5 + 2.5 * foil );
		if ( fx.y > 0.0 )
			s.Emission += print * fx.y * 2.5;
		if ( fx.z > 0.0 )
		{
			float around = atan2( p.z, p.y ) / 6.28318 + 0.5;
			float band = 1.0 - smoothstep( 0.0, max( borderWidth, 0.03 ) + 0.02, abs( inside - max( borderWidth, 0.03 ) * 0.5 ) );
			float3 runColour = borderWidth > 0.0 ? lerp( borderColour, float3( 1, 1, 1 ), 0.5 ) : float3( 1, 1, 1 );
			s.Emission += runColour * StickerBorderRun( around, frac( g_flTime * 0.9 ) ) * band * fx.z * 6.0;
		}

		// Worn: scraped through in patches, from its edges first
		alpha *= StickerWear( uv, inside, look.y, seed );
		alpha *= pressedOn;
		if ( alpha <= 0.002 ) return;

		acc.Albedo = lerp( acc.Albedo, s.Albedo, alpha );
		acc.Metalness = lerp( acc.Metalness, s.Metalness, alpha );
		acc.Roughness = lerp( acc.Roughness, s.Roughness, alpha );
		acc.Normal = normalize( lerp( acc.Normal, s.Normal, alpha ) );
		acc.Emission = lerp( acc.Emission, s.Emission, alpha );
		acc.Alpha = alpha + acc.Alpha * ( 1.0 - alpha );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 positionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		float3 toEye = normalize( g_vCameraPositionWs - positionWs );
		float3 normalOs = normalize( i.vNormalOs );
		float3 normalWs = normalize( i.vNormalWs );
		float3 dOsdx = ddx( i.vPositionOs );
		float3 dOsdy = ddy( i.vPositionOs );
		float3 dWsdx = ddx( i.vPositionWithOffsetWs.xyz );
		float3 dWsdy = ddy( i.vPositionWithOffsetWs.xyz );

		StickerSurface acc;
		acc.Albedo = 0.0;
		acc.Metalness = 0.0;
		acc.Roughness = 0.5;
		acc.Normal = normalWs;
		acc.Emission = 0.0;
		acc.Alpha = 0.0;

		if ( g_flStickerCount > 0.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour0, g_tStickerInfo0, g_vStickerX0, g_vStickerY0, g_vStickerZ0, g_vStickerLook0, g_vStickerTint0, g_vStickerParams0, g_vStickerBorder0, g_vStickerFx0 );
		if ( g_flStickerCount > 1.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour1, g_tStickerInfo1, g_vStickerX1, g_vStickerY1, g_vStickerZ1, g_vStickerLook1, g_vStickerTint1, g_vStickerParams1, g_vStickerBorder1, g_vStickerFx1 );
		if ( g_flStickerCount > 2.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour2, g_tStickerInfo2, g_vStickerX2, g_vStickerY2, g_vStickerZ2, g_vStickerLook2, g_vStickerTint2, g_vStickerParams2, g_vStickerBorder2, g_vStickerFx2 );
		if ( g_flStickerCount > 3.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour3, g_tStickerInfo3, g_vStickerX3, g_vStickerY3, g_vStickerZ3, g_vStickerLook3, g_vStickerTint3, g_vStickerParams3, g_vStickerBorder3, g_vStickerFx3 );
		if ( g_flStickerCount > 4.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour4, g_tStickerInfo4, g_vStickerX4, g_vStickerY4, g_vStickerZ4, g_vStickerLook4, g_vStickerTint4, g_vStickerParams4, g_vStickerBorder4, g_vStickerFx4 );
		if ( g_flStickerCount > 5.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour5, g_tStickerInfo5, g_vStickerX5, g_vStickerY5, g_vStickerZ5, g_vStickerLook5, g_vStickerTint5, g_vStickerParams5, g_vStickerBorder5, g_vStickerFx5 );
		if ( g_flStickerCount > 6.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour6, g_tStickerInfo6, g_vStickerX6, g_vStickerY6, g_vStickerZ6, g_vStickerLook6, g_vStickerTint6, g_vStickerParams6, g_vStickerBorder6, g_vStickerFx6 );
		if ( g_flStickerCount > 7.5 ) StickerLayer( acc, i.vPositionOs, normalOs, normalWs, toEye, dOsdx, dOsdy, dWsdx, dWsdy, g_tStickerColour7, g_tStickerInfo7, g_vStickerX7, g_vStickerY7, g_vStickerZ7, g_vStickerLook7, g_vStickerTint7, g_vStickerParams7, g_vStickerBorder7, g_vStickerFx7 );

		clip( acc.Alpha - 0.002 );
		Material m = Material::Init( i );
		m.Albedo = acc.Albedo;
		m.Metalness = acc.Metalness;
		m.Roughness = acc.Roughness;
		m.Normal = acc.Normal;
		m.Emission = acc.Emission;
		m.AmbientOcclusion = 1.0;
		m.Opacity = acc.Alpha;
		return ShadingModelStandard::Shade( i, m );
	}
}
