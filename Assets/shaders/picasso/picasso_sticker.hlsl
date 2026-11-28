// Picasso stickers: the materials CS:GO-style stickers are printed on, one function per block of the Houdini reference
// graph (/tmp/Stickers/houdini/stickers.hipnc, /mat/sticker_*; see Features/Stickers/CLAUDE.md "Houdini to HLSL"), with
// the same parameter names and defaults. Every function works on a StickerSurface: what the sticker is at a point
// (its print, how metal and rough, its shading normal, its glow) before it is laid over the surface beneath.
// Level of detail (D_PICASSO_LOD, declared by picasso_sticker.shader): 1 simplifies each material (paper and laminate
// bumps flat, one fibre octave, holo rings and lines without the star and sparkle cells, glitter without the twinkle,
// foil without the hammered dents, lenticular without ridges or grooves); 2 is the print alone (StickerPrint), and
// noise (worn patches) takes one octave.

#ifndef PICASSO_STICKER_HLSL
#define PICASSO_STICKER_HLSL

struct StickerSurface
{
	float3 Albedo;
	float Metalness;
	float Roughness;
	float3 Normal;
	float3 Emission;
	float Alpha;
};

// Sticker materials, as Features/Stickers/Core/PicassoStickerMaterials numbers them
#define STICKER_PAPER 0
#define STICKER_GLOSSY 1
#define STICKER_HOLO 2
#define STICKER_GLITTER 3
#define STICKER_GLITTER_HOLO 4
#define STICKER_FOIL 5
#define STICKER_GOLD 6
#define STICKER_LENTICULAR 7

// The light a sticker's view-dependent looks are worked out against when the lights themselves aren't to hand: a key
// from above and in front, pulled towards the eye the way a sticker is turned in the hand to catch the room light (the
// Houdini rig's K1)
#define StickerKeyDirection float3( 0.35, 0.25, 0.9 )

// ---- noise (sticker_noise_*)

float StickerHash12( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * 0.1031 );
	p3 += dot( p3, p3.yzx + 33.33 );
	return frac( ( p3.x + p3.y ) * p3.z );
}

float2 StickerHash22( float2 p )
{
	float3 p3 = frac( float3( p.xyx ) * float3( 0.1031, 0.1030, 0.0973 ) );
	p3 += dot( p3, p3.yzx + 33.33 );
	return frac( ( p3.xx + p3.yz ) * p3.zy );
}

float StickerValueNoise( float2 p )
{
	float2 cell = floor( p );
	float2 f = frac( p );
	f = f * f * ( 3.0 - 2.0 * f );
	float a = StickerHash12( cell );
	float b = StickerHash12( cell + float2( 1, 0 ) );
	float c = StickerHash12( cell + float2( 0, 1 ) );
	float d = StickerHash12( cell + float2( 1, 1 ) );
	return lerp( lerp( a, b, f.x ), lerp( c, d, f.x ), f.y );
}

float StickerFbm( float2 p )
{
#if ( D_PICASSO_LOD == 2 )
	return StickerValueNoise( p );
#else
	return StickerValueNoise( p ) * 0.55 + StickerValueNoise( p * 2.3 + 17.0 ) * 0.3 + StickerValueNoise( p * 5.1 + 31.0 ) * 0.15;
#endif
}

// ---- rainbow (sticker_rainbow): a hue round the wheel (0 to 1, wrapping) at a saturation, full brightness

float3 StickerRainbow( float hue, float saturation )
{
	float3 rgb = saturate( abs( frac( hue + float3( 1.0, 2.0 / 3.0, 1.0 / 3.0 ) ) * 6.0 - 3.0 ) - 1.0 );
	return lerp( float3( 1, 1, 1 ), rgb, saturation );
}

// ---- holo hue (sticker_holo_hue): the colour a grating of lines `spacing` nm apart, running across `gratingDir`,
// throws towards the eye for light from `toLight` sweeps round the wheel as (sin out + sin in) changes: one turn per
// 900 nm of path difference, so the bands move as the sticker turns

float StickerHoloHue( float3 toEye, float3 toLight, float3 gratingDir, float spacing )
{
	return ( dot( toLight, gratingDir ) + dot( toEye, gratingDir ) ) * spacing / 900.0;
}

float StickerMod( float x, float y )
{
	return x - y * floor( x / y );
}

// A star of n points, radius r, its sides bent in by m (2 a polygon, n the thinnest): Quilez's signed distance
float StickerStarDistance( float2 p, float r, float n, float m )
{
	float an = 3.14159265 / n;
	float en = 3.14159265 / m;
	float2 acs = float2( cos( an ), sin( an ) );
	float2 ecs = float2( cos( en ), sin( en ) );
	float bn = StickerMod( atan2( p.x, p.y ), 2.0 * an ) - an;
	p = length( p ) * float2( cos( bn ), abs( sin( bn ) ) );
	p -= r * acs;
	p += ecs * clamp( -dot( p, ecs ), 0.0, r * acs.y / ecs.y );
	return length( p ) * sign( p.x );
}

