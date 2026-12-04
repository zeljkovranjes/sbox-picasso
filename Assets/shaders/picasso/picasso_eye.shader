// Picasso's eye: Facepunch's procedural citizen eye (citizen_eye.shader, MIT, see Assets/shaders/LICENSES.md) with
// three more per-renderer controls for Customize's Eyes part, read from render attributes like the avatar's own:
//   eye_sclera (rgb sRGB, a = how much it takes over the white), eye_glow (rgb sRGB, a = strength) lighting the iris,
//   and eye_seed (the iris pattern; below 0 keeps the material's own g_flDetailSeed).
// Picasso's drawing (see PicassoEyeFrame): the iris gradient and flatness, limbal ring, pupil shape and colour, white
//   paint and veins, cornea shine and gloss, and up to 10 signed-distance shape layers per eye (36 shapes, see
//   PicassoEyeShapes; repeated round the centre, spinning and pulsing on
//   g_flTime, morphing between two shapes); each eye can have its own (eye_side_r).
// Everything else (optics, anatomy, the avatar's eye_color / eye_size / eye_pupil_size) is unchanged.
HEADER
{
	Description = "Picasso eye";
	DevShader = true;
	Version = 50;
	CompileTargets = ( IS_SM_50 && ( PC || VULKAN ) );
}

MODES
{
	Forward();
	Depth( S_MODE_DEPTH );
	ToolsShadingComplexity( "tools_shading_complexity.shader" );
}

COMMON
{
	#include "system.fxc"
	#define S_SUBSURFACE_SCATTERING SUBSURFACE_SCATTERING_WRAP
	#define S_SPECULAR 1
	#define S_SPECULAR_CUBE_MAP 1
	#include "vr_common.fxc"
}

struct VS_INPUT
{
	#include "vr_shared_standard_vs_input.fxc"
};

struct PS_INPUT
{
	#include "vr_shared_standard_ps_input.fxc"
	// Picasso: w carries the eye's side (1 the model's left, +y; -1 its right; 3 in size while eye_keep_debug is on and
	// the vertex shader reads it)
	float4 vEyeForwardWs : TEXCOORD14;
	// The eye's bind-pose +Y axis; while eye_keep_debug is on, the vertex's position as the vertex shader got it instead
	float3 vEyeRightWs : TEXCOORD15;
};

VS
{
	#include "vr_common_vs_code.fxc"
	DynamicCombo( D_BAKED_LIGHTING_FROM_LIGHTMAP, 0..1, Sys( ALL ) );

	// Picasso: the keep test's diagnostic (eye_keep_debug, see MainPs): with x > 0 the vertex shader marks that it reads
	// per-renderer attributes (w 3 in size) and hands the pixel shader the vertex position it got (vEyeRightWs)
	float4 g_vPicassoKeepDebugVs < Attribute( "eye_keep_debug" ); Default4( 0, 0, 0, 0 ); >;

	PS_INPUT MainVs( VS_INPUT i )
	{
		PS_INPUT o = VS_CommonProcessing( i );

		// Carry the eye's bind-pose +X axis through the existing tangent frame.
		// This follows skinning/gaze without bone indices or eye-centre parameters.
		float3 normalOs;
		float4 tangentOs;
		VS_DecodeObjectSpaceNormalAndTangent( i, normalOs, tangentOs );
		float3 bitangentOs = cross( normalOs, tangentOs.xyz ) * tangentOs.w;
		// w: the side (+ the model's left, - its right)
		o.vEyeForwardWs.w = i.vPositionOs.y >= 0 ? 1 : -1;
		o.vEyeForwardWs.xyz = o.vTangentUWs.xyz * tangentOs.x
			+ o.vTangentVWs.xyz * bitangentOs.x + o.vNormalWs.xyz * normalOs.x;
		o.vEyeRightWs = o.vTangentUWs.xyz * tangentOs.y
			+ o.vTangentVWs.xyz * bitangentOs.y + o.vNormalWs.xyz * normalOs.y;
		if ( g_vPicassoKeepDebugVs.x > 0 )
		{
			o.vEyeForwardWs.w *= 3;
			o.vEyeRightWs = i.vPositionOs.xyz;
		}

		return VS_CommonProcessing_Post( o );
	}
}

