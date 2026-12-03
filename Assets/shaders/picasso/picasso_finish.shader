// Picasso finish: the material editor's finishes on weapon skins and props (materials/picasso_finish.vmat; set up by
// PicassoFinishMaterial). An opaque lit surface in the finish's colour, metalness, roughness and glow, plus:
// - iridescence: a thin film's interference colours, which shift with the viewing angle (soap film, oil slick, beetle
//   shell); Film picks the film's thickness;
// - holographic: a rainbow diffraction foil whose bands slide as the surface turns, with fine sparkles;
// - a layer laid over the colour in its own colour, as paint, as glow or as polished metal inlay. Textured layers read
//   Picasso's own Houdini textures (fx_noise: R fractal, whose mid-crossings are the veins, G cellular; fx_ribbon
//   strands; the 8 × 8 fire and smoke flipbooks); the rest are drawn here. Layer numbers (g_flFinishLayer): 0 none,
//   1 Noise, 2 Cells, 3 Veins, 4 Strands, 5 Fire, 6 Smoke, 7 Carbon, 8 Brushed, 9 Hex, 10 Stripes, 11 Dots, 12 Scales
//   (PicassoFinishLayers);
// - a motion, all on the GPU from the engine's clock: 1 Scroll (the layer slides along Direction), 2 Pulse (the layer
//   and glow breathe), 3 Flipbook (Fire plays its 64 frames, Smoke frames 8 to 28 there and back), 4 Cycle (the
//   colours turn round the hue wheel).
// It keeps the weapon skins' material values (g_tColor with g_vTexCoordScale and g_vTexCoordScrollSpeed for patterns,
// g_tNormal, g_vColorTint, g_flMetalness, g_vSelfIllumTint), so patterns and skin motions work on it as on the
// engine's materials. Original Picasso code; the thin-film colours follow the textbook two-beam interference formula,
// the hue turn Rodrigues' rotation; FinishHash is David Hoskins' "Hash without Sine" (MIT). See Assets/shaders/LICENSES.md.
// Level of detail (D_PICASSO_LOD): 0 full; 1 drops the holographic sparkles and the second octave of the brushed and
// noise layers; 2 drops iridescence, holographic and the layer's motion (a still layer).
HEADER
{
	Description = "Picasso finish: metal, roughness, iridescence, holographic foil and animated layers";
}

FEATURES
{
	#include "common/features.hlsl"
}

MODES
{
	Forward();
	Depth( S_MODE_DEPTH );
	ToolsShadingComplexity( "tools_shading_complexity.shader" );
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
	#include "common/vertex.hlsl"

	PixelInput MainVs( VertexInput i )
	{
		PixelInput o = ProcessVertex( i );
		return FinalizeVertex( o );
	}
}

