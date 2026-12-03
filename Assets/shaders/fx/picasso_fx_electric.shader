// Picasso fx "Electric" (high quality lightning): each particle crackles with arcs of electricity: thin white-hot
// filaments wandering along two octaves of Houdini noise (fx_noise.png) across the sprite, pinned at its middle line's
// ends, wrapped in a glow of the tint, jumping to a new path many times a second. Brighter than white, so they bloom.
// Adds light. ShaderAmount: how often the arcs jump (0 lazy, 1 frantic) and how far they wander.
// Original Picasso code (Assets/shaders/LICENSES.md).
// Level of detail (D_PICASSO_LOD): 0 full (three arcs, two noise octaves); 1 two arcs, one octave; 2 one arc.
HEADER
{
	Description = "Picasso fx: HDR electric arcs";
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
	// The PS blend states stand: without this, S_TRANSLUCENT makes common/pixel.hlsl blend SRC_ALPHA over them, and the
	// premultiplied output (alpha 0 where it adds light) draws nothing
	#define BLEND_MODE_ALREADY_SET 1
	#include "common/shared.hlsl"
}

struct VertexInput
{
	#include "fx/picasso_fx_input.hlsl"
};

struct PixelInput
{
	#include "fx/picasso_fx_pixelinput.hlsl"
};

VS
{
	#include "fx/picasso_fx_vs.hlsl"

	PixelInput MainVs( VertexInput v )
	{
		return FxBillboard( v );
	}
}

PS
{
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, ONE );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ONE );
	RenderState( DstBlendAlpha, INV_SRC_ALPHA );
	RenderState( DepthWriteEnable, false );
	RenderState( CullMode, NONE );
	#define S_TRANSLUCENT 1

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"
	#include "fx/picasso_fx_ps.hlsl"
	#include "fx/picasso_fx_colour.hlsl"

	#if ( D_PICASSO_LOD == 0 )
		#define FX_ARCS 3
	#elif ( D_PICASSO_LOD == 1 )
		#define FX_ARCS 2
	#else
		#define FX_ARCS 1
	#endif

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// A filament's half width and its glow's, as shares of the sprite's half size
	float g_flArcWidth < Attribute( "ArcWidth" ); Default( 0.012 ); >;
	float g_flArcGlow < Attribute( "ArcGlow" ); Default( 0.09 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vCorner = i.vTextureCoords.zw;
		float flAge = saturate( i.vLife.x );
		float flSeed = i.vLife.y;
		// A new path this many times a second (each particle out of step with the others)
		float flTick = floor( g_flTime * lerp( 8.0, 24.0, g_flFxAmount ) + flSeed * 17.0 );
		float flWander = lerp( 0.6, 1.1, g_flFxAmount );

		float flLine = 0.0;
		float flGlow = 0.0;
		[unroll]
		for ( int k = 0; k < FX_ARCS; k++ )
		{
			// The arc's own direction across the sprite, turned a little each jump
			float flTurn = ( flSeed + k * 0.37 + FxHash( float2( flTick, k ) ) * 0.5 ) * 6.2831853;
			float s, c;
			sincos( flTurn, s, c );
			float2 p = float2( dot( vCorner, float2( c, s ) ), dot( vCorner, float2( -s, c ) ) );
			float flJump = FxHash( float2( k, flTick ) ) * 7.0;
			float n = g_tNoise.SampleLevel( g_sFxWrap, float2( p.x * 0.35 + flJump, k * 0.31 + flTick * 0.123 ), 0 ).r;
			float flPath = ( n - 0.5 ) * 1.2;
			#if ( D_PICASSO_LOD == 0 )
				float nFine = g_tNoise.SampleLevel( g_sFxWrap, float2( p.x * 1.4 + flJump, k * 0.71 + flTick * 0.071 ), 0 ).r;
				flPath += ( nFine - 0.5 ) * 0.25;
			#endif
			// Pinned at both ends, thinning towards them
			float flEnds = saturate( 1.0 - p.x * p.x );
			float d = abs( p.y - flPath * flWander * flEnds );
			flLine += exp( -d / g_flArcWidth ) * flEnds;
			flGlow += exp( -d / g_flArcGlow ) * flEnds;
		}

		float3 vTint = FxVivid( i.vVertexColor.rgb, 0.3 );
		float3 vColour = vTint * ( flGlow * 0.9 + flLine * 1.5 ) + flLine * 2.0;

		float flLife = saturate( flAge * 12.0 ) * ( 1.0 - smoothstep( 0.75, 1.0, flAge ) );
		float flAlpha = saturate( flGlow * 0.8 + flLine ) * flLife * i.vVertexColor.a * FxNearFade( i );
		clip( flAlpha - 0.002 );
		return FxOutput( i, vColour, flAlpha );
	}
}
