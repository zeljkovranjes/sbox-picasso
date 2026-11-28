// Picasso fx "Heat": invisible puffs that bend the picture behind them like rising hot air: the screen behind each
// particle is read back shifted by a Houdini heat-haze normal map (fx_heat_normal.png) scrolling upwards, strongest
// in the middle of the puff and fading with its age. Its cost is bounded by the screen area the puffs cover; the
// tint's alpha scales the bend. ShaderAmount: how strongly it bends (0 a shimmer, 1 a strong warp).
// Level of detail (D_PICASSO_LOD): 0 full (two haze layers, a slight colour split at the bend); 1 drops the second
// layer and the colour split; 2 drops the distortion (draws nothing).
HEADER
{
	Description = "Picasso fx: heat distortion (screen refraction)";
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

	BoolAttribute( bWantsFBCopyTexture, true );
	Texture2D g_tFrameBufferCopyTexture < Attribute( "FrameBufferCopyTexture" ); SrgbRead( false ); >;
	// The part of the copy this viewport filled (the copy can be bigger than the viewport: the menu's studio, the editor)
	float4 g_vFrameBufferCopyRectangle < Attribute( "FrameBufferCopyRectangle" ); Default4( 0.0, 0.0, 1.0, 1.0 ); >;

	CreateInputTexture2D( HeatNormal, Linear, 8, "", "_heat", "Fx,10/10", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	CreateInputTexture2D( Puff, Linear, 8, "", "_puff", "Fx,10/20", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	Texture2D g_tHeatNormal < Channel( RGBA, Box( HeatNormal ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tPuff < Channel( RGBA, Box( Puff ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	// The largest bend in screen pixels (at 1080p, ShaderAmount 1), and how fast the haze rises (repeats a second)
	float g_flBendPixels < Attribute( "HeatBend" ); Default( 18.0 ); >;
	float g_flRise < Attribute( "HeatRise" ); Default( 0.6 ); >;

	// The picture behind a screen pixel, as the engine's own sprite refraction reads it: the viewport's uv (its offset
	// taken off, held half a texel inside it) scaled into the copy
	float3 Behind( float2 vPixel )
	{
		float2 vHalf = g_vInvViewportSize * 0.5;
		float2 vUv = clamp( CalculateViewportUv( vPixel ), vHalf, 1.0 - vHalf );
		return g_tFrameBufferCopyTexture.SampleLevel( g_sFxClamp, vUv * g_vFrameBufferCopyRectangle.zw, 0 ).rgb;
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		#if ( D_PICASSO_LOD == 2 )
			clip( -1.0 );
			return float4( 0.0, 0.0, 0.0, 0.0 );
		#else
			float2 vUv = i.vTextureCoords.xy;
			float flShape = g_tPuff.Sample( g_sFxClamp, vUv ).a;
			float flLife = sin( saturate( i.vLife.x ) * 3.14159 );
			float flMask = flShape * flLife * i.vVertexColor.a * FxNearFade( i );
			clip( flMask - 0.002 );

			float2 vSeed = i.vLife.y * float2( 3.7, 1.9 );
			float2 vBend = g_tHeatNormal.Sample( g_sFxWrap, vUv * 0.8 + vSeed + float2( 0.0, g_flTime * g_flRise ) ).rg * 2.0 - 1.0;
			#if ( D_PICASSO_LOD == 0 )
				vBend += ( g_tHeatNormal.Sample( g_sFxWrap, vUv * 1.7 - vSeed + float2( 0.0, g_flTime * g_flRise * 1.7 ) ).rg * 2.0 - 1.0 ) * 0.5;
			#endif

			// Pixels at 1080p, scaled to this viewport's height
			float flPixels = g_flBendPixels * ( 0.2 + 0.8 * g_flFxAmount ) * flMask * ( g_vViewportSize.y / 1080.0 );
			float2 vPixel = i.vPositionSs.xy + vBend * flPixels;

			#if ( D_PICASSO_LOD == 0 )
				float2 vSplit = vBend * flPixels * 0.08;
				float3 vBehind = float3( Behind( vPixel + vSplit ).r, Behind( vPixel ).g, Behind( vPixel - vSplit ).b );
			#else
				float3 vBehind = Behind( vPixel );
			#endif

			// Covers only where it bends, and is fogged already (it is the picture)
			float flCover = saturate( flMask * 4.0 );
			return float4( vBehind * flCover, flCover );
		#endif
	}
}