PS
{
	// 0 full, 1 reduced, 2 lowest (0 when unset)
	DynamicCombo( D_PICASSO_LOD, 0..2, Sys( ALL ) );

	#include "common/pixel.hlsl"

	// ---- The skins' own values (the names the engine's materials use)
	CreateInputTexture2D( TextureColor, Srgb, 8, "", "_color", "Finish,10/10", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( TextureNormal, Linear, 8, "NormalizeNormals", "_normal", "Finish,10/20", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	Texture2D g_tColor < Channel( RGBA, Box( TextureColor ), Srgb ); OutputFormat( BC7 ); SrgbRead( true ); >;
	Texture2D g_tNormal < Channel( RGBA, Box( TextureNormal ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	float2 g_vTexCoordScale < Default2( 1.0, 1.0 ); UiGroup( "Finish,20/10" ); >;
	float2 g_vTexCoordScrollSpeed < Default2( 0.0, 0.0 ); UiGroup( "Finish,20/20" ); >;
	float3 g_vColorTint < UiType( Color ); Default3( 1.0, 1.0, 1.0 ); UiGroup( "Finish,20/30" ); >;
	float g_flMetalness < Default( 0.0 ); Range( 0.0, 1.0 ); UiGroup( "Finish,20/40" ); >;
	float3 g_vSelfIllumTint < UiType( Color ); Default3( 0.0, 0.0, 0.0 ); UiGroup( "Finish,20/50" ); >;

	// ---- The finish's own values (PicassoFinishMaterial sets them with Material.Set by these names)
	float g_flFinishRoughness < Default( 0.35 ); UiGroup( "Effects,30/10" ); >;
	float g_flIridescence < Default( 0.0 ); UiGroup( "Effects,30/20" ); >;
	float g_flFilm < Default( 0.5 ); UiGroup( "Effects,30/30" ); >;
	float g_flHolographic < Default( 0.0 ); UiGroup( "Effects,30/40" ); >;
	float g_flFinishLayer < Default( 0.0 ); UiGroup( "Effects,30/50" ); >;
	float3 g_vLayerColour < UiType( Color ); Default3( 1.0, 1.0, 1.0 ); UiGroup( "Effects,30/60" ); >;
	float g_flLayerAmount < Default( 1.0 ); UiGroup( "Effects,30/70" ); >;
	float g_flLayerScale < Default( 2.0 ); UiGroup( "Effects,30/80" ); >;
	float g_flLayerMode < Default( 0.0 ); UiGroup( "Effects,30/90" ); >;
	float g_flMotion < Default( 0.0 ); UiGroup( "Effects,30/100" ); >;
	float g_flSpeed < Default( 1.0 ); UiGroup( "Effects,30/110" ); >;
	float g_flDirection < Default( 0.0 ); UiGroup( "Effects,30/120" ); >;

	// ---- The layer textures (bound in materials/picasso_finish.vmat)
	CreateInputTexture2D( Noise, Linear, 8, "", "_noise", "Layers,30/10", Default4( 0.5, 0.5, 0.5, 1.0 ) );
	CreateInputTexture2D( Strands, Linear, 8, "", "_ribbon", "Layers,30/20", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	CreateInputTexture2D( FireSheet, Linear, 8, "", "_fire", "Layers,30/30", Default4( 1.0, 0.5, 0.1, 1.0 ) );
	CreateInputTexture2D( SmokeSheet, Linear, 8, "", "_smoke", "Layers,30/40", Default4( 0.5, 0.5, 1.0, 1.0 ) );
	Texture2D g_tLayerNoise < Channel( RGBA, Box( Noise ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tLayerStrands < Channel( RGBA, Box( Strands ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tLayerFire < Channel( RGBA, Box( FireSheet ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;
	Texture2D g_tLayerSmoke < Channel( RGBA, Box( SmokeSheet ), Linear ); OutputFormat( BC7 ); SrgbRead( false ); >;

	SamplerState g_sFinish < Filter( ANISO ); AddressU( WRAP ); AddressV( WRAP ); >;
	SamplerState g_sFinishClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;

	float FinishLuma( float3 c )
	{
		return dot( c, float3( 0.2126, 0.7152, 0.0722 ) );
	}

	// Turns a colour round the grey axis by flTurns (1 = all the way round)
	float3 FinishHueTurn( float3 c, float flTurns )
	{
		float s, k;
		sincos( flTurns * 6.2831853, s, k );
		float3 vAxis = float3( 0.57735, 0.57735, 0.57735 );
		return max( c * k + cross( vAxis, c ) * s + vAxis * dot( vAxis, c ) * ( 1.0 - k ), 0.0 );
	}

	// A bright rainbow, t 0..1 round the hue wheel
	float3 FinishRainbow( float t )
	{
		return saturate( abs( frac( t + float3( 0.0, 0.6667, 0.3333 ) ) * 6.0 - 3.0 ) - 1.0 );
	}

	// Thin-film interference: a film of index 1.33, flThickness nanometres thick, seen at cosine flCosView; two-beam
	// reflection, one cosine per wavelength (red 650, green 532, blue 450 nm)
	float3 FinishFilmColour( float flCosView, float flThickness )
	{
		float flCosFilm = sqrt( saturate( 1.0 - ( 1.0 - flCosView * flCosView ) / ( 1.33 * 1.33 ) ) );
		float flPath = 2.0 * 1.33 * flThickness * flCosFilm;
		float3 vWave = float3( 650.0, 532.0, 450.0 );
		return 0.5 + 0.5 * cos( 6.2831853 * flPath / vWave );
	}

	float FinishHash( float2 p )
	{
		float3 p3 = frac( float3( p.xyx ) * 0.1031 );
		p3 += dot( p3, p3.yzx + 33.33 );
		return frac( ( p3.x + p3.y ) * p3.z );
	}

	// uv of frame n of an 8 × 8 sheet, tiled inside vCrop (the part of a frame the picture fills: x, y, width,
	// height, 0..1 of the frame), kept half a texel in
	float2 FinishSheetUv( float2 vUv, float flFrame, float4 vCrop )
	{
		float n = fmod( floor( flFrame ), 64.0 );
		float2 vCell = float2( fmod( n, 8.0 ), floor( n / 8.0 ) );
		float2 vIn = vCrop.xy + frac( vUv ) * vCrop.zw;
		return ( vCell + clamp( vIn, 0.004, 0.996 ) ) / 8.0;
	}

	// The layer at uv: rgb its colour (the layer colour, or the texture's own for Fire), a its coverage 0..1
	float4 FinishLayer( float2 vUv, float flLayer, float flTime )
	{
		float flFrame = flTime * 16.0;
		float3 vColour = g_vLayerColour;
		float flMask = 0.0;

		if ( flLayer < 1.5 )
		{
			float4 n = g_tLayerNoise.Sample( g_sFinish, vUv );
			#if ( D_PICASSO_LOD == 0 )
				n.r = n.r * 0.7 + g_tLayerNoise.Sample( g_sFinish, vUv * 2.7 + 0.31 ).r * 0.3;
			#endif
			flMask = smoothstep( 0.35, 0.65, n.r );
		}
		else if ( flLayer < 2.5 )
		{
			// Cells: the thin dark seams between the cellular channel's cells (QA 2026-12-03: a wider band filled the
			// cells instead)
			flMask = 1.0 - smoothstep( 0.08, 0.2, g_tLayerNoise.Sample( g_sFinish, vUv ).g );
		}
		else if ( flLayer < 3.5 )
		{
			// Veins: where the fractal channel crosses its middle, a thin ridge (marble), with a finer second set
			float r = g_tLayerNoise.Sample( g_sFinish, vUv * 0.5 ).r;
			flMask = smoothstep( 0.9, 0.98, 1.0 - abs( r - 0.5 ) * 2.0 );
			#if ( D_PICASSO_LOD == 0 )
				float r2 = g_tLayerNoise.Sample( g_sFinish, vUv * 1.3 + 0.41 ).r;
				flMask = max( flMask, 0.6 * smoothstep( 0.93, 0.99, 1.0 - abs( r2 - 0.5 ) * 2.0 ) );
			#endif
		}
		else if ( flLayer < 4.5 )
		{
			flMask = g_tLayerStrands.Sample( g_sFinish, vUv ).a;
		}
		else if ( flLayer < 5.5 )
		{
			// The flame fills about the middle third across and the lower four fifths of each frame
			float4 f = g_tLayerFire.Sample( g_sFinishClamp, FinishSheetUv( vUv, flFrame, float4( 0.32, 0.21, 0.34, 0.78 ) ) );
			flMask = saturate( f.a * 1.4 );
			vColour = f.rgb * g_vLayerColour * 1.6;
		}
		else if ( flLayer < 6.5 )
		{
			// The puff is small and fades out late in the sheet: frames 8 to 28 played there and back, the middle of
			// each frame, its density lifted
			float flLoop = fmod( flFrame, 40.0 );
			float flSmokeFrame = 8.0 + ( flLoop < 20.0 ? flLoop : 40.0 - flLoop );
			float flSmoke = g_tLayerSmoke.Sample( g_sFinishClamp, FinishSheetUv( vUv, flSmokeFrame, float4( 0.24, 0.22, 0.54, 0.56 ) ) ).a;
			// Faded towards each tile's edges, so the cut through the puff never shows as a line
			float2 vTile = frac( vUv );
			float2 vWindow = smoothstep( 0.0, 0.2, vTile ) * smoothstep( 1.0, 0.8, vTile );
			flMask = saturate( flSmoke * 2.2 * vWindow.x * vWindow.y );
		}
		else if ( flLayer < 7.5 )
		{
			// Carbon fibre: a 2 × 2 twill of bundles, each shaded along its length
			float2 c = vUv * 8.0;
			float2 vCell = floor( c );
			float2 f = frac( c );
			float flWeave = fmod( vCell.x + vCell.y, 2.0 );
			float flAlong = flWeave < 0.5 ? f.x : f.y;
			float flAcross = flWeave < 0.5 ? f.y : f.x;
			flMask = ( 0.35 + 0.65 * sin( flAlong * 3.14159 ) ) * ( 0.7 + 0.3 * smoothstep( 0.0, 0.25, flAcross ) * smoothstep( 1.0, 0.75, flAcross ) );
		}
		else if ( flLayer < 8.5 )
		{
			// Brushed: noise stretched along u
			float n = g_tLayerNoise.Sample( g_sFinish, float2( vUv.x * 0.05, vUv.y * 4.0 ) ).r;
			#if ( D_PICASSO_LOD == 0 )
				n = n * 0.6 + g_tLayerNoise.Sample( g_sFinish, float2( vUv.x * 0.11, vUv.y * 11.0 ) ).r * 0.4;
			#endif
			flMask = saturate( ( n - 0.3 ) * 2.0 );
		}
		else if ( flLayer < 9.5 )
		{
			// Hex: distance to the edge of a honeycomb cell
			float2 p = vUv * 6.0;
			float2 r = float2( 1.0, 1.7320508 );
			float2 h = r * 0.5;
			float2 a = p - r * floor( p / r ) - h;
			float2 b = ( p - h ) - r * floor( ( p - h ) / r ) - h;
			float2 g = dot( a, a ) < dot( b, b ) ? a : b;
			float flEdge = max( dot( abs( g ), normalize( r ) ), abs( g.x ) );
			flMask = smoothstep( 0.42, 0.48, flEdge );
		}
		else if ( flLayer < 10.5 )
		{
			flMask = smoothstep( 0.45, 0.55, abs( frac( ( vUv.x + vUv.y ) * 4.0 ) * 2.0 - 1.0 ) );
		}
		else if ( flLayer < 11.5 )
		{
			float2 f = frac( vUv * 8.0 ) - 0.5;
			flMask = 1.0 - smoothstep( 0.26, 0.32, length( f ) );
		}
		else
		{
			// Scales: rows of half-discs, each row offset by half a scale, the top scale wins
			float2 p = vUv * float2( 8.0, 10.0 );
			float flRow = floor( p.y );
			p.x += fmod( flRow, 2.0 ) * 0.5;
			float2 f = float2( frac( p.x ) - 0.5, frac( p.y ) );
			float d = length( float2( f.x, f.y * 1.2 ) );
			flMask = smoothstep( 0.62, 0.5, d ) * ( 0.55 + 0.45 * f.y );
		}

		return float4( vColour, saturate( flMask ) );
	}

	float4 MainPs( PixelInput i ) : SV_Target0
	{
		float2 uv = i.vTextureCoords.xy;
		float flTime = g_flTime * g_flSpeed;
		float3 vView = normalize( g_vCameraPositionWs - ( i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz ) );

		// The surface's own colour (a skin's pattern or the part's texture) and normal
		float4 vOwn = g_tColor.Sample( g_sFinish, uv * g_vTexCoordScale + g_vTexCoordScrollSpeed * g_flTime );
		float3 vAlbedo = vOwn.rgb * g_vColorTint;
		float4 vNormalTex = g_tNormal.Sample( g_sFinish, uv );
		float3 vNormalTs;
		vNormalTs.xy = vNormalTex.xy * 2.0 - 1.0;
		vNormalTs.z = sqrt( saturate( 1.0 - dot( vNormalTs.xy, vNormalTs.xy ) ) );
		float3 vNormal = TransformNormal( vNormalTs, i.vNormalWs, i.vTangentUWs, i.vTangentVWs );

		float flMetal = g_flMetalness;
		float flRough = g_flFinishRoughness;
		float3 vEmission = g_vSelfIllumTint;
		float flCosView = saturate( dot( vNormal, vView ) );

		bool bMoves = true;
		#if ( D_PICASSO_LOD == 2 )
			bMoves = false;
		#endif
		float flPulse = 1.0;
		if ( bMoves && g_flMotion > 1.5 && g_flMotion < 2.5 ) flPulse = 0.55 + 0.45 * sin( flTime * 6.2831853 );
		float flCycle = ( bMoves && g_flMotion > 3.5 ) ? frac( flTime * 0.25 ) : 0.0;

		// The layer
		if ( g_flFinishLayer > 0.5 && g_flLayerAmount > 0.0 )
		{
			float2 vLayerUv = uv * g_flLayerScale;
			if ( bMoves && g_flMotion > 0.5 && g_flMotion < 1.5 )
			{
				float s, c;
				sincos( g_flDirection * 0.0174533, s, c );
				vLayerUv -= float2( c, s ) * flTime;
			}
			// Flipbooks play only with the Flipbook motion (otherwise they hold their first frame)
			float flSheetTime = ( bMoves && g_flMotion > 2.5 && g_flMotion < 3.5 ) ? flTime : 0.0;
			float4 vLayer = FinishLayer( vLayerUv, g_flFinishLayer, flSheetTime );
			float3 vLayerColour = flCycle > 0.0 ? FinishHueTurn( vLayer.rgb, flCycle ) : vLayer.rgb;
			float flCover = vLayer.a * g_flLayerAmount * flPulse;

			if ( g_flLayerMode < 0.5 )
			{
				vAlbedo = lerp( vAlbedo, vLayerColour, flCover );
			}
			else if ( g_flLayerMode < 1.5 )
			{
				vAlbedo = lerp( vAlbedo, vLayerColour, flCover * 0.5 );
				vEmission += vLayerColour * flCover * 3.0;
			}
			else
			{
				// Inlay: polished metal in the layer colour
				vAlbedo = lerp( vAlbedo, vLayerColour, flCover );
				flMetal = lerp( flMetal, 1.0, flCover );
				flRough = lerp( flRough, 0.25, flCover );
			}
		}

		if ( flCycle > 0.0 ) vAlbedo = FinishHueTurn( vAlbedo, flCycle );

		#if ( D_PICASSO_LOD < 2 )
			// Iridescence: the film's colours over the surface, strongest where it reflects most (metal, grazing angles)
			if ( g_flIridescence > 0.0 )
			{
				float3 vFilm = FinishFilmColour( flCosView, lerp( 250.0, 900.0, g_flFilm ) + flCycle * 400.0 );
				float flGrazing = 0.6 + 0.4 * pow( 1.0 - flCosView, 2.0 );
				float3 vFilmed = vFilm * max( FinishLuma( vAlbedo ), 0.35 ) * 1.6;
				vAlbedo = lerp( vAlbedo, vFilmed, g_flIridescence * flGrazing );
			}

			// Holographic: rainbow bands by the angle along the surface's tangent, and sparkles that blink as it turns
			if ( g_flHolographic > 0.0 )
			{
				float3 vTangent = normalize( i.vTangentUWs );
				float flBand = dot( reflect( -vView, vNormal ), vTangent ) * 1.5 + dot( uv, float2( 2.0, 1.0 ) ) + flCycle;
				float3 vRainbow = FinishRainbow( flBand );
				vAlbedo = lerp( vAlbedo, vRainbow * max( FinishLuma( vAlbedo ), 0.5 ), g_flHolographic * 0.65 );
				vEmission += vRainbow * g_flHolographic * 0.25 * ( 0.4 + 0.6 * pow( 1.0 - flCosView, 3.0 ) );
				#if ( D_PICASSO_LOD == 0 )
					float2 vGrain = floor( uv * 220.0 );
					float flSpark = FinishHash( vGrain );
					float flFlash = saturate( cos( ( flSpark * 40.0 + dot( vView, float3( 7.0, 11.0, 5.0 ) ) ) ) * 8.0 - 7.0 );
					vEmission += vRainbow * flFlash * step( 0.85, flSpark ) * g_flHolographic * 2.0;
				#endif
				flRough = lerp( flRough, 0.15, g_flHolographic );
				flMetal = lerp( flMetal, 0.8, g_flHolographic * 0.6 );
			}
		#endif

		vEmission *= flPulse;

		Material m = Material::Init( i );
		m.Albedo = saturate( vAlbedo );
		m.Normal = vNormal;
		m.Roughness = saturate( flRough );
		m.Metalness = saturate( flMetal );
		m.AmbientOcclusion = 1.0;
		m.Opacity = 1.0;
		m.Emission = vEmission;
		return ShadingModelStandard::Shade( i, m );
	}
}
