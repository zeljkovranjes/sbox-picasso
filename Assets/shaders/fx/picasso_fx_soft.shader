// Picasso fx "Soft": a soft puff (fx_puff.png, from the Houdini smoke puff) that fades where it meets the world and
// in front of the camera, so it never shows a hard line against a wall or the floor. ShaderAmount: how far the fade
// reaches (0 tight, 1 wide) and how much the puff's edge breaks up.
// Level of detail (D_PICASSO_LOD): 0 full; 1 drops the edge break-up noise; 2 also drops the soft fade against
// the world (a plain sprite, only the near-camera fade kept).
HEADER
{
	Description = "Picasso fx: soft particles (depth-faded puff)";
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

	CreateInputTexture2D( Puff, Linear, 8, "", "_puff", "Fx,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Fx,10/20", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	Texture2D g_tPuff < Channel( RGBA, Box( Puff ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 vUv = i.vTextureCoords.xy;
		float flAlpha = g_tPuff.Sample( g_sFxClamp, vUv ).a;

		#if ( D_PICASSO_LOD == 0 )
			// The edge breaks up with slowly drifting noise, each particle its own
			float flSeed = i.vLife.y * 17.0;
			float flNoise = g_tNoise.Sample( g_sFxWrap, vUv * 0.7 + float2( flSeed, g_flTime * 0.03 + flSeed ) ).r;
			flAlpha = saturate( flAlpha - ( 1.0 - flAlpha ) * ( flNoise - 0.35 ) * g_flFxAmount * 1.2 );
		#endif

		flAlpha *= i.vVertexColor.a * FxNearFade( i );
		#if ( D_PICASSO_LOD < 2 )
			flAlpha *= FxDepthFade( i );
		#endif
		clip( flAlpha - 0.002 );

		return FxOutput( i, i.vVertexColor.rgb, flAlpha );
	}
}
