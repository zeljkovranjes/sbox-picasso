// Picasso fx "Blaze" (high quality fire, the upgrade of Fire): a procedural flame on each particle: a teardrop body
// swayed and torn into tongues by two octaves of Houdini noise (fx_noise.png) rising at different speeds, coloured by
// its heat from dark red through orange and yellow to a white-hot core brighter than white, so the core blooms. A
// white or fire-coloured (red to yellow) tint burns like real fire; any other tint burns in that colour with a
// white-hot heart. Adds light; flames
// rise whatever roll their sprite was given. ShaderAmount: how wild the flame is (0 a calm candle, 1 a roaring fire).
// Original Picasso code (Assets/shaders/LICENSES.md).
// Level of detail (D_PICASSO_LOD): 0 full (two noise octaves, soft fade against the world); 1 one octave, no soft
// fade; 2 no noise (the body flickers as a whole).
HEADER
{
	Description = "Picasso fx: procedural HDR fire (heat-coloured flame)";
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
	// Flames rise: the sprite's roll is not applied
	#define FX_UPRIGHT 1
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

	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// How fast the noise rises (repeats a second), and the flame's heat overall (1 as authored)
	float g_flBlazeRise < Attribute( "BlazeRise" ); Default( 1.2 ); >;
	float g_flBlazeHeat < Attribute( "BlazeHeat" ); Default( 1.0 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vCorner = i.vTextureCoords.zw;
		float flAge = saturate( i.vLife.x );
		float flSeed = i.vLife.y;
		// 0 at the flame's foot, 1 at its tip
		float flUp = saturate( vCorner.y * 0.5 + 0.5 );
		float flRise = g_flTime * g_flBlazeRise;
		float flWild = lerp( 0.35, 1.0, g_flFxAmount );

		#if ( D_PICASSO_LOD == 2 )
			float n1 = 0.5 + 0.25 * sin( g_flTime * 11.0 + flSeed * 40.0 );
			float n2 = 0.5;
		#else
			float2 vNoiseUv = float2( vCorner.x * 0.45 + flSeed * 5.1, flUp * 0.6 - flRise * 0.35 + flSeed * 2.3 );
			float n1 = g_tNoise.Sample( g_sFxWrap, vNoiseUv ).r;
			#if ( D_PICASSO_LOD == 0 )
				float n2 = g_tNoise.Sample( g_sFxWrap, vNoiseUv * 2.3 + float2( 0.37, -flRise * 0.4 ) ).g;
			#else
				float n2 = 0.5;
			#endif
		#endif

		// Swayed sideways, more towards the tip
		float x = vCorner.x + ( ( n1 - 0.5 ) * 0.9 + ( n2 - 0.5 ) * 0.45 ) * flUp * flWild;
		// A teardrop: a round foot, widest a quarter up, a point at the tip
		float flWidth = sqrt( saturate( flUp * 4.0 ) ) * pow( 1.0 - flUp, 0.8 ) * 0.85 + 0.02;
		float flBody = 1.0 - saturate( abs( x ) / flWidth );
		// Hottest low in the middle; the noise tears tongues out of the upper part
		float flHeat = flBody * ( 1.15 - flUp * 0.7 ) - ( n1 * 0.5 + n2 * 0.3 ) * flUp * 0.9 * flWild;
		// It lights up fast and cools over its life
		float flLife = saturate( flAge * 8.0 ) * ( 1.0 - flAge * flAge );
		flHeat = saturate( flHeat * g_flBlazeHeat * ( 1.0 - flAge * 0.45 ) );

		float3 vTint = i.vVertexColor.rgb;
		float3 vNatural = FxGlowOfHeat( flHeat );
		float3 vTinted = vTint * flHeat * 3.0 * ( 0.5 + 2.5 * flHeat * flHeat ) + smoothstep( 0.75, 1.0, flHeat ) * 2.0;
		// Fire-coloured tints (red through orange to yellow) burn as real fire; other hues burn in their own colour
		float flFiery = saturate( ( vTint.r - vTint.b ) * 1.5 ) * step( vTint.g, vTint.r );
		float3 vColour = lerp( vNatural, vTinted, FxChroma( vTint ) * ( 1.0 - flFiery ) );

		float flAlpha = saturate( flHeat * 2.5 ) * flLife * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD == 0 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );
		return FxOutput( i, vColour, flAlpha );
	}
}