// ---- holo pattern (sticker_holo_pattern): the holographic film's pattern: rings of grating round the middle (the
// rainbow sweeps round them), a band of diagonal lines, and a star or a four-point sparkle in each cell of a jittered
// grid, each with its grating turned its own way. Returns the grating's direction in the sticker's plane (x across,
// y up), its line spacing in nm, and how much the place pops (1 stars and sparkles, 0.65 lines, 0.35 rings)

float4 StickerHoloPattern( float2 uv, float scale, float seed )
{
	float2 c = float2( uv.x - 0.5, 0.5 - uv.y );
	float r = length( c ) + 1e-6;
	float2 dir = c / r;
	float spacing = 1400.0 + 500.0 * frac( r * 9.0 * scale );
	float pop = 0.35;
	if ( frac( dot( c, float2( 0.857, 0.514 ) ) * 14.0 * scale ) < 0.18 )
	{
		dir = float2( -0.514, 0.857 );
		spacing = 1600.0;
		pop = 0.65;
	}

#if ( D_PICASSO_LOD == 0 )
	float2 p = uv * 5.0 * scale;
	float2 cell = floor( p );
	[unroll]
	for ( int y = -1; y <= 1; y++ )
	{
		[unroll]
		for ( int x = -1; x <= 1; x++ )
		{
			float2 at = cell + float2( x, y );
			float2 local = p - ( at + 0.15 + StickerHash22( at + seed ) * 0.7 );
			float kind = StickerHash12( at + 3.1 + seed );
			float turn = StickerHash12( at + 7.7 + seed ) * 6.2831853;
			float size = 0.18 + 0.24 * StickerHash12( at + 1.9 + seed );
			float ct = cos( turn );
			float st = sin( turn );
			float2 q = float2( local.x * ct - local.y * st, -( local.x * st + local.y * ct ) );
			float d = kind < 0.45 ? StickerStarDistance( q, size, 5.0, 3.2 ) : StickerStarDistance( q, size * 1.2, 4.0, 3.7 );
			if ( d < 0.0 )
			{
				dir = float2( cos( turn * 1.7 ), sin( turn * 1.7 ) );
				spacing = 1250.0 + 750.0 * kind;
				pop = 1.0;
			}
		}
	}
#endif

	return float4( dir, spacing, pop );
}

// ---- glitter flakes (sticker_glitter_flakes): one flake per cell of a jittered grid; returns the flake's tilt (x, y in
// the sticker's plane), how much of the cell it covers here (z) and its own random number (w)

float4 StickerFlake( float2 uv, float density, float seed )
{
	float cells = lerp( 60.0, 220.0, density );
	float2 p = uv * cells;
	float2 cell = floor( p );
	float2 h = StickerHash22( cell + seed );
	float2 centre = 0.2 + h * 0.6;
	float r = length( frac( p ) - centre );
	float size = lerp( 0.28, 0.45, StickerHash12( cell + 11.0 + seed ) );
	float covered = 1.0 - smoothstep( size * 0.8, size, r );
	float2 tilt = ( StickerHash22( cell + 23.0 + seed ) - 0.5 ) * 1.1;
	return float4( tilt, covered, StickerHash12( cell + 37.0 + seed ) );
}

// ---- the materials (sticker_paper, sticker_glossy, sticker_holo, sticker_glitter, sticker_glitter_holo, sticker_foil,
// sticker_gold, sticker_lenticular). `print` is the ink (linear), `foil` where the material shows (0 ink only, 1 all
// material), `frame` the sticker's world frame (x across, y up, z out of it), toEye and toLight in world space

struct StickerFrame
{
	float3 Across;
	float3 Up;
	float3 Out;
};

float3 StickerTilted( StickerFrame frame, float2 tilt )
{
	return normalize( frame.Out + frame.Across * tilt.x + frame.Up * tilt.y );
}

StickerSurface StickerPaper( float3 print, float2 uv, StickerFrame frame, float seed )
{
	StickerSurface s;
	// Paper fibre: a faint mottle and short fibres across it, in the ink and the bumps
#if ( D_PICASSO_LOD >= 1 )
	float fibre = StickerFbm( uv * float2( 140.0, 420.0 ) + seed );
	s.Normal = frame.Out;
#else
	float fibre = StickerFbm( uv * float2( 140.0, 420.0 ) + seed ) * 0.6 + StickerFbm( uv * 260.0 + seed ) * 0.4;
	s.Normal = StickerTilted( frame, ( float2( StickerValueNoise( uv * 300.0 ), StickerValueNoise( uv * 300.0 + 9.0 ) ) - 0.5 ) * 0.08 );
#endif
	s.Albedo = print * ( 0.95 + 0.07 * fibre );
	s.Metalness = 0.0;
	s.Roughness = 0.78 + 0.1 * fibre;
	s.Emission = 0.0;
	s.Alpha = 1.0;
	return s;
}

