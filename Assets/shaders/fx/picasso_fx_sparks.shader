// Picasso fx "Sparks": each particle is a streak stretched along its motion across the screen (longer the faster it
// flies), its head round and white hot, cooling along the Houdini spark ramp (fx_spark_ramp.png: deep red to white)
// as it ages, drawn with the streak shape fx_streak.png. Adds light. ShaderAmount: how long the streaks stretch
// (0 short darts, 1 long trails of light).
// Level of detail (D_PICASSO_LOD): 0 full (heat ramp, hot head, soft fade against the world); 1 drops the soft fade;
// 2 also drops the heat ramp and the hot head (the streak in its tint).
HEADER
{
	Description = "Picasso fx: spark streaks (velocity-stretched, cooling ramp)";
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

	float g_flFxAmountVs < Attribute( "FxAmount" ); Default( 0.5 ); >;
	// Seconds of flight the longest streak shows behind its head (ShaderAmount 1), and its thickness (share of size)
	float g_flStretchSeconds < Attribute( "StretchSeconds" ); Default( 0.12 ); >;
	float g_flStreakWidth < Attribute( "StreakWidth" ); Default( 0.35 ); >;

	PixelInput MainVs( VertexInput v )
	{
		return FxStreak( v, g_flStretchSeconds * ( 0.15 + 0.85 * g_flFxAmountVs ), g_flStreakWidth );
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

	CreateInputTexture2D( Streak, Linear, 8, "", "_streak", "Fx,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( Ramp, Srgb, 8, "", "_ramp", "Fx,10/20", Default4( 1.0, 0.7, 0.3, 1.0 ) );
	Texture2D g_tStreak < Channel( RGBA, Box( Streak ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tRamp < Channel( RGBA, Box( Ramp ), Srgb ); OutputFormat( RGBA8888 ); SrgbRead( true ); >;

	// How much brighter than its tint a streak glows, and how much of its colour the heat ramp gives (the rest is tint)
	float g_flGlow < Attribute( "SparkGlow" ); Default( 2.5 ); >;
	float g_flRampShare < Attribute( "RampShare" ); Default( 0.6 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float4 vStreak = g_tStreak.Sample( g_sFxClamp, i.vTextureCoords.xy );
		float flAlpha = vStreak.a * i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD == 0 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		float3 vColour = i.vVertexColor.rgb * vStreak.r * g_flGlow;
		#if ( D_PICASSO_LOD < 2 )
			// Hot young sparks are white at the head; they cool to the ramp's dark red as they age
			float flHeat = saturate( ( 1.0 - i.vLife.x ) * ( 0.55 + 0.45 * i.vTextureCoords.x ) );
			float3 vRamp = g_tRamp.Sample( g_sFxClamp, float2( flHeat, 0.5 ) ).rgb;
			vColour = lerp( vColour, vRamp * vStreak.r * g_flGlow * 1.4, g_flRampShare );
		#endif

		return FxOutput( i, vColour, flAlpha );
	}
}
