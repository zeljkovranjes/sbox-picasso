// Picasso fx "Overlay": a second pass over the wearer's own body (and their cosmetics), drawn by a bone-merged copy
// (PicassoFxBodyOverlay) a little outside the body, adding light on top of the normal look; never replaces paint or
// skin. One look a material (FxLook, set once): 0 Rim (fresnel glow at the edges), 1 Hologram (rim plus scan lines and
// a flicker), 2 Dissolve (noise patches burning away with glowing edges), 3 Glitter (sparkles that flash as you
// turn), 4 Frozen (icy rim and frost veins), 5 Fire (flames licking upward from the noise). FxAmount 0..1 is how
// strongly it shows, FxGlow (0..4) how bright, FxInflate (0..0.5 in) how far outside the body it sits.
// Level of detail (D_PICASSO_LOD): 0 full; 1 drops the second noise octave and the scan lines' flicker; 2 is the rim
// alone in the look's colour.
HEADER
{
	Description = "Picasso fx: body overlay (rim, hologram, dissolve, glitter, frozen, fire)";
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
};

VS
{
	#include "common/vertex.hlsl"

	float g_flInflate < Attribute( "FxInflate" ); Default( 0.15 ); >;

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		o.vPositionWs += normalize( o.vNormalWs ) * clamp( g_flInflate, 0.0, 0.5 );
		o.vPositionPs = Position3WsToPs( o.vPositionWs );
		return FinalizeVertex( o );
	}
}

PS
{
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, ONE );
	RenderState( DstBlend, ONE );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ZERO );
	RenderState( DstBlendAlpha, ONE );
	RenderState( BlendOpAlpha, ADD );
	RenderState( DepthWriteEnable, false );
	#define S_TRANSLUCENT 1

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	SamplerState g_sNoise < Filter( BILINEAR ); AddressU( WRAP ); AddressV( WRAP ); >;

	float3 g_vFxColour < Attribute( "FxColour" ); Default3( 0.4, 0.9, 1.0 ); >;
	float g_flFxAmount < Attribute( "FxAmount" ); Default( 1.0 ); >;
	float g_flFxGlow < Attribute( "FxGlow" ); Default( 1.5 ); >;
	int g_nFxLook < Attribute( "FxLook" ); Default( 0 ); >;

	float NoiseAt( float3 p, float scale )
	{
		// Triplanar-ish: two planes of the noise mixed, enough for a moving pattern over a body
		float a = g_tNoise.Sample( g_sNoise, p.xy * scale ).r;
		float b = g_tNoise.Sample( g_sNoise, p.yz * scale + 0.37 ).r;
		return lerp( a, b, 0.5 );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 world = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		float3 n = normalize( i.vNormalWs );
		float3 toEye = CalculatePositionToCameraDirWs( world );
		float facing = saturate( dot( n, toEye ) );
		float rim = pow( 1.0 - facing, 2.5 );
		float amount = saturate( g_flFxAmount );
		float glow = clamp( g_flFxGlow, 0.0, 4.0 );
		float3 colour = saturate( g_vFxColour );
		float t = g_flTime;
		float shown = rim;

	#if ( D_PICASSO_LOD < 2 )
		float3 p = world / 64.0;
		if ( g_nFxLook == 1 )
		{
			// Hologram: rim, scan lines climbing the body, a faint flicker
			float lines = 0.5 + 0.5 * sin( world.z * 1.6 - t * 6.0 );
			#if ( D_PICASSO_LOD == 0 )
				float flicker = 0.85 + 0.15 * sin( t * 3.0 + world.z * 0.05 );
			#else
				float flicker = 1.0;
			#endif
			shown = ( rim * 0.8 + lines * 0.35 ) * flicker;
		}
		else if ( g_nFxLook == 2 )
		{
			// Dissolve: patches burn away as the amount grows, their edges glowing
			float cut = NoiseAt( p, 1.0 );
			float edge = 1.0 - saturate( abs( cut - amount ) * 12.0 );
			clip( cut - ( 1.0 - amount ) * 0.999 - 0.0005 );
			shown = edge * 1.5 + rim * 0.3;
			amount = 1.0;
		}
		else if ( g_nFxLook == 3 )
		{
			// Glitter: fine sparkles that flash with the view
			float grain = NoiseAt( p * 6.0 + n * 0.5 + toEye * 0.3, 3.0 );
			shown = pow( saturate( grain * 1.6 - 0.6 ), 6.0 ) * 6.0 + rim * 0.25;
		}
		else if ( g_nFxLook == 4 )
		{
			// Frozen: an icy rim and frost veins over the body
			float frost = NoiseAt( p * 2.0, 2.0 );
			#if ( D_PICASSO_LOD == 0 )
				frost = lerp( frost, NoiseAt( p * 5.0, 4.0 ), 0.4 );
			#endif
			float veins = 1.0 - saturate( abs( frost - 0.5 ) * 10.0 );
			shown = rim * 0.9 + veins * 0.6 + 0.12;
			colour = lerp( colour, float3( 0.85, 0.95, 1.0 ), 0.3 );
		}
		else if ( g_nFxLook == 5 )
		{
			// Fire: noise rising up the body, brightest low and at the edges
			float rise = NoiseAt( float3( p.x, p.y, p.z - t * 0.6 ), 1.5 );
			#if ( D_PICASSO_LOD == 0 )
				rise = lerp( rise, NoiseAt( float3( p.x, p.y, p.z - t * 1.1 ) * 2.0, 3.0 ), 0.35 );
			#endif
			float flames = saturate( rise * 1.8 - 0.55 );
			shown = flames * ( 0.6 + rim ) + rim * 0.4;
			colour = lerp( colour, float3( 1.0, 0.9, 0.5 ), flames * flames * 0.5 );
		}
	#endif

		float3 light = colour * shown * glow * amount;
		return float4( light, 0.0 );
	}
}