StickerSurface StickerGlossy( float3 print, float2 uv, StickerFrame frame, float seed )
{
	StickerSurface s;
	s.Albedo = print;
	s.Metalness = 0.0;
	// A clear coat: smooth, with the faint orange peel of a laminate
	s.Roughness = 0.07;
#if ( D_PICASSO_LOD >= 1 )
	s.Normal = frame.Out;
#else
	s.Normal = StickerTilted( frame, ( float2( StickerValueNoise( uv * 90.0 + seed ), StickerValueNoise( uv * 90.0 + 4.0 + seed ) ) - 0.5 ) * 0.025 );
#endif
	s.Emission = 0.0;
	s.Alpha = 1.0;
	return s;
}

StickerSurface StickerHolo( float3 print, float foil, float2 uv, StickerFrame frame, float3 toEye, float3 toLight, float strength, float pattern, float seed )
{
	StickerSurface s;
	float4 grating = StickerHoloPattern( uv, pattern, seed );
	float3 gratingDir = normalize( frame.Across * grating.x + frame.Up * grating.y );
	float3 rainbow = StickerRainbow( StickerHoloHue( toEye, toLight, gratingDir, grating.z ), 0.9 );
	// The foil under the film is bright metal; the ink over it is transparent colour, so the rainbow shows through
	// light ink and is darkened by dark ink. Stars and sparkles pop most, then the lines, then the rings
	float pop = ( 0.55 + 0.45 * grating.w ) * strength;
	float3 film = lerp( float3( 0.86, 0.87, 0.9 ), rainbow, 0.85 * pop );
	float3 inked = lerp( float3( 1, 1, 1 ), print, 0.35 );
	s.Albedo = lerp( print, film * inked, foil );
	s.Metalness = foil;
	s.Roughness = lerp( 0.35, 0.08, foil );
	s.Normal = frame.Out;
	// The colours stay readable away from the lights, as the film catches every light in the room
	s.Emission = rainbow * inked * foil * pop * 0.3;
	s.Alpha = 1.0;
	return s;
}

StickerSurface StickerGlitter( float3 print, float foil, float2 uv, StickerFrame frame, float3 toEye, float3 toLight, float strength, float density, float seed, bool holo )
{
	StickerSurface s;
	float4 flake = StickerFlake( uv, density, seed );
	float3 normal = StickerTilted( frame, flake.xy );
	float3 halfway = normalize( toEye + toLight );
	// A flake flashes when it turns its face between the light and the eye: tight, so only a few at a time
	float glint = pow( saturate( dot( normal, halfway ) ), 90.0 ) * flake.z;
	float3 flakeColour = print;
	if ( holo )
	{
		// Each flake is a speck of holographic film: its own hue, sweeping as the flake turns against the eye and key
		float3 gratingDir = normalize( frame.Across * flake.x + frame.Up * flake.y + 1e-5 );
		float hue = flake.w * 3.0 + dot( toEye, gratingDir ) * 1.5 + dot( toLight, gratingDir );
		float3 rgb = StickerRainbow( hue, 0.95 );
		flakeColour = lerp( rgb, rgb * print, 0.15 );
	}

	float3 base = print * 0.75;
	s.Albedo = lerp( print, lerp( base, flakeColour, flake.z ), foil );
	s.Metalness = foil * lerp( 0.5, 1.0, flake.z );
	s.Roughness = lerp( 0.45, lerp( 0.42, 0.12, flake.z ), foil );
	s.Normal = normalize( lerp( frame.Out, normal, foil * flake.z ) );
	// Twinkle: a glint seen against a little light of its own, so glitter sparkles in the shade too
#if ( D_PICASSO_LOD >= 1 )
	float twinkle = 0.0;
#else
	float twinkle = pow( frac( flake.w * 13.7 + dot( toEye, frame.Across + frame.Up ) * 3.0 ), 24.0 );
#endif
	s.Emission = flakeColour * foil * strength * ( glint * 6.0 + twinkle * 0.9 * flake.z );
	s.Alpha = 1.0;
	return s;
}

