// Picasso fx "Flag": vertex animation textures (VAT). Each particle carries a small cloth banner whose waving was
// simulated in Houdini (Vellum cloth, 16 × 8 vertices, 64 looping frames) and baked into two textures: every
// vertex's position (fx_vat_flag_pos.png, remapped to the sim's bounds) and normal (fx_vat_flag_nrm.png), one row a
// frame. The mesh (PicassoFxFlagDrawer) is only the grid; this shader moves each vertex to where the sim had it,
// so a whole cloth sim plays for the cost of two texture reads a vertex. Lit by the scene, both sides. Each banner
// sets its own time (VatTime) so they don't wave in step. ShaderAmount is the wave's speed (PicassoFxFlagDrawer).
// Level of detail (D_PICASSO_LOD): 0 full (positions and normals blended between frames, lit, a woven stripe);
// 1 drops the frame blend (nearest frame) and the stripe; 2 also drops the scene lighting (an unlit tint shaded by
// the baked normal's facing).
HEADER
{
	Description = "Picasso fx: vertex animation texture (cloth flag)";
}

FEATURES
{
	#include "common/features.hlsl"
}

MODES
{
	Forward();
	Depth( S_MODE_DEPTH );
}

COMMON
{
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
	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/vertex.hlsl"

	CreateInputTexture2D( VatPosition, Linear, 8, "", "_vatpos", "Vat,10/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	CreateInputTexture2D( VatNormal, Linear, 8, "", "_vatnrm", "Vat,10/20", Default4( 0.5, 0.0, 0.5, 1.0 ) );
	Texture2D g_tVatPosition < Channel( RGBA, Box( VatPosition ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;
	Texture2D g_tVatNormal < Channel( RGBA, Box( VatNormal ), Linear ); OutputFormat( RGBA8888 ); SrgbRead( false ); >;

	// The sim's bounds (its units; the drawer scales the object), frames, frames a second and this banner's time
	float3 g_vVatMin < Attribute( "VatMin" ); Default3( 0.0, -0.559723, -0.295393 ); >;
	float3 g_vVatMax < Attribute( "VatMax" ); Default3( 1.98201, 0.442778, 1.0 ); >;
	float g_flVatFrames < Attribute( "VatFrames" ); Default( 64.0 ); >;
	float g_flVatFps < Attribute( "VatFps" ); Default( 24.0 ); >;
	float g_flVatTime < Attribute( "VatTime" ); Default( 0.0 ); >;

	float3 Baked( Texture2D t, float u, float flFrame )
	{
		float v = ( fmod( flFrame, g_flVatFrames ) + 0.5 ) / g_flVatFrames;
		return t.SampleLevel( g_sPointClamp, float2( u, v ), 0 ).rgb;
	}

	PixelInput MainVs( VertexInput i )
	{
		// The vertex's column in the textures is its second uv's u (its index + 0.5, over the vertex count)
		float u = i.vTexCoord2.x;
		float flFrame = frac( g_flVatTime * g_flVatFps / g_flVatFrames ) * g_flVatFrames;
		float flFirst = floor( flFrame );

		#if ( D_PICASSO_LOD == 0 )
			float flT = flFrame - flFirst;
			float3 vPosition = lerp( Baked( g_tVatPosition, u, flFirst ), Baked( g_tVatPosition, u, flFirst + 1.0 ), flT );
			float3 vNormal = lerp( Baked( g_tVatNormal, u, flFirst ), Baked( g_tVatNormal, u, flFirst + 1.0 ), flT );
		#else
			float3 vPosition = Baked( g_tVatPosition, u, flFirst );
			float3 vNormal = Baked( g_tVatNormal, u, flFirst );
		#endif

		i.vPositionOs = lerp( g_vVatMin, g_vVatMax, vPosition );
		PixelInput o = ProcessVertex( i );

		// The baked normal, through the object's turn
		float3x4 matObjectToWorld = GetTransformMatrix( i.nInstanceTransformID, i.nBoneIndex.x );
		float3 vNormalWs = normalize( mul( (float3x3)matObjectToWorld, normalize( vNormal * 2.0 - 1.0 ) ) );
		o.vNormalWs = vNormalWs;
		#if ( PS_INPUT_HAS_TANGENT_BASIS )
			float3 vAcross = abs( vNormalWs.z ) < 0.9 ? float3( 0.0, 0.0, 1.0 ) : float3( 1.0, 0.0, 0.0 );
			o.vTangentUWs = normalize( cross( vAcross, vNormalWs ) );
			o.vTangentVWs = cross( vNormalWs, o.vTangentUWs );
		#endif
		return FinalizeVertex( o );
	}
}

PS
{
	RenderState( CullMode, NONE );

	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"

	// The banner's second colour (a share of its tint) and the stripes across it
	float g_flStripeShade < Attribute( "FlagStripeShade" ); Default( 0.55 ); >;
	float g_flStripes < Attribute( "FlagStripes" ); Default( 3.0 ); >;

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float3 vPositionWs = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		float3 vView = normalize( g_vCameraPositionWs - vPositionWs );
		float3 vNormal = normalize( i.vNormalWs );
		// Both sides of the cloth face whoever looks at them
		vNormal = dot( vNormal, vView ) < 0.0 ? -vNormal : vNormal;

		float3 vTint = i.vVertexColor.rgb;
		#if ( D_PICASSO_LOD == 0 )
			float flStripe = step( 0.5, frac( i.vTextureCoords.y * g_flStripes ) );
			vTint *= lerp( 1.0, g_flStripeShade, flStripe );
		#endif

		#if ( D_PICASSO_LOD == 2 )
			float3 vColour = vTint * ( 0.45 + 0.55 * saturate( dot( vNormal, vView ) ) );
			#if ( S_MODE_DEPTH )
				return float4( 0.0, 0.0, 0.0, 1.0 );
			#endif
			return float4( vColour, 1.0 );
		#else
			Material m = Material::From( i );
			m.Albedo = vTint;
			m.Normal = vNormal;
			m.Roughness = 0.8;
			m.Metalness = 0.0;
			m.AmbientOcclusion = 1.0;
			m.Opacity = 1.0;
			return ShadingModelStandard::Shade( i, m );
		#endif
	}
}