PS
{
	#include "vr_common_ps_code.fxc"
	#include "common/classes/EnvMap.hlsl"
	#include "common/classes/Depth.hlsl"
	#include "procedural.hlsl"
	DynamicCombo( D_OPAQUE_FADE, 0..1, Sys( ALL ) );

	// The cornea has one optical model: derive its normal-incidence reflectance
	// from the same fixed refractive index used for the viewing ray.
	static const float EyeCorneaIor = 1.376;
	static const float EyeCorneaFresnelRatio = (EyeCorneaIor - 1) / (EyeCorneaIor + 1);
	static const float EyeCorneaReflectance = EyeCorneaFresnelRatio * EyeCorneaFresnelRatio;

	// Identity and mesh fit are the only artist controls. Optical and tissue
	// properties below are calibrated together, rather than independently tuned.
	float3 g_vIrisColor < UiType( Color ); Default3( 0.28, 0.19, 0.11 ); UiGroup( "Iris,10/10" ); >;
	float g_flDetailSeed < Default( 1 ); Range( 0, 100 ); UiGroup( "Iris,10/20" ); >;
	float g_flPupilSize < Default( 0.30 ); Range( 0.15, 0.75 ); UiGroup( "Iris,10/30" ); >;
	float g_flIrisRadius < Default( 0.20 ); Range( 0.10, 0.30 ); UiGroup( "Mesh Fit,20/10" ); >;
	float2 g_vIrisCenter < Default2( 0.5, 0.5 ); Range2( 0.35, 0.35, 0.65, 0.65 ); UiGroup( "Mesh Fit,20/20" ); >;
	// Picasso: a hidden material (PicassoEyeMaterials.Hidden) draws nothing, in every pass. Eyes only and eye stills put it
	// on the head, eye shadow and skin slots, so only the eyes slot (this material, not hidden) draws
	float g_flPicassoHidden < Default( 0 ); Range( 0, 1 ); UiGroup( "Picasso,30/10" ); >;

	// Shared UV scale for projection, refraction and contact occlusion.
	static const float EyeUvRadius = 0.49101;

	// Human iris anatomy, in iris-radius units. The narrow transition belongs to
	// the limbus; antialiasing adds only the pixel footprint at viewing distance.
	static const float EyeEdgeSoftness = 0.085;
	static const float EyeFiberStrength = 0.55;
	static const float EyeFiberCount = 96;
	static const float EyeRingStrength = 0.12;
	static const float EyeMicroFiberStrength = 0.5;
	static const float EyeCryptStrength = 0.65;
	static const float EyeIrisRelief = 0.26;
	static const float EyeLimbalWidth = 0.09;
	static const float EyeLimbalStrength = 0.82;
	static const float EyePupilRimStrength = 0.65;

	// A lightly pigmented sclera under the same wet tear film as the cornea.
	static const float3 EyeScleraColor = { 0.69, 0.685, 0.67 };
	static const float3 EyeScleraEdgeColor = { 0.58, 0.37, 0.34 };
	static const float EyeScleraRedness = 0.45;
	static const float EyeScleraDiffuseWrap = 0.3;
	static const float EyeVeinStrength = 0.4;
	// Intrinsic microfacet roughness; pixel-footprint filtering is added below.
	static const float EyeCorneaRoughness = 0.003;
	static const float EyeScleraRoughness = 0.025;
	static const float EyeIrisDepth = 0.15;
	static const float EyeIrisConcavity = 0.45;

	// Per-avatar controls compose with the authored material. Neutral defaults keep
	// material previews unchanged; colour alpha enables an explicit sRGB override.
	float4 g_vAvatarEyeColor < Attribute( "eye_color" ); Default4( 0, 0, 0, 0 ); >;
	float g_flAvatarEyeSize < Attribute( "eye_size" ); Default( 1 ); >;
	float2 g_vAvatarEyeAlign < Attribute( "eye_align" ); Default2( 0, 0 ); >;
	float g_flAvatarEyePupilSize < Attribute( "eye_pupil_size" ); Default( 1 ); >;
	// Picasso's own: the white's colour, the iris glow and the iris pattern
	float4 g_vPicassoEyeSclera < Attribute( "eye_sclera" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoEyeGlow < Attribute( "eye_glow" ); Default4( 0, 0, 0, 0 ); >;
	float g_flPicassoEyeSeed < Attribute( "eye_seed" ); Default( -1 ); >;
	// The right eye's own iris colour (heterochromia): rgb sRGB, a = 1 to use it on that eye
	float4 g_vPicassoEyeColorRight < Attribute( "eye_color_right" ); Default4( 0, 0, 0, 0 ); >;
	// The side of the eye being drawn now (set at the top of the pixel shader)
	static float PicassoEyeSide = 1;
	// How bright a full-strength glow is, over the lit colour
	static const float PicassoEyeGlowScale = 4;

	// Picasso's drawing (see PicassoEyeFrame): per side, the left's (or both eyes') and the right's own ("_r"),
	// the right used where eye_side_r.x > 0. Neutral defaults draw the eye as made.
	float4 g_vPicassoIrisOutL < Attribute( "eye_iris_out" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoIrisOutR < Attribute( "eye_iris_out_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoIrisMixL < Attribute( "eye_iris_mix" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoIrisMixR < Attribute( "eye_iris_mix_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLimbalL < Attribute( "eye_limbal" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLimbalR < Attribute( "eye_limbal_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLimbalShapeL < Attribute( "eye_limbal_shape" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLimbalShapeR < Attribute( "eye_limbal_shape_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoPupilL < Attribute( "eye_pupil" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoPupilR < Attribute( "eye_pupil_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoPupilShapeL < Attribute( "eye_pupil_shape" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoPupilShapeR < Attribute( "eye_pupil_shape_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoVeinsL < Attribute( "eye_veins" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoVeinsR < Attribute( "eye_veins_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoMiscL < Attribute( "eye_misc" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoMiscR < Attribute( "eye_misc_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoShineL < Attribute( "eye_shine" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoShineR < Attribute( "eye_shine_r" ); Default4( 0, 0, 0, 0 ); >;
	// Traced paths (Look.EyePath): per side an RGB picture of up to three paths' signed distances over -1 to 1 (iris
	// radii, row 0 at y = 1): byte = 0.5 - distance / (2 Band), see PicassoEyePathRaster
	Texture2D g_tPicassoPathsL < Attribute( "eye_paths" ); SrgbRead( false ); >;
	Texture2D g_tPicassoPathsR < Attribute( "eye_paths_r" ); SrgbRead( false ); >;
	SamplerState g_sPicassoPaths < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;
	static const float PicassoPathBand = 0.08;

	// A second catchlight (size, strength, angle)
	float4 g_vPicassoShine2L < Attribute( "eye_shine2" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoShine2R < Attribute( "eye_shine2_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoScleraR < Attribute( "eye_sclera_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoGlowR < Attribute( "eye_glow_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoSideR < Attribute( "eye_side_r" ); Default4( 0, 0, 0, 0 ); >;
	// The white's outer colour (rgb sRGB, a = set): the white blends into it towards the eyeball's edge (r18)
	float4 g_vPicassoWhite2L < Attribute( "eye_white2" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoWhite2R < Attribute( "eye_white2_r" ); Default4( 0, 0, 0, 0 ); >;
	// Stills of one eyeball: the right eye isn't drawn
	float4 g_vPicassoHideR < Attribute( "eye_hide_r" ); Default4( 0, 0, 0, 0 ); >;
	// The keep test (r18): only what lies within w of xyz (world space, from the eye bones as drawn, see
	// PicassoEyesWear.KeepAt) round each eye is drawn. Eyes only and stills hide the other slots with a hidden material
	// (g_flPicassoHidden) instead; the keep test stays for the eye probes' fallback check
	float4 g_vPicassoKeepL < Attribute( "eye_keep_l" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoKeepR < Attribute( "eye_keep_r" ); Default4( 0, 0, 0, 0 ); >;
	// The keep test's diagnostic: x the mode (0 off; 1 the pixel's world offset from eye_keep_l; 2 the vertex
	// shader's position's offset from eye_keep_debug_os.xyz; 3 the reference colour 0.25, 0.5, 0.75), y the offset at
	// full colour (inches). Instead of the drawing and the keep test: rgb = 0.5 + offset / (2 y), alpha 1 where the vertex
	// shader read eye_keep_debug and 0.5 where it didn't
	float4 g_vPicassoKeepDebug < Attribute( "eye_keep_debug" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoKeepDebugOs < Attribute( "eye_keep_debug_os" ); Default4( 0, 0, 0, 0 ); >;
	// Up to 10 shape layers per side, five float4 each (a: shape + 64 morph shape, count, radius, angle; b: size,
	// thickness, turn, detail; c: rgba; d: bend, spin, morph, mirror; e: pulse, pulse rate)
	float4 g_vPicassoLayerL0a < Attribute( "eye_l0a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL0b < Attribute( "eye_l0b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL0c < Attribute( "eye_l0c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL0d < Attribute( "eye_l0d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL0e < Attribute( "eye_l0e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1a < Attribute( "eye_l1a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1b < Attribute( "eye_l1b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1c < Attribute( "eye_l1c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1d < Attribute( "eye_l1d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1e < Attribute( "eye_l1e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2a < Attribute( "eye_l2a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2b < Attribute( "eye_l2b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2c < Attribute( "eye_l2c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2d < Attribute( "eye_l2d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2e < Attribute( "eye_l2e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3a < Attribute( "eye_l3a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3b < Attribute( "eye_l3b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3c < Attribute( "eye_l3c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3d < Attribute( "eye_l3d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3e < Attribute( "eye_l3e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4a < Attribute( "eye_l4a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4b < Attribute( "eye_l4b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4c < Attribute( "eye_l4c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4d < Attribute( "eye_l4d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4e < Attribute( "eye_l4e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5a < Attribute( "eye_l5a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5b < Attribute( "eye_l5b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5c < Attribute( "eye_l5c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5d < Attribute( "eye_l5d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5e < Attribute( "eye_l5e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6a < Attribute( "eye_l6a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6b < Attribute( "eye_l6b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6c < Attribute( "eye_l6c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6d < Attribute( "eye_l6d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6e < Attribute( "eye_l6e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7a < Attribute( "eye_l7a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7b < Attribute( "eye_l7b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7c < Attribute( "eye_l7c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7d < Attribute( "eye_l7d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7e < Attribute( "eye_l7e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8a < Attribute( "eye_l8a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8b < Attribute( "eye_l8b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8c < Attribute( "eye_l8c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8d < Attribute( "eye_l8d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8e < Attribute( "eye_l8e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9a < Attribute( "eye_l9a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9b < Attribute( "eye_l9b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9c < Attribute( "eye_l9c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9d < Attribute( "eye_l9d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9e < Attribute( "eye_l9e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0a < Attribute( "eye_r0a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0b < Attribute( "eye_r0b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0c < Attribute( "eye_r0c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0d < Attribute( "eye_r0d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0e < Attribute( "eye_r0e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1a < Attribute( "eye_r1a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1b < Attribute( "eye_r1b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1c < Attribute( "eye_r1c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1d < Attribute( "eye_r1d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1e < Attribute( "eye_r1e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2a < Attribute( "eye_r2a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2b < Attribute( "eye_r2b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2c < Attribute( "eye_r2c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2d < Attribute( "eye_r2d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2e < Attribute( "eye_r2e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3a < Attribute( "eye_r3a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3b < Attribute( "eye_r3b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3c < Attribute( "eye_r3c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3d < Attribute( "eye_r3d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3e < Attribute( "eye_r3e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4a < Attribute( "eye_r4a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4b < Attribute( "eye_r4b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4c < Attribute( "eye_r4c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4d < Attribute( "eye_r4d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4e < Attribute( "eye_r4e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5a < Attribute( "eye_r5a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5b < Attribute( "eye_r5b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5c < Attribute( "eye_r5c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5d < Attribute( "eye_r5d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5e < Attribute( "eye_r5e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6a < Attribute( "eye_r6a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6b < Attribute( "eye_r6b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6c < Attribute( "eye_r6c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6d < Attribute( "eye_r6d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6e < Attribute( "eye_r6e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7a < Attribute( "eye_r7a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7b < Attribute( "eye_r7b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7c < Attribute( "eye_r7c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7d < Attribute( "eye_r7d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7e < Attribute( "eye_r7e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8a < Attribute( "eye_r8a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8b < Attribute( "eye_r8b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8c < Attribute( "eye_r8c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8d < Attribute( "eye_r8d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8e < Attribute( "eye_r8e" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9a < Attribute( "eye_r9a" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9b < Attribute( "eye_r9b" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9c < Attribute( "eye_r9c" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9d < Attribute( "eye_r9d" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9e < Attribute( "eye_r9e" ); Default4( 0, 0, 0, 0 ); >;
	// The iris gradient (kind, stops, angle), its streaks (amount, scale) and stops (rgb, position)
	float4 g_vPicassoGradL < Attribute( "eye_grad" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStreakL < Attribute( "eye_streak" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL0 < Attribute( "eye_stop0" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL1 < Attribute( "eye_stop1" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL2 < Attribute( "eye_stop2" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL3 < Attribute( "eye_stop3" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL4 < Attribute( "eye_stop4" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopL5 < Attribute( "eye_stop5" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoGradR < Attribute( "eye_grad_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStreakR < Attribute( "eye_streak_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR0 < Attribute( "eye_stop0_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR1 < Attribute( "eye_stop1_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR2 < Attribute( "eye_stop2_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR3 < Attribute( "eye_stop3_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR4 < Attribute( "eye_stop4_r" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoStopR5 < Attribute( "eye_stop5_r" ); Default4( 0, 0, 0, 0 ); >;
	// Each layer's gradient fill: its second and third colours (rgb, set)
	float4 g_vPicassoLayerL0f < Attribute( "eye_l0f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL0g < Attribute( "eye_l0g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1f < Attribute( "eye_l1f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL1g < Attribute( "eye_l1g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2f < Attribute( "eye_l2f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL2g < Attribute( "eye_l2g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3f < Attribute( "eye_l3f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL3g < Attribute( "eye_l3g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4f < Attribute( "eye_l4f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL4g < Attribute( "eye_l4g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5f < Attribute( "eye_l5f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL5g < Attribute( "eye_l5g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6f < Attribute( "eye_l6f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL6g < Attribute( "eye_l6g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7f < Attribute( "eye_l7f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL7g < Attribute( "eye_l7g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8f < Attribute( "eye_l8f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL8g < Attribute( "eye_l8g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9f < Attribute( "eye_l9f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerL9g < Attribute( "eye_l9g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0f < Attribute( "eye_r0f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR0g < Attribute( "eye_r0g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1f < Attribute( "eye_r1f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR1g < Attribute( "eye_r1g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2f < Attribute( "eye_r2f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR2g < Attribute( "eye_r2g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3f < Attribute( "eye_r3f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR3g < Attribute( "eye_r3g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4f < Attribute( "eye_r4f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR4g < Attribute( "eye_r4g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5f < Attribute( "eye_r5f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR5g < Attribute( "eye_r5g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6f < Attribute( "eye_r6f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR6g < Attribute( "eye_r6g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7f < Attribute( "eye_r7f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR7g < Attribute( "eye_r7g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8f < Attribute( "eye_r8f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR8g < Attribute( "eye_r8g" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9f < Attribute( "eye_r9f" ); Default4( 0, 0, 0, 0 ); >;
	float4 g_vPicassoLayerR9g < Attribute( "eye_r9g" ); Default4( 0, 0, 0, 0 ); >;

	// Whether the eye drawn now is the right one with a drawing of its own (set at the top of the pixel shader)
	static bool PicassoRight = false;
	// The drawing's point on the iris (iris radii, y up), set before the iris is coloured
	static float2 PicassoIrisXY = 0;
	float4 PicassoSide( float4 left, float4 right ) { return PicassoRight ? right : left; }

	float EyeSeed()
	{
		return g_flPicassoEyeSeed >= 0 ? g_flPicassoEyeSeed : g_flDetailSeed;
	}

	#if ( D_OPAQUE_FADE ) && ( !S_MODE_DEPTH )
		RenderState( AlphaToCoverageEnable, true );
	#endif

	float EyeIrisRadius()
	{
		return clamp( g_flIrisRadius * g_flAvatarEyeSize, 0.02, 0.48 );
	}

	float EyePupilSize()
	{
		// Picasso's pupil size (the design's times the shared) when its drawing is written, else the avatar's
		float4 shape = PicassoSide( g_vPicassoPupilShapeL, g_vPicassoPupilShapeR );
		float size = shape.y > 0 ? shape.y : g_flAvatarEyePupilSize;
		return clamp( g_flPupilSize * size, 0.01, 0.95 );
	}

	float EyeDisc( float distance, float softness )
	{
		float width = max( fwidth( distance ), max( softness, 0.0001 ) );
		return 1 - smoothstep( -width, width, distance );
	}

	float EyeHash( float value )
	{
		return frac( sin( value * 127.1 + EyeSeed() * 311.7 ) * 43758.5453 );
	}

	// Periodic noise avoids an iris seam at atan2's wrap from pi to -pi.
	float EyeFiberNoise( float angle, float count )
	{
		count = max( floor( count ), 1 );
		float coordinate = frac( angle ) * count;
		float cell = floor( coordinate );
		float blend = frac( coordinate );
		blend = blend * blend * ( 3 - 2 * blend );
		return lerp( EyeHash( cell ), EyeHash( fmod( cell + 1, count ) ), blend );
	}

	float EyeHash2( float2 p )
	{
		float3 q = frac( float3( p.x, p.y, p.x ) * 0.1031 + EyeSeed() * 0.017 );
		q += dot( q, q.yzx + 33.33 );
		return frac( (q.x + q.y) * q.z );
	}

	// Wrap lattice indices, not the noise value: both sides of the polar seam agree.
	float EyePolarNoise( float2 p, float period )
	{
		float2 cell = floor( p );
		float2 blend = frac( p );
		blend = blend * blend * (3 - 2 * blend);
		float x0 = cell.x - period * floor( cell.x / period );
		float x1 = x0 + 1 - period * floor( (x0 + 1) / period );
		return lerp(
			lerp( EyeHash2( float2( x0, cell.y ) ), EyeHash2( float2( x1, cell.y ) ), blend.x ),
			lerp( EyeHash2( float2( x0, cell.y + 1 ) ), EyeHash2( float2( x1, cell.y + 1 ) ), blend.x ), blend.y );
	}

	float EyeDetailVisibility( float frequency, float footprint )
	{
		return 1 - smoothstep( 0.25, 0.9, frequency * footprint );
	}

	// Integrate a line over the pixel footprint. Subpixel lines lose intensity
	// instead of getting wider and adding more colour as the camera pulls back.
	float EyeFilteredLine( float distance, float halfWidth, float footprint )
	{
		float pixelWidth = max( footprint, 0.00001 );
		float left = max( distance - pixelWidth * 0.5, -halfWidth );
		float right = min( distance + pixelWidth * 0.5, halfWidth );
		return saturate( (right - left) / pixelWidth );
	}

	// Thin individual strands with independent width, waviness and radial length.
	// A second strand diverges from each trunk instead of tracing noise contours.
	float EyeFilaments( float angle, float radial, float count, float angularFootprint, float radialFootprint )
	{
		float coordinate = angle * count;
		float cell = floor( coordinate );
		float result = 0;
		// Include the slopes of both bend octaves and the branch divergence.
		float aa = angularFootprint * count + radialFootprint * 13;
		[unroll]
		for ( int neighbour = -1; neighbour <= 1; neighbour++ )
		{
			float index = cell + neighbour;
			float wrappedIndex = index - count * floor( index / count );
			float seed = EyeHash2( float2( wrappedIndex, 127 ) );
			float seed2 = EyeHash2( float2( wrappedIndex, 231 ) );
			// Each bundle changes direction and thickness independently. A shared
			// sinusoid makes neighbouring fibres resemble evenly combed wires.
			float growthNoise = EyePolarNoise( float2( wrappedIndex, radial * 7 + 311 ), count );
			float grain = lerp( 0.5, EyePolarNoise( float2( wrappedIndex, radial * 31 + 733 ), count ),
				EyeDetailVisibility( 31, radialFootprint ) );
			float bend = (EyePolarNoise( float2( wrappedIndex, radial * 4 + 519 ), count ) - 0.5) * 0.9
				+ (grain - 0.5) * 0.12;
			float distance = coordinate - index - (0.25 + seed * 0.5) + bend;
			float width = lerp( 0.035, 0.13, seed ) * lerp( 0.25, 1.6, growthNoise );
			float fork = smoothstep( 0.1 + seed * 0.55, 0.85, radial ) * (seed2 - 0.5) * 1.7;
			float trunk = EyeFilteredLine( distance, width, aa );
			float branch = EyeFilteredLine( distance + fork, width * 0.6, aa );

			// Integrate the union before combining: overlapping branches must not
			// double the trunk's brightness, even when both fit inside one pixel.
			float overlapLeft = max( -width, -fork - width * 0.6 );
			float overlapRight = min( width, -fork + width * 0.6 );
			float overlapWidth = max( overlapRight - overlapLeft, 0 );
			float overlap = EyeFilteredLine( distance - (overlapLeft + overlapRight) * 0.5, overlapWidth * 0.5, aa );
			float coverage = trunk + (branch - overlap) * 0.5;

			// Remove each filament's mean locally rather than a fixed brightness
			// offset, so filtering out the strands doesn't brighten the whole iris.
			float mean = 2 * width + (1.2 * width - overlapWidth) * 0.5;
			float meanWeight = saturate( 1 - abs( coordinate - index - 0.5 ) );
			float start = seed * 0.45;
			float end = 0.5 + seed2 * 0.55;
			float envelope = smoothstep( start, start + 0.12, radial )
				* (1 - smoothstep( end - 0.15, end, radial ));
			float continuity = smoothstep( 0.15, 0.6, growthNoise ) * lerp( 0.7, 1.2, grain );
			result += (coverage - mean * meanWeight) * envelope * continuity * (0.25 + seed2 * 0.75);
		}
		return result;
	}

	// Independent tapered bundles: longitudinal ridges carry the iris structure,
	// while the neighbouring clefts provide depth without outlining noise cells.
	float EyeRadialBundles( float angle, float radial, float angularFootprint, float radialFootprint )
	{
		const float count = 137;
		float coordinate = angle * count;
		float cell = floor( coordinate );
		float result = 0;
		[unroll]
		for ( int neighbour = -1; neighbour <= 1; neighbour++ )
		{
			float index = cell + neighbour;
			float wrapped = index - count * floor( index / count );
			float seed = EyeHash2( float2( wrapped, 941 ) );
			float seed2 = EyeHash2( float2( wrapped, 1031 ) );
			float bend = (EyePolarNoise( float2( wrapped, radial * 2.5 + 829 ), count ) - 0.5) * 0.65;
			float distance = coordinate - index - 0.2 - seed * 0.6 + bend;
			float width = lerp( 0.07, 0.24, seed2 ) * lerp( 0.55, 1.0, sin( saturate( radial ) * M_PI ) );
			float footprint = max( angularFootprint * count + radialFootprint * 2.5, 0.0001 );
			// Convolve rounded bundle profiles with the pixel footprint. Flat-topped
			// line coverage made the tissue resemble strips with cut edges.
			float filteredWidth = sqrt( width * width + footprint * footprint * 0.25 );
			float ridge = exp2( -2 * pow( distance / filteredWidth, 2 ) ) * width / filteredWidth;
			float cleft = exp2( -2 * pow( (distance + width * 1.8) / filteredWidth, 2 ) ) * width / filteredWidth;
			float start = seed * 0.2;
			float end = lerp( 0.45, 1.15, seed2 );
			float envelope = smoothstep( start, start + 0.09, radial )
				* (1 - smoothstep( end - 0.2, end, radial ));
			float continuityNoise = lerp( 0.5, EyePolarNoise( float2( wrapped, radial * 7 + 1137 ), count ),
				EyeDetailVisibility( 7, radialFootprint ) );
			float continuity = lerp( 0.15, 1, continuityNoise );
			// Integral of exp2(-2*x*x/width^2), less the neighbouring cleft.
			// The tent partitions the mean between cells without adding a seam.
			float mean = width * 1.505384 * (1 - 0.65);
			float meanWeight = saturate( 1 - abs( coordinate - index - 0.5 ) );
			result += (ridge - cleft * 0.65 - mean * meanWeight) * envelope * continuity * lerp( 0.4, 1, seed );
		}
		// Once several fibres fall inside a pixel, the three-cell neighbourhood
		// cannot integrate the entire footprint. Fade the zero-mean residual.
		return result * EyeDetailVisibility( count, angularFootprint ) * EyeDetailVisibility( 7, radialFootprint );
	}

	struct IrisTissue
	{
		float fibers;
		float distanceFibers;
		float microFibers;
		float crypts;
		float furrows;
		float pigment;
		float pupilRim;
		float innerZone;
		float mottling;
		float height;
	};

	IrisTissue EvaluateIrisTissue( float2 point, float footprint )
	{
		IrisTissue tissue = (IrisTissue)0;
		float radius = length( point );
		// Bend the tissue coordinates in both directions. Fade the displacement
		// at the physical pupil and limbus; their masks use the original radius.
		float pupilBoundary = EyePupilSize();
		float span = max( 1 - pupilBoundary, 0.05 );
		float tissueRadial = saturate( (radius - pupilBoundary) / span );
		float flowEnvelope = sin( tissueRadial * M_PI ) * min( 1, span / 0.7 );
		float2 flow = float2( EyePolarNoise( point * 5 + 239, 4096 ),
			EyePolarNoise( point * 5 + 719, 4096 ) ) - 0.5;
		float2 tissuePoint = point + flow * 0.06 * flowEnvelope;
		float angle = atan2( tissuePoint.y, tissuePoint.x + 0.000001 ) / M_2PI;
		// Tissue compresses between the circular pupil and limbus as the pupil dilates.
		float radial = saturate( (length( tissuePoint ) - pupilBoundary) / span );
		float angularFootprint = footprint / (M_2PI * max( radius, 0.05 ));
		float radialFootprint = max( footprint / span, fwidth( radial ) );
		const float count = EyeFiberCount;
		float collar = 0.29 + (EyeFiberNoise( angle + 0.31, 19 ) - 0.5) * 0.38;
		float collarDistance = radial - collar;
		float outerZone = smoothstep( -0.055, 0.055, collarDistance );

		// Large bundles wander and split into finer strands as they cross the iris.
		float2 direction = float2( cos( angle * M_2PI ), sin( angle * M_2PI ) );
		angularFootprint = max( angularFootprint, max( length( ddx( direction ) ), length( ddy( direction ) ) ) / M_2PI );
		// Fine fibres inherit the same broad structure that remains at distance.
		// Keep these bands present up close, filtering their residual detail away
		// independently rather than crossfading to an unrelated iris pattern.
		const float mediumCount = count / 4;
		const float broadCount = count / 16;
		float broad = EyePolarNoise( float2( angle * broadCount, radial + 113 ), broadCount );
		float medium = EyePolarNoise( float2( angle * mediumCount, radial * 2 + 67 ), mediumCount );
		// The pupillary ruff and outer bundles have independently seeded grain.
		// Blend over the uneven collarette instead of introducing a hard seam.
		float bundleDetail = lerp(
			EyePolarNoise( float2( angle * count + 23, radial * 7 + 211 ), count ),
			EyePolarNoise( float2( angle * count, radial * 4.8 ), count ), outerZone );
		float bundle = broad * 0.5 + medium * 0.3 + bundleDetail * 0.2;
		float strands = lerp(
			EyePolarNoise( float2( angle * count * 3 + 107 + bundle, radial * 12 + 391 ), count * 3 ),
			EyePolarNoise( float2( angle * count * 3 + bundle * 1.5, radial * 8 + 19 ), count * 3 ), outerZone );
		float fine = EyePolarNoise( float2( angle * count * 4 + strands, radial * 18 + 43 ), count * 4 );
		float bundleVisibility = EyeDetailVisibility( count, angularFootprint ) * EyeDetailVisibility( 7, radialFootprint );
		float strandVisibility = EyeDetailVisibility( count * 3, angularFootprint ) * EyeDetailVisibility( 12, radialFootprint );
		float fineVisibility = EyeDetailVisibility( count * 4, angularFootprint ) * EyeDetailVisibility( 18, radialFootprint );
		float mediumVisibility = EyeDetailVisibility( mediumCount, angularFootprint ) * EyeDetailVisibility( 2, radialFootprint );
		float broadVisibility = EyeDetailVisibility( broadCount, angularFootprint ) * EyeDetailVisibility( 1, radialFootprint );
		float broadFibers = (broad - 0.5) * broadVisibility;
		float mediumFibers = (medium - 0.5) * mediumVisibility;
		tissue.fibers = broadFibers * 0.65 + mediumFibers + (bundleDetail - 0.5) * bundleVisibility * 0.65;

		float threads = EyeFilaments( angle, radial, count * 1.75, angularFootprint, radialFootprint );
		tissue.microFibers = ((strands - 0.5) * 0.9 * strandVisibility + threads * 1.5 * EyeDetailVisibility( count * 1.75, angularFootprint )
			+ (fine - 0.5) * 0.9 * fineVisibility) * (0.5 + bundle);

		// Distance strength only boosts surviving parent bands; it never introduces
		// new markings or extra relief. Even the broadest band is pixel-filtered.
		tissue.distanceFibers = (broadFibers * (1 - mediumVisibility * 0.5) + mediumFibers * 0.5)
			* (1 - bundleVisibility);

		// Pigment islands cross radial bundles. Cartesian noise avoids making
		// every feature share the same polar symmetry and angular frequency.
		float2 pigmentPoint = point + float2( EyePolarNoise( point * 3 + 53, 4096 ), EyePolarNoise( point * 3 + 97, 4096 ) ) * 0.24;
		float islands = EyePolarNoise( pigmentPoint * 4.5 + 173, 4096 );
		float patches = EyePolarNoise( pigmentPoint * 11 + islands * 1.7 + 337, 4096 );
		float granules = EyePolarNoise( pigmentPoint * 31 + patches + 719, 4096 );
		tissue.mottling = (islands - 0.5) * 0.5 * EyeDetailVisibility( 5, footprint ) + (patches - 0.5) * 0.3 * EyeDetailVisibility( 11, footprint )
			+ (granules - 0.5) * 0.18 * EyeDetailVisibility( 31, footprint );
		tissue.innerZone = (1 - smoothstep( -0.035, 0.055, collarDistance ))
			* lerp( 0.35, 1.0, smoothstep( 0.2, 0.75, patches ) );
		// Pigmentation interrupts the same bundles that carry fine strands.
		// Avoid equally strong radial detail around the entire circumference.
		float structureEnvelope = lerp( 0.22, 1.0, smoothstep( 0.25, 0.75, patches ) )
			* (0.55 + 0.45 * exp2( -pow( collarDistance / 0.25, 2 ) ));
		tissue.fibers *= structureEnvelope * 0.9;
		tissue.fibers += EyeRadialBundles( angle, radial, angularFootprint, radialFootprint ) * 0.24;
		tissue.microFibers *= 0.35 + 0.65 * structureEnvelope;
		// Individually placed openings interrupt the stroma instead of tracing
		// every contour of a noise field as a bright cellular network.
		const float cryptCount = 31;
		float cryptCoordinate = angle * cryptCount;
		float cryptCell = floor( cryptCoordinate );
		float2 referencePoint = direction * (0.3 + radial * 0.7);
		float referenceFootprint = max( length( ddx( referencePoint ) ), length( ddy( referencePoint ) ) );
		float edgeVariation = Simplex2D( referencePoint * 23 + EyeSeed() * 7.13 + 563 )
			* EyeDetailVisibility( 46, referenceFootprint );
		float opening = 0;
		float rim = 0;
		[unroll]
		for ( int neighbour = -1; neighbour <= 1; neighbour++ )
		{
			float cell = cryptCell + neighbour;
			float wrapped = cell - cryptCount * floor( cell / cryptCount );
			float seed = EyeHash2( float2( wrapped, 563 ) );
			float seed2 = EyeHash2( float2( wrapped, 673 ) );
			float seed3 = EyeHash2( float2( wrapped, 787 ) );
			float centreAngle = cell + lerp( 0.2, 0.8, seed );
			float centreRadial = lerp( 0.12, 0.48, seed2 );
			float width = lerp( 0.10, 0.32, seed3 );
			float height = lerp( 0.035, 0.13, seed );
			float2 offset = float2( (cryptCoordinate - centreAngle) / width,
				(radial - centreRadial) / height );
			// Tilt each opening and roughen its boundary without joining its
			// neighbour into a continuous ring.
			offset.x += offset.y * (seed2 - 0.5) * 0.8;
			float boundary = length( offset ) + edgeVariation * 0.22;
			float aa = max( angularFootprint * cryptCount / width + radialFootprint / height, 0.08 );
			// Stop unresolved cavities and rims from spreading across neighbouring
			// cells as the antialiasing width grows. Broad pigment remains visible.
			float enabled = smoothstep( 0.25, 0.5, seed3 ) * EyeDetailVisibility( 1, aa );
			opening = max( opening, (1 - smoothstep( 0.65 - aa, 1.0 + aa, boundary )) * enabled );
			rim = max( rim, exp2( -pow( (boundary - 1.15) / (0.22 + aa), 2 ) ) * enabled );
		}
		tissue.crypts = opening * EyeDetailVisibility( cryptCount, angularFootprint );
		tissue.fibers *= 1 - tissue.crypts;
		tissue.microFibers *= 1 - tissue.crypts;
		float cavityRim = rim * EyeDetailVisibility( cryptCount, angularFootprint );

		// Two sparse outer folds wander independently; a periodic ring wave makes
		// the iris read as concentric engraved bands even when its strength is low.
		float foldA = radial - 0.74 - (EyeFiberNoise( angle + 0.17, 13 ) - 0.5) * 0.18;
		float foldB = radial - 0.91 - (EyeFiberNoise( angle + 0.43, 19 ) - 0.5) * 0.12;
		float foldCoverage = smoothstep( 0.48, 0.72, EyeFiberNoise( angle + 0.79, 9 ) );
		tissue.furrows = (EyeFilteredLine( foldA, 0.012, radialFootprint )
			+ EyeFilteredLine( foldB, 0.0012, radialFootprint ) * 0.6) * foldCoverage;
		tissue.pigment = (EyePolarNoise( float2( angle * 11, radial * 2 + 91 ), 11 ) - 0.5)
			* EyeDetailVisibility( 11, angularFootprint ) * EyeDetailVisibility( 2, radialFootprint );
		float rimWidth = 0.008 + span * (0.008 + 0.08 * pow( EyeFiberNoise( angle + 0.19, 47 ), 2 ));
		tissue.pupilRim = (1 - smoothstep( rimWidth, rimWidth + max( footprint, 0.035 ), radius - pupilBoundary ))
			* EyeDetailVisibility( 71, angularFootprint );
		tissue.height = tissue.fibers * EyeFiberStrength * 0.4 + tissue.microFibers * EyeMicroFiberStrength * 0.2
			- tissue.crypts * EyeCryptStrength * 0.9 + cavityRim * 0.15
			- tissue.furrows * EyeRingStrength * 0.2;
		return tissue;
	}

	// Recover the tissue's slope from screen derivatives; no extra noise evaluations.
	float2 IrisReliefSlope( float height, float2 point )
	{
		float2 dx = ddx( point );
		float2 dy = ddy( point );
		float determinant = dx.x * dy.y - dx.y * dy.x;
		float2 gradient = float2( dy.y * ddx( height ) - dx.y * ddy( height ),
			dx.x * ddy( height ) - dy.x * ddx( height ) ) * sign( determinant ) / max( abs( determinant ), 0.00000001 );
		return gradient * min( 0.012 * EyeIrisRelief, 0.5 / max( length( gradient ), 0.001 ) );
	}

	float EyeVeins( float2 uv )
	{
		float radius = length( uv );
		float angle = atan2( uv.y, uv.x + 0.000001 ) / M_2PI;
		float footprint = max( length( ddx( uv ) ), length( ddy( uv ) ) );
		float coordinate = angle * 18;
		float cell = floor( coordinate );
		float veins = 0;
		[unroll]
		for ( int neighbour = -1; neighbour <= 1; neighbour++ )
		{
			float index = cell + neighbour;
			float wrapped = index - 18 * floor( index / 18 );
			float seed = EyeHash2( float2( wrapped, 317 ) );
			float seed2 = EyeHash2( float2( wrapped, 419 ) );
			// Vessels enter from the periphery and taper toward the limbus.
			float start = EyeIrisRadius() * lerp( 1.02, 1.36, seed );
			float growth = smoothstep( start, start + 0.08, radius );
			float wander = (EyePolarNoise( float2( wrapped, radius * 16 + 71 ), 18 ) - 0.5) * 0.7
				+ (EyePolarNoise( float2( wrapped, radius * 39 + 23 ), 18 ) - 0.5) * 0.12;
			float distance = coordinate - index - 0.2 - seed * 0.6 + wander;
			float width = lerp( 0.006, 0.018, seed2 ) * growth;
			float aa = footprint * 18 / (M_2PI * max( radius, 0.05 )) + footprint * 16 * 0.7 * 1.5;
			float trunk = EyeFilteredLine( distance, width, aa );
			float fork = (1 - smoothstep( start + 0.025, start + 0.18, radius )) * (seed2 - 0.5) * 2.4;
			float branch = EyeFilteredLine( distance + fork, width * 0.45, aa + footprint * 12 );
			float twigOffset = (1 - smoothstep( start, start + 0.11, radius )) * (seed - 0.5) * 1.7;
			float twig = EyeFilteredLine( distance + fork + twigOffset, width * 0.22, aa + footprint * 20 );
			veins += max( trunk, max( branch * 0.6, twig * 0.3 ) ) * growth;
		}
		return saturate( veins ) * EyeDetailVisibility( 65, footprint );
	}

	void EyeTangentFrame( float3 interpolatedNormal, float3 meshTangentU, float3 meshTangentV,
		out float3 normal, out float3 tangentU, out float3 tangentV )
	{
		// The human mesh already models a corneal bulge. Its normals are not the
		// radial normals of a sphere; preserve that authored optical surface.
		normal = normalize( interpolatedNormal );
		tangentU = normalize( meshTangentU - normal * dot( normal, meshTangentU ) );
		float handedness = dot( cross( normal, meshTangentU ), meshTangentV ) < 0 ? -1 : 1;
		tangentV = cross( normal, tangentU ) * handedness;
	}

	float3x3 EyeProjectionRotation()
	{
		float2 centre = (g_vIrisCenter + g_vAvatarEyeAlign - 0.5) / EyeUvRadius;
		centre *= min( 1, 0.999 / max( length( centre ), 0.0001 ) );
		float forward = sqrt( saturate( 1 - dot( centre, centre ) ) );

		// Rotate both the surface position and viewing ray into the same iris frame.
		float2 tilt = centre / (1 + forward);
		return float3x3(
			float3( 1 - centre.x * tilt.x, -centre.x * tilt.y, -centre.x ),
			float3( -centre.y * tilt.x, 1 - centre.y * tilt.y, -centre.y ),
			float3( centre, forward ) );
	}

	float3 EyeProjection( float2 texcoords, float hemisphere, float3x3 rotation )
	{
		// Approximate aperture depth in UV units for the recessed iris intersection.
		// Human UVs warp around a modeled bulge: this approximation must not replace
		// the mesh normals used for the optical surface.
		// Human eyes use separate UV tiles for each eye and hemisphere.
		// Repeat the procedural projection like the original eye textures.
		float2 disk = (frac( texcoords ) - 0.5) / EyeUvRadius;
		float3 sphere = float3( disk, sqrt( saturate( 1 - dot( disk, disk ) ) ) * hemisphere );
		return mul( rotation, sphere ) * EyeUvRadius;
	}

	float3x3 EyeProjectionFrame( float3 eyeForward, float3 eyeRight, float3x3 rotation )
	{
		// Carry the bind-pose axes through skinning. Human eye UVs warp around
		// the modeled cornea, so their local mesh tangents are not fixed iris axes.
		float3 forward = normalize( eyeForward );
		float3 right = eyeRight - forward * dot( eyeRight, forward );
		right /= max( length( right ), 0.0001 );
		float3 down = -cross( forward, right );
		return mul( rotation, float3x3( right, down, forward ) );
	}

	float2 IrisParallaxPoint( float3 surface, float3 ray, float irisRadius )
	{
		float rimHeight = sqrt( max( EyeUvRadius * EyeUvRadius - irisRadius * irisRadius, 0 ) );
		float2 point = surface.xy / irisRadius;
		float2 slope = ray.xy / max( -ray.z, 0.05 );
		float curvature = EyeIrisDepth * EyeIrisConcavity;

		// Intersect the refracted ray with z = -depth + curvature * radius^2.
		// The iris is below the corneal rim, not wrapped around the eyeball surface.
		float height = max( (surface.z - rimHeight) / irisRadius + EyeIrisDepth
			- curvature * dot( point, point ), 0 );
		float a = curvature * dot( slope, slope );
		float b = 1 + 2 * curvature * dot( point, slope );
		float root = sqrt( b * b + 4 * a * height );

		// Use the stable quadratic root, including flat irises and head-on views.
		float distance = b >= 0 ? 2 * height / max( b + root, 0.0001 )
			: (root - b) / max( 2 * a, 0.0001 );
		return point + slope * distance;
	}

	// ---- Picasso's drawing: signed distances (negative inside) in iris radii

	float2 PicassoRotate( float2 p, float radians )
	{
		float c = cos( radians );
		float s = sin( radians );
		return float2( c * p.x + s * p.y, -s * p.x + c * p.y );
	}

	float PicassoBox( float2 p, float2 halfSize )
	{
		float2 d = abs( p ) - halfSize;
		return length( max( d, 0 ) ) + min( max( d.x, d.y ), 0 );
	}

	// A pointed leaf along +x from 0 to length, half as wide as width
	float PicassoVesica( float2 p, float len, float width )
	{
		float b = len * 0.5;
		float h = max( width * 0.5, 0.001 );
		float r = (b * b + h * h) / (2 * h);
		float d = r - h;
		float2 q = abs( float2( p.y, p.x - b ) );
		return ((q.y - b) * d > q.x * b) ? length( q - float2( 0, b ) ) : length( q - float2( -d, 0 ) ) - r;
	}

	float PicassoTriangle( float2 p, float r )
	{
		// Equilateral, pointing along +x, r its circumradius
		p = float2( -p.y, p.x );
		const float k = sqrt( 3.0 );
		float s = r * 0.866;
		p.x = abs( p.x ) - s;
		p.y = p.y + s / k;
		if ( p.x + k * p.y > 0 ) p = float2( p.x - k * p.y, -k * p.x - p.y ) / 2;
		p.x -= clamp( p.x, -2 * s, 0 );
		return -length( p ) * sign( p.y );
	}

	float PicassoStar( float2 p, float r, float points )
	{
		return PicassoStarRatio( p, r, points, 0.45 );
	}

	// A star of <points> points, its inner corners <ratio> of the way out
	float PicassoStarRatio( float2 p, float r, float points, float ratio )
	{
		float n = max( points, 3 );
		float sector = 6.2831853 / n;
		float a = atan2( p.y, p.x );
		a = a - sector * round( a / sector );
		float2 q = length( p ) * float2( cos( a ), abs( sin( a ) ) );
		// The edge from the tip (r, 0) to the inner corner at half a sector, 0.45 r out
		float2 tip = float2( r, 0 );
		float2 inner = ratio * r * float2( cos( sector * 0.5 ), sin( sector * 0.5 ) );
		float2 e = inner - tip;
		float2 w = q - tip;
		float2 b = w - e * saturate( dot( w, e ) / dot( e, e ) );
		float side = e.x * w.y - e.y * w.x;
		return length( b ) * (side > 0 ? -1 : 1);
	}

	float PicassoSegment( float2 p, float2 a, float2 b )
	{
		float2 pa = p - a;
		float2 ba = b - a;
		return length( pa - ba * saturate( dot( pa, ba ) / max( dot( ba, ba ), 0.000001 ) ) );
	}

	// A regular polygon of <sides> sides, <r> to its corners, a corner pointing outward
	float PicassoPolygon( float2 q, float r, float sides )
	{
		float n = clamp( round( sides ), 3, 12 );
		float sector = 6.2831853 / n;
		float a = atan2( q.y, q.x ) + sector * 0.5;
		a = a - sector * round( a / sector );
		return length( q ) * cos( a ) - r * cos( sector * 0.5 );
	}

	// iq's heart, its point at the bottom, 1 tall: here its top outward
	float PicassoHeart( float2 q, float size )
	{
		float2 p = float2( q.y, q.x ) / max( size, 0.001 ) + float2( 0, 0.5 );
		p.x = abs( p.x );
		float d;
		if ( p.y + p.x > 1 ) d = length( p - float2( 0.25, 0.75 ) ) - 0.35355;
		else
		{
			float2 a = p - float2( 0, 1 );
			float2 b = p - 0.5 * max( p.x + p.y, 0 );
			d = sqrt( min( dot( a, a ), dot( b, b ) ) ) * sign( p.x - p.y );
		}
		return d * size;
	}

	// A traced path's distance at q (its copy's frame, iris radii, scaled by size), from channel channel of its side's picture
	float PicassoPathDistance( float2 q, float size, int channel )
	{
		float2 p = q / max( size, 0.001 );
		if ( abs( p.x ) > 1 || abs( p.y ) > 1 ) return PicassoPathBand * size;
		float2 uv = float2( p.x, -p.y ) * 0.5 + 0.5;
		float4 texel = PicassoRight ? g_tPicassoPathsR.SampleLevel( g_sPicassoPaths, uv, 0 ) : g_tPicassoPathsL.SampleLevel( g_sPicassoPaths, uv, 0 );
		float stored = channel == 0 ? texel.r : channel == 1 ? texel.g : texel.b;
		return (0.5 - stored) * 2 * PicassoPathBand * size;
	}

	float PicassoShape( int shape, float2 q, float size, float lineWidth, float bend, float detail )
	{
		float r = length( q );
		if ( shape <= 1 ) return r - size;                                 // circle, dot
		if ( shape == 2 )                                                     // ring (detail: concentric rings)
		{
			float n = max( round( detail ), 1 );
			if ( n <= 1 ) return abs( r - size ) - lineWidth;
			float spacing = size / n;
			float k = clamp( round( r / spacing ), 1, n );
			return abs( r - spacing * k ) - lineWidth;
		}
		if ( shape == 3 )                                                     // arc (detail: span degrees)
		{
			float span = radians( detail > 0 ? detail : 120 ) * 0.5;
			float a = atan2( q.y, q.x );
			if ( abs( a ) <= span ) return abs( r - size ) - lineWidth;
			float2 end = size * float2( cos( span ), a > 0 ? sin( span ) : -sin( span ) );
			return length( q - end ) - lineWidth;
		}
		if ( shape == 4 )                                                     // petal (detail: width)
		{
			float2 p = q + float2( size * 0.5, 0 );
			p.y += bend * (p.x * p.x / max( size, 0.001 ) - p.x) * 0.5;
			return PicassoVesica( p, size, size * (detail > 0 ? detail : 0.45) );
		}
		if ( shape == 5 )                                                     // blade: a crescent arm, curled by bend
		{
			float radius = size * 0.5;
			float2 centre = float2( radius, 0 );
			float2 bite = centre + radius * float2( 0.25, 0.55 + 0.35 * bend );
			return max( length( q - centre ) - radius, -(length( q - bite ) - radius * 0.92) );
		}
		if ( shape == 6 )                                                     // triangle, sides bulged by bend
			return PicassoTriangle( q, size ) - bend * size * 0.1;
		if ( shape == 7 ) return PicassoStarRatio( q, size, detail > 0 ? round( detail ) : 5, clamp( 0.45 - 0.35 * bend, 0.08, 0.95 ) );   // star (detail: points; bend: deeper)
		if ( shape == 8 )                                                     // spiral (detail: turns)
		{
			float turns = detail > 0 ? detail : 2;
			float a = atan2( q.y, q.x ) + 3.14159265;
			float spacing = size / turns;
			float k = clamp( round( (r / spacing) - a / 6.2831853 ), 0, turns - 1 );
			float along = spacing * (k + a / 6.2831853);
			return r > size + lineWidth ? r - size : abs( r - along ) - lineWidth;
		}
		if ( shape == 9 )                                                     // tomoe: a head and a tapering tail (detail: tail length)
		{
			float head = size * 0.5;
			float tailRadius = size * (1.6 - bend * 0.8);
			float2 centre = float2( -tailRadius, 0 );
			float2 v = q - centre;
			float angle = atan2( v.y, v.x );
			float reach = (detail > 0 ? detail : 0.7) * 2;
			float t = saturate( -angle / reach );
			float tail = angle <= 0 && angle >= -reach ? abs( length( v ) - tailRadius ) - head * pow( 1 - t, 1.3 ) : 1e3;
			return min( r - head, tail );
		}
		if ( shape == 10 ) return PicassoBox( q, float2( size, size * (0.18 + 0.1 * bend) ) );          // bar
		if ( shape == 11 )                                                                                // cross
		{
			float w = size * (0.18 + 0.1 * bend);
			return min( PicassoBox( q, float2( size, w ) ), PicassoBox( q, float2( w, size ) ) );
		}
		if ( shape == 12 )                                                                                // square (bend rounds it)
		{
			float rounding = saturate( bend ) * size * 0.5;
			return PicassoBox( q, float2( size, size ) - rounding ) - rounding;
		}
		if ( shape == 13 ) return PicassoBox( PicassoRotate( q, 0.785398 ), float2( size, size ) * 0.7071 );   // diamond
		if ( shape == 14 ) return PicassoPolygon( q, size, detail > 0 ? detail : 5 );                     // polygon (detail: sides)
		if ( shape == 15 ) return PicassoPolygon( q, size, 6 );                                           // hexagon
		if ( shape == 16 ) return PicassoHeart( q, size * 1.6 );                                          // heart
		if ( shape == 17 )                                                                                // crescent (bend: thinner)
			return max( r - size, -(length( q - float2( size * (0.35 + 0.3 * bend), 0 ) ) - size * 0.9) );
		if ( shape == 18 )                                                                                // teardrop, its point outward
		{
			float head = size * 0.5;
			float2 c = float2( -size * 0.25, 0 );
			float2 tip = float2( size, 0 );
			float along = saturate( dot( q - c, tip - c ) / dot( tip - c, tip - c ) );
			return length( q - lerp( c, tip, along ) ) - head * (1 - along);
		}
		if ( shape == 19 )                                                                                // flower (detail: petals)
		{
			float petals = detail > 0 ? round( detail ) : 6;
			return (r - size * (0.62 + 0.38 * cos( petals * atan2( q.y, q.x ) ))) * 0.7;
		}
		if ( shape == 20 )                                                                                // gear (detail: teeth)
		{
			float teeth = detail > 0 ? round( detail ) : 10;
			return r - size * (0.86 + 0.12 * clamp( cos( teeth * atan2( q.y, q.x ) ) * 4, -1, 1 ));
		}
		if ( shape == 21 )                                                                                // hook: a tapering curved blade
		{
			float hookRadius = size * (1.2 - bend * 0.6);
			float2 v = q - float2( -hookRadius, 0 );
			float angle = atan2( v.y, v.x );
			float reach = (detail > 0 ? detail : 1.2) * 1.5;
			float t = saturate( -angle / reach );
			return angle <= 0 && angle >= -reach ? abs( length( v ) - hookRadius ) - size * 0.22 * (1 - t) : length( q ) - 0.0001;
		}
		if ( shape == 22 )                                                                                // ripple: concentric rings (detail: how many)
		{
			float n = detail > 0 ? round( detail ) : 4;
			float spacing = size / n;
			float k = clamp( round( r / spacing ), 1, n );
			return abs( r - spacing * k ) - lineWidth;
		}
		if ( shape == 23 )                                                                                // rays from the centre (detail: how many)
		{
			float n = detail > 0 ? round( detail ) : 8;
			float sector = 6.2831853 / n;
			float a = atan2( q.y, q.x );
			a = a - sector * round( a / sector );
			float2 p = r * float2( cos( a ), sin( a ) );
			return max( abs( p.y ) - lineWidth, max( -p.x, p.x - size ) );
		}
		if ( shape == 24 )                                                                                // chevron, pointing outward
		{
			float2 p = float2( q.x, abs( q.y ) );
			return PicassoSegment( p, float2( size * 0.5, 0 ), float2( -size * 0.5, size * (0.5 + 0.3 * bend) ) ) - lineWidth;
		}
		if ( shape == 25 )                                                                                // zigzag ring (detail: waves)
		{
			float n = detail > 0 ? round( detail ) : 12;
			float wave = abs( frac( atan2( q.y, q.x ) / 6.2831853 * n ) * 2 - 1 ) * 2 - 1;
			return abs( r - size * (1 + 0.1 * (1 + bend) * wave) ) - lineWidth;
		}
		if ( shape == 26 )                                                                                // plus
		{
			float w = size * 0.3;
			return min( PicassoBox( q, float2( size, w ) ), PicassoBox( q, float2( w, size ) ) );
		}
		if ( shape == 27 )                                                                                // x
		{
			float2 p = PicassoRotate( q, 0.785398 );
			float w = size * (0.18 + 0.1 * bend);
			return min( PicassoBox( p, float2( size, w ) ), PicassoBox( p, float2( w, size ) ) );
		}
		if ( shape == 28 )                                                                                // lightning bolt, outward
		{
			float2 a = float2( -size, size * 0.3 );
			float2 b = float2( -size * 0.1, -size * 0.15 );
			float2 c = float2( size * 0.1, size * 0.15 );
			float2 d = float2( size, -size * 0.3 );
			float w = max( lineWidth, size * 0.07 );
			return min( PicassoSegment( q, a, b ), min( PicassoSegment( q, b, c ), PicassoSegment( q, c, d ) ) ) - w;
		}
		if ( shape == 29 ) return PicassoVesica( q + float2( size, 0 ), size * 2, size * (detail > 0 ? detail : 0.7) );   // almond
		if ( shape == 30 )                                                                                // shuriken: a four point star, swirled
		{
			float2 p = PicassoRotate( q, (r / max( size, 0.001 )) * 0.7 * (1 + bend) );
			return PicassoStarRatio( p, size, 4, 0.3 );
		}
		if ( shape == 31 ) return PicassoStarRatio( q, size * 0.88, detail > 0 ? round( detail ) : 5, clamp( 0.55 - 0.35 * bend, 0.08, 0.95 ) ) - size * 0.12;   // rounded star (bend: deeper)
		if ( shape == 32 )                                                                                // keyhole, its slot outward
			return min( length( q + float2( size * 0.25, 0 ) ) - size * 0.4, PicassoBox( q - float2( size * 0.25, 0 ), float2( size * 0.45, size * 0.14 ) ) );
		if ( shape == 33 ) return PicassoSegment( q, float2( -size, 0 ), float2( size, 0 ) ) - lineWidth;   // line
		if ( shape == 34 )                                                                                // ellipse (bend squashes it)
		{
			float2 axes = size * float2( 1 - 0.7 * saturate( -bend ), 1 - 0.7 * saturate( bend ) );
			return (length( q / axes ) - 1) * min( axes.x, axes.y );
		}
		if ( shape == 35 )                                                                                // a ring of dots (detail: how many)
		{
			float n = detail > 0 ? round( detail ) : 12;
			float sector = 6.2831853 / n;
			float a = atan2( q.y, q.x );
			a = a - sector * round( a / sector );
			return length( r * float2( cos( a ), sin( a ) ) - float2( size, 0 ) ) - size * 0.12;
		}
		if ( shape == 36 )                                                                                // hatch: parallel lines across a disc (detail: how many)
		{
			float n = detail > 0 ? round( detail ) : 6;
			float spacing = 2 * size / n;
			float y = q.y + size;
			float k = clamp( floor( y / spacing ), 0, n - 1 );
			return max( abs( y - spacing * (k + 0.5) ) - lineWidth, length( q ) - size );
		}
		if ( shape == 37 ) return max( length( q ) - size, bend * size - q.x );
		if ( shape == 38 ) return PicassoPathDistance( q, size, (int)round( detail ) );                     // a traced path (detail: its channel)                          // chord: a disc cut straight (bend: where)
		return 1e3;
	}

	// One layer's coverage (0 to 1) at point p of the eye (iris radii)
	// along: where the point is in the layer's gradient fill, 0 to 1 (e.z: 0 along the nearest copy, 1 out from the
	// centre over the layer's reach, 2 round the eye from the first copy)
	float PicassoLayerCover( float2 p, float4 a, float4 b, float4 d, float4 e, float turn, out float along )
	{
		float count = max( a.y, 1 );
		float spin = d.y * g_flTime;
		float angle = atan2( p.y, p.x ) - a.w - spin - turn;
		float roundT = frac( angle / 6.2831853 );
		float sector = 6.2831853 / count;
		angle = angle - sector * round( angle / sector );
		float size = b.x * (1 + e.x * sin( g_flTime * e.y * 6.2831853 ));
		int shape = (int)fmod( a.x, 64 );
		int morphShape = (int)floor( a.x / 64 );
		float thickness = b.y;
		// Lines (ring, arc, spiral) take the thickness as their width; other shapes an outline that wide
		float lineWidth = (thickness > 0 ? thickness : 0.04) * 0.5;
		float radius = length( p );
		// The nearest copy and, with more than one, its two neighbours: a copy reaching past its sector (crossing
		// petals, long blades and tails) isn't cut at the sector's edge
		// Lines take the thickness as their width; dots and the ring of dots are always filled; the rest an outline that wide,
		// round the copies together, or (e.w) round each copy
		bool lineShape = shape == 2 || shape == 3 || shape == 8 || shape == 22 || shape == 23 || shape == 24 || shape == 25 || shape == 28 || shape == 33 || shape == 36;
		bool outlined = !lineShape && shape != 1 && shape != 35 && thickness > 0;
		float distance = 1e3;
		float nearestX = 0;
		int reach = count > 1 ? 1 : 0;
		[unroll]
		for ( int k = -1; k <= 1; k++ )
		{
			if ( abs( k ) > reach ) continue;
			float at = angle + k * sector;
			float2 q = radius * float2( cos( at ), sin( at ) ) - float2( a.z, 0 );
			q = PicassoRotate( q, b.z );
			// Mirrored copies curl the other way
			if ( d.w > 0 ) q.y = -q.y;
			float one = PicassoShape( shape, q, size, lineWidth, d.x, b.w );
			if ( d.z > 0 ) one = lerp( one, PicassoShape( morphShape, q, size, lineWidth, d.x, b.w ), saturate( d.z ) );
			if ( outlined && e.w > 0 ) one = abs( one ) - thickness * 0.5;
			if ( one < distance ) nearestX = q.x;
			distance = min( distance, one );
		}
		if ( outlined && e.w <= 0 ) distance = abs( distance ) - thickness * 0.5;
		float width = max( fwidth( distance ), 0.0005 );
		float inner = max( a.z - size, 0 );
		float outer = a.z + size;
		along = e.z > 1.5 ? roundT : e.z > 0.5 ? saturate( (radius - inner) / max( outer - inner, 0.001 ) ) : saturate( 0.5 + 0.5 * nearestX / max( size, 0.001 ) );
		return saturate( 0.5 - distance / width );
	}

	// One layer laid over colour (linear): its coverage at p, coloured by its gradient fill (c its first colour and
	// opacity, f and g its second and third, w: how set), only inside the iris
	float3 PicassoLayerPaint( float3 colour, float2 p, float4 a, float4 b, float4 c, float4 d, float4 e, float4 f, float4 g, float turn, float inside )
	{
		float t;
		float cover = PicassoLayerCover( p, a, b, d, e, turn, t );
		float3 second = lerp( c.rgb, f.rgb, saturate( f.w ) );
		float3 third = lerp( second, g.rgb, saturate( g.w ) );
		float3 two = lerp( c.rgb, second, smoothstep( 0, 1, t ) );
		float3 three = t < 0.5 ? lerp( c.rgb, second, smoothstep( 0, 0.5, t ) ) : lerp( second, third, smoothstep( 0.5, 1, t ) );
		float3 rgb = lerp( two, three, saturate( g.w ) );
		return lerp( colour, SrgbGammaToLinear( rgb ), cover * saturate( c.a ) * inside );
	}

	// Lays the layers over an eye's colour at point p (iris radii); linear colour in and out. Only inside the iris
	// (inside: the iris disc's own antialiased mask): a layer never reaches the white
	float3 PicassoLayers( float3 colour, float2 p, float inside )
	{
		float4 misc = PicassoSide( g_vPicassoMiscL, g_vPicassoMiscR );
		int count = (int)misc.z;
		if ( count <= 0 ) return colour;
		float turn = misc.w;
		// The iris plane's y runs down the eye: up, so angles turn counter-clockwise as you face the eye
		p.y = -p.y;
		if ( count > 0 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL0a, g_vPicassoLayerR0a ), PicassoSide( g_vPicassoLayerL0b, g_vPicassoLayerR0b ), PicassoSide( g_vPicassoLayerL0c, g_vPicassoLayerR0c ),
			PicassoSide( g_vPicassoLayerL0d, g_vPicassoLayerR0d ), PicassoSide( g_vPicassoLayerL0e, g_vPicassoLayerR0e ), PicassoSide( g_vPicassoLayerL0f, g_vPicassoLayerR0f ), PicassoSide( g_vPicassoLayerL0g, g_vPicassoLayerR0g ), turn, inside );
		if ( count > 1 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL1a, g_vPicassoLayerR1a ), PicassoSide( g_vPicassoLayerL1b, g_vPicassoLayerR1b ), PicassoSide( g_vPicassoLayerL1c, g_vPicassoLayerR1c ),
			PicassoSide( g_vPicassoLayerL1d, g_vPicassoLayerR1d ), PicassoSide( g_vPicassoLayerL1e, g_vPicassoLayerR1e ), PicassoSide( g_vPicassoLayerL1f, g_vPicassoLayerR1f ), PicassoSide( g_vPicassoLayerL1g, g_vPicassoLayerR1g ), turn, inside );
		if ( count > 2 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL2a, g_vPicassoLayerR2a ), PicassoSide( g_vPicassoLayerL2b, g_vPicassoLayerR2b ), PicassoSide( g_vPicassoLayerL2c, g_vPicassoLayerR2c ),
			PicassoSide( g_vPicassoLayerL2d, g_vPicassoLayerR2d ), PicassoSide( g_vPicassoLayerL2e, g_vPicassoLayerR2e ), PicassoSide( g_vPicassoLayerL2f, g_vPicassoLayerR2f ), PicassoSide( g_vPicassoLayerL2g, g_vPicassoLayerR2g ), turn, inside );
		if ( count > 3 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL3a, g_vPicassoLayerR3a ), PicassoSide( g_vPicassoLayerL3b, g_vPicassoLayerR3b ), PicassoSide( g_vPicassoLayerL3c, g_vPicassoLayerR3c ),
			PicassoSide( g_vPicassoLayerL3d, g_vPicassoLayerR3d ), PicassoSide( g_vPicassoLayerL3e, g_vPicassoLayerR3e ), PicassoSide( g_vPicassoLayerL3f, g_vPicassoLayerR3f ), PicassoSide( g_vPicassoLayerL3g, g_vPicassoLayerR3g ), turn, inside );
		if ( count > 4 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL4a, g_vPicassoLayerR4a ), PicassoSide( g_vPicassoLayerL4b, g_vPicassoLayerR4b ), PicassoSide( g_vPicassoLayerL4c, g_vPicassoLayerR4c ),
			PicassoSide( g_vPicassoLayerL4d, g_vPicassoLayerR4d ), PicassoSide( g_vPicassoLayerL4e, g_vPicassoLayerR4e ), PicassoSide( g_vPicassoLayerL4f, g_vPicassoLayerR4f ), PicassoSide( g_vPicassoLayerL4g, g_vPicassoLayerR4g ), turn, inside );
		if ( count > 5 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL5a, g_vPicassoLayerR5a ), PicassoSide( g_vPicassoLayerL5b, g_vPicassoLayerR5b ), PicassoSide( g_vPicassoLayerL5c, g_vPicassoLayerR5c ),
			PicassoSide( g_vPicassoLayerL5d, g_vPicassoLayerR5d ), PicassoSide( g_vPicassoLayerL5e, g_vPicassoLayerR5e ), PicassoSide( g_vPicassoLayerL5f, g_vPicassoLayerR5f ), PicassoSide( g_vPicassoLayerL5g, g_vPicassoLayerR5g ), turn, inside );
		if ( count > 6 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL6a, g_vPicassoLayerR6a ), PicassoSide( g_vPicassoLayerL6b, g_vPicassoLayerR6b ), PicassoSide( g_vPicassoLayerL6c, g_vPicassoLayerR6c ),
			PicassoSide( g_vPicassoLayerL6d, g_vPicassoLayerR6d ), PicassoSide( g_vPicassoLayerL6e, g_vPicassoLayerR6e ), PicassoSide( g_vPicassoLayerL6f, g_vPicassoLayerR6f ), PicassoSide( g_vPicassoLayerL6g, g_vPicassoLayerR6g ), turn, inside );
		if ( count > 7 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL7a, g_vPicassoLayerR7a ), PicassoSide( g_vPicassoLayerL7b, g_vPicassoLayerR7b ), PicassoSide( g_vPicassoLayerL7c, g_vPicassoLayerR7c ),
			PicassoSide( g_vPicassoLayerL7d, g_vPicassoLayerR7d ), PicassoSide( g_vPicassoLayerL7e, g_vPicassoLayerR7e ), PicassoSide( g_vPicassoLayerL7f, g_vPicassoLayerR7f ), PicassoSide( g_vPicassoLayerL7g, g_vPicassoLayerR7g ), turn, inside );
		if ( count > 8 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL8a, g_vPicassoLayerR8a ), PicassoSide( g_vPicassoLayerL8b, g_vPicassoLayerR8b ), PicassoSide( g_vPicassoLayerL8c, g_vPicassoLayerR8c ),
			PicassoSide( g_vPicassoLayerL8d, g_vPicassoLayerR8d ), PicassoSide( g_vPicassoLayerL8e, g_vPicassoLayerR8e ), PicassoSide( g_vPicassoLayerL8f, g_vPicassoLayerR8f ), PicassoSide( g_vPicassoLayerL8g, g_vPicassoLayerR8g ), turn, inside );
		if ( count > 9 ) colour = PicassoLayerPaint( colour, p,
			PicassoSide( g_vPicassoLayerL9a, g_vPicassoLayerR9a ), PicassoSide( g_vPicassoLayerL9b, g_vPicassoLayerR9b ), PicassoSide( g_vPicassoLayerL9c, g_vPicassoLayerR9c ),
			PicassoSide( g_vPicassoLayerL9d, g_vPicassoLayerR9d ), PicassoSide( g_vPicassoLayerL9e, g_vPicassoLayerR9e ), PicassoSide( g_vPicassoLayerL9f, g_vPicassoLayerR9f ), PicassoSide( g_vPicassoLayerL9g, g_vPicassoLayerR9g ), turn, inside );
		return colour;
	}

	// The pupil's coverage at iris point p: its shape (round, slit, bar, cross, star, ring, none), size and turn
	float PicassoPupilMask( float2 p, float radius )
	{
		float4 shape = PicassoSide( g_vPicassoPupilShapeL, g_vPicassoPupilShapeR );
		float size = EyePupilSize();
		int kind = (int)shape.x;
		if ( kind == 0 ) return EyeDisc( radius - size, 0 );
		if ( kind == 6 ) return 0;
		float2 q = PicassoRotate( float2( p.x, -p.y ), shape.z );
		float d = 1e3;
		if ( kind == 1 ) d = (length( q / float2( size * 0.3, size * 1.6 ) ) - 1) * size * 0.3;
		else if ( kind == 2 ) d = (length( q / float2( size * 1.6, size * 0.35 ) ) - 1) * size * 0.35;
		else if ( kind == 3 ) d = min( PicassoBox( q, float2( size * 1.3, size * 0.3 ) ), PicassoBox( q, float2( size * 0.3, size * 1.3 ) ) );
		else if ( kind == 4 ) d = PicassoStar( q, size * 1.3, 5 );
		else if ( kind == 5 ) d = abs( length( q ) - size * 0.8 ) - size * 0.18;
		return EyeDisc( d, 0 );
	}

	float4 PicassoStop( int k )
	{
		if ( k == 0 ) return PicassoSide( g_vPicassoStopL0, g_vPicassoStopR0 );
		if ( k == 1 ) return PicassoSide( g_vPicassoStopL1, g_vPicassoStopR1 );
		if ( k == 2 ) return PicassoSide( g_vPicassoStopL2, g_vPicassoStopR2 );
		if ( k == 3 ) return PicassoSide( g_vPicassoStopL3, g_vPicassoStopR3 );
		if ( k == 4 ) return PicassoSide( g_vPicassoStopL4, g_vPicassoStopR4 );
		return PicassoSide( g_vPicassoStopL5, g_vPicassoStopR5 );
	}

	// Smooth value noise along x (one number per whole x)
	float PicassoNoise1( float x )
	{
		float i = floor( x );
		float f = frac( x );
		float a = frac( sin( i * 127.1 ) * 43758.5453 );
		float b = frac( sin( (i + 1) * 127.1 ) * 43758.5453 );
		return lerp( a, b, f * f * (3 - 2 * f) );
	}

	// The streaks' shift of a gradient's position: strands out from the pupil, a little wavy along their length
	float PicassoStreakShift( float2 p )
	{
		float4 streak = PicassoSide( g_vPicassoStreakL, g_vPicassoStreakR );
		if ( streak.x <= 0 ) return 0;
		float turns = atan2( p.y, p.x ) / 6.2831853 + 0.5;
		float n = PicassoNoise1( turns * streak.y * 4 + length( p ) * 1.5 ) * 0.65 + PicassoNoise1( turns * streak.y * 11 + 17 ) * 0.35;
		return (n - 0.5) * 0.6 * streak.x;
	}

	// The iris gradient's colour (linear) at point p (y up); has is false when the eye has none. Kinds: 1 radial (centre
	// 0 to edge 1), 2 angular (once round from the angle), 3 linear (across the iris along the angle); the whole
	// drawing's turn turns it too
	float3 PicassoIrisGradient( float2 p, float radius, out bool has )
	{
		float4 grad = PicassoSide( g_vPicassoGradL, g_vPicassoGradR );
		has = grad.x > 0 && grad.y > 0;
		if ( !has ) return 0;
		float angle = grad.z + PicassoSide( g_vPicassoMiscL, g_vPicassoMiscR ).w;
		float t = radius;
		if ( grad.x > 1.5 && grad.x < 2.5 ) t = frac( (atan2( p.y, p.x ) - angle) / 6.2831853 );
		else if ( grad.x > 2.5 ) t = dot( p, float2( cos( angle ), sin( angle ) ) ) * 0.5 + 0.5;
		t = saturate( t + PicassoStreakShift( p ) );
		float4 first = PicassoStop( 0 );
		float3 colour = first.rgb;
		float before = first.w;
		[unroll]
		for ( int k = 1; k < 6; k++ )
		{
			if ( k < (int)grad.y )
			{
				float4 stop = PicassoStop( k );
				colour = lerp( colour, stop.rgb, smoothstep( before, max( stop.w, before + 0.0001 ), t ) );
				before = stop.w;
			}
		}
		return SrgbGammaToLinear( colour );
	}

	float3 IrisColor( float radius, float pupilMask, IrisTissue tissue )
	{
		float4 avatarEyeColor = PicassoEyeSide < 0 && g_vPicassoEyeColorRight.a > 0 ? g_vPicassoEyeColorRight : g_vAvatarEyeColor;
		float3 baseIrisColor = SrgbGammaToLinear( lerp( g_vIrisColor, avatarEyeColor.rgb, saturate( avatarEyeColor.a ) ) );
		// Picasso: a gradient from the inner colour to the outer, and how flat (drawn) or real (fibres) it looks
		float4 outer = PicassoSide( g_vPicassoIrisOutL, g_vPicassoIrisOutR );
		float4 irisMixNow = PicassoSide( g_vPicassoIrisMixL, g_vPicassoIrisMixR );
		bool drawn = irisMixNow.w > 0;
		float irisTexture = drawn ? saturate( irisMixNow.z ) : 1;
		if ( outer.a > 0 ) baseIrisColor = lerp( baseIrisColor, SrgbGammaToLinear( outer.rgb ), smoothstep( irisMixNow.x, max( irisMixNow.y, irisMixNow.x + 0.001 ), saturate( radius + PicassoStreakShift( PicassoIrisXY ) ) ) );
		// A gradient of several colours takes the iris's colour over
		bool gradient;
		float3 gradientColour = PicassoIrisGradient( PicassoIrisXY, radius, gradient );
		if ( gradient ) baseIrisColor = gradientColour;
		float3 flatColor = baseIrisColor;
		// A modest warm inner zone follows the uneven collarette. Avoid a bright
		// bullseye and preserve dark brown pigmentation without a second colour tint.
		float coolPigment = saturate( (max( baseIrisColor.g, baseIrisColor.b ) - baseIrisColor.r)
			/ max( max( baseIrisColor.g, baseIrisColor.b ) * 0.6, 0.001 ) );
		float luminance = dot( baseIrisColor, float3( 0.2126, 0.7152, 0.0722 ) );
		baseIrisColor = lerp( baseIrisColor, luminance.xxx, coolPigment * 0.3 );
		// Separate inner pigmentation from the islands that interrupt fibres.
		// Blue irises retain a weaker warm zone; brown and green show more of it.
		float bluePigment = saturate( (baseIrisColor.b - baseIrisColor.g)
			/ max( baseIrisColor.b * 0.4, 0.001 ) );
		float innerBlend = tissue.innerZone * lerp( 0.6, 0.2, bluePigment );
		float3 irisColor = baseIrisColor * lerp( float3( 0.95, 1, 1.03 ), float3( 1.6, 0.9, 0.5 ), innerBlend );
		irisColor *= lerp( 1, 0.8, smoothstep( 0.65, 1, radius ) );

		// Pigment thickness changes the colour of the underlying pale tissue.
		// Per-channel absorption couples lightness and colour: exposed fibres
		// become paler without blending toward an unrelated fixed highlight tint.
		// This is an artistic absorption model, not a spectral scattering solution.
		float3 substrate = lerp( float3( 0.48, 0.42, 0.32 ), float3( 0.30, 0.40, 0.48 ), coolPigment );
		float3 target = max( irisColor * lerp( 0.55, 0.32, coolPigment ), 0.00001 );
		// Preserve the selected colour at unit density, including light colours
		// above the usual substrate. Keep logarithms finite for black channels.
		substrate = max( substrate, target );
		float3 absorption = -log( target / substrate );
		float density = exp2( -tissue.fibers * 1.8 - tissue.microFibers * 0.6
			- tissue.distanceFibers * 0.35 - tissue.mottling - tissue.pigment * 0.35 );
		irisColor = substrate * exp( -absorption * density );
		irisColor *= 1 - tissue.crypts * 0.22;
		irisColor *= 1 - tissue.furrows * EyeRingStrength * 0.7;
		irisColor *= 1 - tissue.pupilRim * EyePupilRimStrength * 0.85;

		// Picasso: flat (drawn) towards the gradient alone, by the texture
		irisColor = lerp( flatColor, irisColor, irisTexture );

		float4 limbal = PicassoSide( g_vPicassoLimbalL, g_vPicassoLimbalR );
		float4 limbalShape = PicassoSide( g_vPicassoLimbalShapeL, g_vPicassoLimbalShapeR );
		float limbalWidth = drawn ? limbalShape.x : EyeLimbalWidth;
		float limbalSoft = drawn ? 0.005 + limbalShape.y * 0.12 : 0.06;
		float limbalEdge = 1 - limbalWidth + tissue.fibers * 0.025 * irisTexture;
		float limbalMask = limbalWidth > 0 ? smoothstep( limbalEdge - limbalSoft, limbalEdge + limbalSoft, radius ) : 0;
		float3 limbalColor = limbal.a > 0 ? SrgbGammaToLinear( limbal.rgb ) : baseIrisColor * 0.12;
		irisColor = lerp( irisColor, limbalColor, limbalMask * (limbal.a > 0 ? 1 : EyeLimbalStrength) );

		// The pupil is a black opening beneath the reflective cornea (Picasso: or its own colour)
		float4 pupil = PicassoSide( g_vPicassoPupilL, g_vPicassoPupilR );
		irisColor = lerp( irisColor, pupil.a > 0 ? SrgbGammaToLinear( pupil.rgb ) : 0, pupilMask );
		return irisColor;
	}

	float3 ScleraColor( float2 uv )
	{
		// Vascular tint grows toward the periphery relative to the iris, so mesh
		// fit does not leave smaller human eyes with an entirely featureless sclera.
		float radius = length( uv );
		float rednessStart = EyeIrisRadius() * 1.08;
		float redness = smoothstep( rednessStart, max( 0.34, rednessStart + 0.10 ), radius ) * EyeScleraRedness;
		float3 scleraColor = lerp( SrgbGammaToLinear( EyeScleraColor ), SrgbGammaToLinear( EyeScleraEdgeColor ), redness );
		float cloud = EyePolarNoise( uv * 33 + 211, 4096 ) - 0.5;
		float capillaries = EyePolarNoise( uv * 127 + cloud + 131, 4096 ) - 0.5;
		scleraColor *= 1 + cloud * float3( 0.08, 0.12, 0.15 ) + capillaries * 0.06;
		float veins = EyeVeins( uv ) + EyeVeins( float2( uv.y, -uv.x ) * 1.28 ) * 0.45;
		// Picasso: the white takes the chosen colour (tinted, keeping its shading; or painted solid), then the veins. With a
		// second colour (eye_white2, r18) it blends from the first at the iris's edge to the second at the eyeball's
		float4 sclera = PicassoSide( g_vPicassoEyeSclera, g_vPicassoScleraR );
		float4 misc = PicassoSide( g_vPicassoMiscL, g_vPicassoMiscR );
		float4 white2 = PicassoSide( g_vPicassoWhite2L, g_vPicassoWhite2R );
		float3 whiteColour = SrgbGammaToLinear( sclera.rgb );
		if ( white2.a > 0 ) whiteColour = lerp( whiteColour, SrgbGammaToLinear( white2.rgb ), smoothstep( EyeIrisRadius(), EyeUvRadius, radius ) );
		float3 tinted = scleraColor * whiteColour / SrgbGammaToLinear( EyeScleraColor );
		scleraColor = lerp( scleraColor, tinted, saturate( sclera.a ) );
		scleraColor = lerp( scleraColor, whiteColour, saturate( sclera.a ) * saturate( misc.y ) );
		float4 veinColor = PicassoSide( g_vPicassoVeinsL, g_vPicassoVeinsR );
		float3 vein = veinColor.a > 0 ? SrgbGammaToLinear( veinColor.rgb ) : SrgbGammaToLinear( EyeScleraEdgeColor ) * 0.65;
		// A painted white without a vein colour of its own shows no veins: it is exactly its colour (black stays black)
		float veinAmount = veins * (EyeVeinStrength + misc.x * 1.6);
		if ( veinColor.a <= 0 ) veinAmount *= 1 - saturate( sclera.a ) * saturate( misc.y );
		scleraColor = lerp( scleraColor, vein, saturate( veinAmount ) );
		return scleraColor;
	}

	// Filter the wet lobe by the normal variation across a pixel. The generic
	// cube-root roughness floor turns a small smooth cornea into a matte surface.
	// Adding slope variance retains highlights while still widening subpixel lobes.
	float EyeFilteredRoughness( float roughness, float3 normal )
	{
		float3 dx = ddx( normal );
		float3 dy = ddy( normal );
		float kernelRoughnessSquared = min( 0.5 * (dot( dx, dx ) + dot( dy, dy )), 0.18 );
		return sqrt( saturate( roughness * roughness + kernelRoughnessSquared ) );
	}

	// The generic directional receiver offset spans shadow-map texels, which can
	// exceed the eye's size and expose faceted bands. The eye already supplies a
	// small smooth-surface bias; do not add that coarse offset a second time.
	void ComputeEyeDirectLighting( inout LightingTerms_t lighting, FinalCombinerInput_t f, float3 receiverNormal )
	{
		// InitLightingTerms starts diffuse at white for unlit callers. Match the
		// standard direct-light path by clearing accumulators before adding lights.
		lighting.vDiffuse = 0;
		lighting.vSpecular = 0;
		lighting.vTransmissive = 0;

		if ( !LightmappedLight::UsesLightmaps() && !ProbeLight::UsesProbes() )
			ComputeDirectionalLight( f, float3( 0, 0, 0 ), lighting.vDiffuse, lighting.vSpecular, lighting.vTransmissive );

		if ( DirectionalLightDebug > 0 && g_DirectionalLightCascadeCount > 0 )
			lighting.vDiffuse += DirectionalLightShadow::GetDebugColor( f.vPositionWs );

		ClusterRange range = Cluster::Query( ClusterItemType_Light, f.vPositionSs );
		[loop]
		for ( uint item = 0; item < range.Count; item++ )
		{
			BinnedLight light = DynamicLightConstantByIndex( Cluster::LoadItem( range, item ) );
			ComputeDirectLightingForLight( f, receiverNormal, light, lighting.vDiffuse, lighting.vSpecular, lighting.vTransmissive );
		}
	}

	// The wrap model already uses the tissue normal for probes and lightmaps.
	// Correct the remaining diffuse sources without altering corneal reflections.
	void ApplyEyeIndirectDiffuse( inout LightingTerms_t lighting, FinalCombinerInput_t f )
	{
		bool hasDiffuseOverride = false;
		float4 ddgi = 0.0;

		if ( DDGI::IsEnabled() )
		{
			ddgi = DDGI::EvaluateVolumes( f.vPositionWs, f.vSSSNormalWs,
				CalculatePositionToCameraDirWs( f.vPositionWs ) );
			if ( ddgi.a >= 1.0 )
			{
				lighting.vIndirectDiffuse = ddgi.rgb;
				hasDiffuseOverride = true;
			}
		}

		if ( !hasDiffuseOverride && !LightmappedLight::UsesLightmaps() && !ProbeLight::UsesProbes() )
		{
			float3 diffuse = 0;
			float accumulated = 0;
			ClusterRange range = Cluster::Query( ClusterItemType_EnvMap, f.vPositionSs );

			for ( uint i = 0; i < range.Count; i++ )
			{
				uint index = Cluster::LoadItem( range, i );
				float3 localPosition = mul( float4( f.vPositionWs, 1 ), EnvMapWorldToLocal( index ) ).xyz;
				float feathering = EnvMapFeathering( index );
				float3 edgeDistance = min( localPosition - EnvMapBoxMins( index ), EnvMapBoxMaxs( index ) - localPosition );
				float distance = min( edgeDistance.x, min( edgeDistance.y, edgeDistance.z ) ) + 0.5;

				if ( distance + max( feathering, 0 ) < 0 )
					continue;

				float3 localNormal = mul( float4( f.vSSSNormalWs, 0 ), EnvMapWorldToLocal( index ) ).xyz;
				diffuse = lerp( diffuse, SampleEnvironmentMapLevel( localNormal, 1, index ), 1 - accumulated );
				accumulated += RemapValClamped( distance, min( -feathering, 0 ), max( -feathering, 0 ), 0, 1 );

				if ( accumulated >= 1 )
					break;
			}

			float3 ambient = lerp( 1.0, AmbientLightColor.rgb, AmbientLightColor.a );
			lighting.vIndirectDiffuse = ddgi.rgb + (1.0 - ddgi.a) * lerp( diffuse, ambient, AmbientLightColor.a );
			hasDiffuseOverride = true;
		}

		// Preserve the shared lighting function's probe-debug display on overridden diffuse.
		if ( hasDiffuseOverride && UsesBakedLightingFromProbe && g_bShowLPVVoxels )
			lighting.vIndirectDiffuse *= GetLightProbeUVWCheckerboard( f.vPositionWs );
	}

	// Nearby visible lids occlude the wet surface. A convex eyeball lies below
	// its own tangent plane, so it cannot shadow itself in this horizon test.
	// The transverse UV footprint supplies scale without extra material settings.
	float2 EyeContactVisibility( float3 position, float3 normal, float3 forward, float2 pixel, float2 uv )
	{
		float3 dx = ddx( position );
		float3 dy = ddy( position );
		float3 transverseX = dx - forward * dot( dx, forward );
		float3 transverseY = dy - forward * dot( dy, forward );
		float2 ux = ddx( uv );
		float2 uy = ddy( uv );
		float radius = EyeUvRadius * sqrt( (dot( transverseX, transverseX ) + dot( transverseY, transverseY ))
			/ max( dot( ux, ux ) + dot( uy, uy ), 0.00000001 ) );
		float range = max( radius * 1.6, 0.0001 );
		float worldPerPixel = max( length( dx ), length( dy ) );
		float pixelRadius = min( range / max( worldPerPixel, 0.0001 ), 320 );
		float horizonEnergy = 0;
		// Distribute radial samples between pixels instead of repeating four
		// distances everywhere. Fixed distances create bands parallel to the lids.
		float jitter = frac( 52.9829189 * frac( dot( floor( pixel ), float2( 0.06711056, 0.00583715 ) ) ) );

		[unroll]
		for ( int direction = 0; direction < 8; direction++ )
		{
			float angle = (direction + 0.5) * M_2PI / 8;
			float2 axis = float2( cos( angle ), sin( angle ) );
			float horizon = 0;
			[unroll]
			for ( int sampleIndex = 1; sampleIndex <= 4; sampleIndex++ )
			{
				float fraction = (sampleIndex - frac( jitter + direction * 0.618033989 )) / 4.0;
				float2 samplePixel = floor( pixel + axis * max( 1, pixelRadius * fraction * fraction ) ) + 0.5;
				float3 delta = Depth::GetWorldPosition( samplePixel ) - position;
				float distance = length( delta );
				float elevation = saturate( (dot( normal, delta ) - radius * 0.02) / max( distance, 0.001 ) );
				float falloff = 1 - smoothstep( range * 0.35, range, distance );
				float valid = all( samplePixel > 0 ) && all( samplePixel < g_vViewportSize );
				horizon = max( horizon, elevation * falloff * valid );
			}
			horizonEnergy += horizon * horizon;
		}

		// Average the four sample patterns in the pixel quad without additional
		// depth reads or a dependency on temporal antialiasing. This function stays
		// outside per-pixel branches so all four derivative lanes are available.
		float2 parity = fmod( floor( pixel ), 2 );
		horizonEnergy += ddx_fine( horizonEnergy ) * (0.5 - parity.x);
		horizonEnergy += ddy_fine( horizonEnergy ) * (0.5 - parity.y);
		// Emphasize a nearby lid even when the opposite directions are open.
		// This calibrated contact response is not a hemispherical visibility integral.
		float effectiveHorizon = sqrt( saturate( horizonEnergy / 8 ) );
		// Broad diffuse illumination is more occluded than the narrow wet reflection.
		return max( float2( 0.03, 0.12 ), pow( 1 - effectiveHorizon, float2( 3.5, 1.5 ) ) );
	}

	PS_OUTPUT MainPs( PS_INPUT i )
	{
		// Picasso: a hidden material draws nothing (before anything else, the diagnostic included)
		if ( g_flPicassoHidden > 0.5 ) discard;
		// Picasso: which eye this is (the iris colour reads it)
		PicassoEyeSide = sign( i.vEyeForwardWs.w );
		PicassoRight = PicassoEyeSide < 0 && g_vPicassoSideR.x > 0;
		// A still of one eyeball: the right eye isn't drawn
		if ( PicassoEyeSide < 0 && g_vPicassoHideR.x > 0 ) discard;
		float3 position = i.vPositionWithOffsetWs.xyz + g_vHighPrecisionLightingOffsetWs.xyz;
		// Only the eyeballs, when the skin wears this material too: what lies round the eye bones' centres
		float4 keepL = g_vPicassoKeepL;
		float4 keepR = g_vPicassoKeepR;
		if ( g_vPicassoKeepDebug.x > 0 )
		{
			PS_OUTPUT d = ( PS_OUTPUT )0;
			float reach = 2 * max( g_vPicassoKeepDebug.y, 0.001 );
			float3 shade = float3( 0.25, 0.5, 0.75 );
			if ( g_vPicassoKeepDebug.x < 1.5 ) shade = saturate( 0.5 + (position - keepL.xyz) / reach );
			else if ( g_vPicassoKeepDebug.x < 2.5 ) shade = saturate( 0.5 + (i.vEyeRightWs - g_vPicassoKeepDebugOs.xyz) / reach );
			d.vColor = float4( shade, abs( i.vEyeForwardWs.w ) > 2 ? 1 : 0.5 );
			return d;
		}
		if ( keepL.w > 0 || keepR.w > 0 )
		{
			float kept = (keepL.w > 0 && length( position - keepL.xyz ) < keepL.w) ? 1 : 0;
			kept += (keepR.w > 0 && length( position - keepR.xyz ) < keepR.w) ? 1 : 0;
			if ( kept < 0.5 ) discard;
		}
		PS_OUTPUT o = ( PS_OUTPUT )0;
		#if ( S_MODE_DEPTH && D_OPAQUE_FADE )
			OpaqueFadeDepth( i.vVertexColor.a, i.vPositionSs.xy );
		#endif

		float3 normal, tangentU, tangentV;
		EyeTangentFrame( i.vNormalWs.xyz, i.vTangentUWs.xyz, i.vTangentVWs.xyz, normal, tangentU, tangentV );
		float3 cameraToPosition = CalculateCameraToPositionDirWs( position );
		float hemisphere = dot( i.vNormalWs.xyz, i.vEyeForwardWs.xyz ) < 0 ? -1 : 1;
		float3x3 projectionRotation = EyeProjectionRotation();
		float3x3 projectionFrame = EyeProjectionFrame( i.vEyeForwardWs.xyz, i.vEyeRightWs, projectionRotation );
		float3 projection = EyeProjection( i.vTextureCoords.xy, hemisphere, projectionRotation );
		float2 uv = projection.xy;
		float irisRadius = EyeIrisRadius();
		float2 surfacePoint = uv / irisRadius;
		float surfaceRadius = length( surfacePoint );
		// Keep the opening fixed as the recessed pattern moves beneath it.
		// Sampling past the tissue edge uses the dark limbal colour, not sclera.
		float irisMask = EyeDisc( surfaceRadius - 1, EyeEdgeSoftness );
		// An orthographic projection also has a matching circle on the back of the eye.
		float projectionAA = max( fwidth( projection.z ), 0.0001 );
		float frontHemisphere = smoothstep( -projectionAA, projectionAA, projection.z );
		irisMask *= frontHemisphere;

		// Keep the added corneal curvature across the full iris. Taper only
		// outside its aperture: a stronger bump fading inside the iris can
		// reverse the optical normal gradient and duplicate a reflection.
		float cornealSlope = 0.3 * (1 - smoothstep( 1.0, 1.6, surfaceRadius ));
		float3 corneaNormal = normalize( normal + mul( float3( surfacePoint * cornealSlope, 0 ), projectionFrame ) );
		float roughness = EyeFilteredRoughness( lerp( EyeScleraRoughness, EyeCorneaRoughness, irisMask ), corneaNormal );

		// Depth is also the renderer's normal/roughness prepass. It must use
		// the same optical surface as Forward so AO and SSR see the wet eye.
		// Exit before tissue noise, scene-depth reads or lighting are evaluated.
		if ( DepthNormals::WantsDepthNormals() )
		{
			float opacity = 1;
			#if ( D_OPAQUE_FADE )
				opacity = OpaqueFade( i.vVertexColor.a, i.vPositionSs.xyzw );
			#endif
			o.vColor = DepthNormals::Output( corneaNormal, roughness, opacity );
			return o;
		}

		// Reflection and refraction share this same smooth optical surface.
		float3 refracted = refract( cameraToPosition, corneaNormal, 1 / EyeCorneaIor );
		float2 irisPoint = IrisParallaxPoint( projection, mul( projectionFrame, refracted ), irisRadius );
		// Picasso: a drawn design (eye_iris_mix.w) lies flat in the plane of the iris's rim, where the view ray (not
		// refracted) crosses it. The recessed, refracted iris point shifts with the viewing angle and magnifies, and the
		// cornea's bulge (the surface point) sits in front of the rim: seen off the eye's axis both put the pupil about
		// 8 to 10% of the radius off the disc's centre (r13 close-ups). In the rim's plane the drawing and the disc share
		// their centre from every angle, and at the rim the point is the surface point, so radius 1 is the visible edge.
		if ( PicassoSide( g_vPicassoIrisMixL, g_vPicassoIrisMixR ).w > 0 )
		{
			float3 viewRay = mul( projectionFrame, cameraToPosition );
			float rimHeight = sqrt( max( EyeUvRadius * EyeUvRadius - irisRadius * irisRadius, 0 ) );
			irisPoint = surfacePoint + viewRay.xy / max( -viewRay.z, 0.05 ) * max( projection.z - rimHeight, 0 ) / irisRadius;
		}
		// Picasso (r18): a design that covers the whole eye (Look.EyeCover, eye_limbal_shape.z) lies on the eyeball's
		// surface with its disc's edge (radius 1) at the eyeball's outline seen straight on, and takes the white's place:
		// its colours, gradient, layers and paths fill the white too. Lighting keeps the real iris (irisMask)
		float cover = PicassoSide( g_vPicassoIrisMixL, g_vPicassoIrisMixR ).w > 0 ? saturate( PicassoSide( g_vPicassoLimbalShapeL, g_vPicassoLimbalShapeR ).z ) : 0;
		irisPoint = lerp( irisPoint, uv / EyeUvRadius, cover );
		float drawnMask = lerp( irisMask, frontHemisphere, cover );
		float radius = length( irisPoint );
		// Keep the pupil crisp, with only pixel-footprint antialiasing.
		float pupilMask = PicassoPupilMask( irisPoint, radius );

		float footprint = max( length( ddx( irisPoint ) ), length( ddy( irisPoint ) ) );
		IrisTissue tissue = EvaluateIrisTissue( irisPoint, footprint );
		// The drawing's y runs up as you face the eye, its angles counter-clockwise (as the layers', see PicassoLayers)
		PicassoIrisXY = float2( irisPoint.x, -irisPoint.y );
		float3 irisColor = IrisColor( radius, pupilMask, tissue );
		float3 scleraColor = ScleraColor( uv );
		float3 albedo = lerp( scleraColor, irisColor, drawnMask );
		// Picasso: the shape layers, cut at the iris's edge (a drawn eye's irisPoint is the cornea's opening, see above),
		// or at the eyeball's when the design covers the eye
		albedo = PicassoLayers( albedo, irisPoint, drawnMask );
		albedo *= i.vVertexColor.rgb;

		// Shade the same bowl that the viewing ray intersects.
		float2 irisSlope = -2 * EyeIrisDepth * EyeIrisConcavity * irisPoint;
		float4 irisMix = PicassoSide( g_vPicassoIrisMixL, g_vPicassoIrisMixR );
		float relief = irisMix.w > 0 ? saturate( irisMix.z ) : 1;
		irisSlope += IrisReliefSlope( tissue.height, irisPoint ) * irisMask * (1 - pupilMask) * relief;
		float3 irisNormal = normalize( mul( float3( irisSlope, 1 ), projectionFrame ) );
		float diffuseWrap = EyeScleraDiffuseWrap * (1 - irisMask);

		// The shared wrap model supports separate diffuse and specular normals.
		// Evaluate lighting once: iris relief shades the tissue, while the cornea
		// stays smooth for reflections. Indirect diffuse also follows the tissue.
		FinalCombinerInput_t f = PS_InitFinalCombiner();
		// A small receiver bias prevents the faceted shadow mesh from shadowing
		// the smooth optical surface. This is local to the eye material.
		f.vPositionWs = position + normal * 0.03;
		f.vPositionWithOffsetWs = i.vPositionWithOffsetWs.xyz + normal * 0.03;
		f.vPositionSs = i.vPositionSs;
		f.vNormalWs = corneaNormal;
		f.vSSSNormalWs = normalize( lerp( normal, irisNormal, irisMask ) );
		f.vNormalTs = Vec3WsToTs( f.vSSSNormalWs, normal, tangentU, tangentV );
		f.vTangentUWs = tangentU;
		f.vTangentVWs = tangentV;
		f.vRoughness = roughness.xx;
		f.vAlbedo = albedo;
		f.vDiffuseColor = albedo;
		f.vTextureCoords = i.vTextureCoords.xy;
		f.vLightmapUV = i.vLightmapUV.xy;
		f.vSpecularColor = EyeCorneaReflectance.xxx;
		float diffuseExponent = lerp( 1.5, 1, irisMask );
		f.vSSSWrapParameters = float4( diffuseWrap, diffuseExponent, 1 / (1 + diffuseWrap),
			(1 + diffuseExponent) / (2 + 2 * diffuseWrap) );

		// Keep lighting calls outside per-pixel branches: shadow receivers use derivatives.
		LightingTerms_t lighting = InitLightingTerms();
		ComputeEyeDirectLighting( lighting, f, normal );
		// Use the tissue normal for blended DDGI, including partially covered lightmaps/probes.
		// Corneal reflections are evaluated separately below.
		FinalCombinerInput_t diffuseInput = f;
		diffuseInput.vNormalWs = f.vSSSNormalWs;
		CalculateIndirectLighting( lighting, diffuseInput );
		ApplyEyeIndirectDiffuse( lighting, f );
		// A wet dielectric reflects the environment's radiance. Rescaling its
		// reflection to the diffuse probe brightness erases the sky in sockets.
		float nDotV = saturate( dot( corneaNormal, -cameraToPosition ) );
		float3 reflectionFactor = CalcBRDFReflectionFactor( nDotV, f.vRoughness.x, f.vSpecularColor );
		lighting.vIndirectSpecular = EnvMap::From( position, i.vPositionSs, corneaNormal, f.vRoughness ) * reflectionFactor;
		// Picasso: how wet the cornea looks (as made unless Picasso's drawing is written)
		float gloss = PicassoSide( g_vPicassoShineL, g_vPicassoShineR ).w;
		gloss = PicassoSide( g_vPicassoIrisMixL, g_vPicassoIrisMixR ).w > 0 ? gloss : 1;
		lighting.vIndirectSpecular *= gloss;
		lighting.vSpecular *= gloss;
		// Preserve the renderer's dynamic reflection source and its confidence
		// when replacing the probe-normalized cubemap contribution.
		if ( DynamicReflections::IsEnabled() )
		{
			float4 reflection = DynamicReflections::Sample( i.vPositionSs.xy, sqrt( f.vRoughness.x ) );
			lighting.vIndirectSpecular = lerp( lighting.vIndirectSpecular, reflection.rgb * reflectionFactor, reflection.a );
		}

		// Real scene occlusion shades the socket without darkening toward the camera rim.
		float3 diffuseAO = CalculateDiffuseAmbientOcclusion( f, lighting );
		float3 specularAO = CalculateSpecularAmbientOcclusion( f, lighting );
		float2 contactVisibility = EyeContactVisibility( position, normal, normalize( i.vEyeForwardWs.xyz ), i.vPositionSs.xy, i.vTextureCoords.xy );
		// A local approximation to the warm light surviving the thin lid margin.
		// Keep the iris occlusion neutral and the exposed sclera unchanged.
		float3 contactColor = pow( contactVisibility.xxx, lerp( float3( 0.85, 1.0, 1.07 ), 1.0.xxx, irisMask ) );
		// Direct reflections already include visibility from their light's shadow.
		// Ambient socket occlusion belongs to the environment reflection only.
		o.vColor = float4( albedo * contactColor * (lighting.vDiffuse
			+ lighting.vIndirectDiffuse * diffuseAO)
			+ lighting.vSpecular + lighting.vIndirectSpecular * specularAO * contactVisibility.y, 1 );
		// Picasso: a painted white is its solid colour, unlit (with its veins): lighting, ambient occlusion and the wet
		// reflection lifted a black white to brown (r17, the Curse Mark eye). Only the iris keeps its lighting; the
		// cornea's catchlights below still draw on top
		float4 paintedWhite = PicassoSide( g_vPicassoEyeSclera, g_vPicassoScleraR );
		float paint = saturate( paintedWhite.a ) * saturate( PicassoSide( g_vPicassoMiscL, g_vPicassoMiscR ).y ) * (1 - drawnMask);
		o.vColor.rgb = lerp( o.vColor.rgb, scleraColor, paint );
		// Picasso: the iris glows (the pupil stays dark), on top of its lighting
		float4 glow = PicassoSide( g_vPicassoEyeGlow, g_vPicassoGlowR );
		o.vColor.rgb += SrgbGammaToLinear( glow.rgb ) * saturate( glow.a ) * PicassoEyeGlowScale
			* drawnMask * (1 - pupilMask * 0.85);
		// Picasso: the cornea's catchlight, a soft white spot on the iris
		float4 shine = PicassoSide( g_vPicassoShineL, g_vPicassoShineR );
		if ( shine.x > 0 )
		{
			float2 spot = 0.45 * float2( cos( shine.z ), sin( shine.z ) );
			float r = shine.x * 0.35;
			float highlight = 1 - smoothstep( r * 0.6, r, length( surfacePoint - spot ) );
			o.vColor.rgb += highlight * shine.y * 2 * frontHemisphere;
		}
		float4 shine2 = PicassoSide( g_vPicassoShine2L, g_vPicassoShine2R );
		if ( shine2.x > 0 )
		{
			float2 spot = 0.45 * float2( cos( shine2.z ), sin( shine2.z ) );
			float r = shine2.x * 0.35;
			float highlight = 1 - smoothstep( r * 0.6, r, length( surfacePoint - spot ) );
			o.vColor.rgb += highlight * shine2.y * 2 * frontHemisphere;
		}

		#if ( D_OPAQUE_FADE )
			o.vColor.a = OpaqueFade( i.vVertexColor.a, i.vPositionSs.xyzw );
		#endif

		f.flOpacity = o.vColor.a;
		return PS_FinalCombinerDoPostProcessing( f, lighting, o );
	}
}