// Foil: brushed streaks along the sticker and soft hammered dents (`hammer` 0 brushed only, 1 fully hammered); the
// print tints the metal by `tintBy`
StickerSurface StickerFoil( float3 print, float foil, float2 uv, StickerFrame frame, float3 toEye, float3 toLight, float strength, float pattern, float seed, float3 metal, float hammer, float tintBy )
{
	StickerSurface s;
	float streak = StickerValueNoise( float2( uv.y * 900.0 * pattern, uv.x * 6.0 ) + seed );
#if ( D_PICASSO_LOD >= 1 )
	float2 dent = 0.0;
#else
	float2 dentCell = uv * 18.0 * pattern;
	float2 dent = float2( StickerValueNoise( dentCell + seed ), StickerValueNoise( dentCell + 7.0 + seed ) ) - 0.5;
#endif
	float3 normal = StickerTilted( frame, dent * 0.22 * strength * hammer + float2( 0.0, ( streak - 0.5 ) * 0.06 ) );
	s.Albedo = lerp( print, metal * lerp( float3( 1, 1, 1 ), print, tintBy ) * ( 0.9 + 0.1 * streak ), foil );
	s.Metalness = foil;
	s.Roughness = lerp( 0.4, 0.14 + 0.1 * streak, foil );
	s.Normal = normalize( lerp( frame.Out, normal, foil ) );
	// A brushed sheen: a long highlight across the streaks where the light falls
	float3 halfway = normalize( toEye + toLight );
	float sheen = pow( 1.0 - abs( dot( halfway, frame.Up ) ), 12.0 ) * streak;
	s.Emission = metal * print * foil * strength * sheen * 0.12;
	s.Alpha = 1.0;
	return s;
}

StickerSurface StickerLenticular( float3 front, float3 back, float2 uv, StickerFrame frame, float3 toEye, float seed )
{
	StickerSurface s;
	// Ridged lenses across the sticker: each shows a strip of one image or the other by the angle it is seen from
	float lean = dot( toEye, frame.Across );
#if ( D_PICASSO_LOD >= 1 )
	// Reduced: the whole sticker flips at once, with no ridges or grooves
	s.Albedo = lerp( front, back, smoothstep( -0.06, 0.06, lean ) );
	s.Normal = frame.Out;
#else
	float lenses = 70.0;
	float phase = frac( uv.x * lenses );
	float pick = smoothstep( -0.06, 0.06, lean + ( phase - 0.5 ) * 0.08 );
	// The grooves between lenses print a little darker, so the ridges read up close
	s.Albedo = lerp( front, back, pick ) * ( 1.0 - 0.18 * pow( abs( phase * 2.0 - 1.0 ), 4.0 ) );
	// Each lens is a little cylinder: its normal leans across it, so the ridges catch the light
	s.Normal = normalize( frame.Out + frame.Across * ( phase - 0.5 ) * 0.5 );
#endif
	s.Metalness = 0.0;
	s.Roughness = 0.12;
	s.Emission = 0.0;
	s.Alpha = 1.0;
	return s;
}

// ---- the print alone (the lowest level of detail): flat, half rough, whatever it is printed on

StickerSurface StickerPrint( float3 print, StickerFrame frame )
{
	StickerSurface s;
	s.Albedo = print;
	s.Metalness = 0.0;
	s.Roughness = 0.6;
	s.Normal = frame.Out;
	s.Emission = 0.0;
	s.Alpha = 1.0;
	return s;
}

// ---- the cut edge (sticker_edge): a die-cut edge has a thin bevel that catches the light; `inside` is how far in from
// the outline (sticker units), `gradient` points out of the sticker in its plane

float StickerEdge( float inside, float width )
{
	return 1.0 - smoothstep( 0.0, width, inside );
}

// ---- wear (sticker_wear): CS:GO's scrape: patches of the print go first, then the sticker itself from its edges;
// 1 kept, 0 scraped through

float StickerWear( float2 uv, float inside, float wear, float seed )
{
	if ( wear <= 0.0 ) return 1.0;
	float patches = StickerFbm( uv * 6.0 + seed * 3.1 );
	float scratches = StickerValueNoise( float2( ( uv.x + uv.y * 0.3 ) * 220.0, uv.y * 3.0 ) + seed );
	float edgeFirst = saturate( inside / 0.25 );
	float keep = patches * 0.75 + edgeFirst * 0.35 + scratches * 0.12;
	return smoothstep( wear * 1.05 - 0.04, wear * 1.05 + 0.04, keep );
}

// ---- the border light (sticker_border_run): a bright spot running round the border; `around` 0 to 1 round the
// middle, `phase` where the spot is now

float StickerBorderRun( float around, float phase )
{
	float d = abs( frac( around - phase + 0.5 ) - 0.5 );
	return exp( -d * d * 900.0 ) + exp( -d * d * 60.0 ) * 0.25;
}

#endif
