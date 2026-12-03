# Shaders: sources and licences

Every shader shipped in `Assets/shaders`, where its code comes from and under what licence. Only permissive licences
(MIT, BSD, zlib, Apache-2.0, CC0, public domain) are used; nothing under a non-commercial licence (CC BY-NC or
CC BY-NC-SA, the Shadertoy default) and no code without a licence. Techniques from papers and talks are credited
where the code follows them; the code itself is written for Picasso.

## Third-party code

| Used in | Source | Author | Licence |
|---|---|---|---|
| `postfx/picasso_postfx_grade.shader` (`Sharpened`) | AMD FidelityFX Contrast Adaptive Sharpening (CAS), `ffx_cas.h`, `CasFilter` no-scaling path: <https://github.com/GPUOpen-Effects/FidelityFX-CAS> | Timothy Lottes, Advanced Micro Devices, Inc. | MIT (notice below) |
| `postfx/picasso_postfx_common.hlsl` (`PostHash12`, `PostHash22`), `picasso/picasso_finish.shader` (`FinishHash`) | "Hash without Sine", hash12 and hash22: <https://www.shadertoy.com/view/4djSRW> | David Hoskins | MIT (notice below, as stated in the shader) |
| `postfx/picasso_postfx_style.shader` (style 5, Retro TV: gaussian scanlines `hardScan -8`, horizontal `hardPix -3`, aperture-grille mask 0.5/1.5, screen warp) | "PUBLIC DOMAIN CRT STYLED SCAN-LINE SHADER", `crt-lottes.glsl`: <https://github.com/libretro/glsl-shaders/blob/master/crt/shaders/crt-lottes.glsl> | Timothy Lottes | Public domain |
| `picasso/picasso_eye.shader` (all but its three Picasso controls: eye_sclera, eye_glow, eye_seed) | The procedural citizen eye, `citizen_eye.shader`, in s&box's citizen addon: <https://github.com/Facepunch/sbox-public/blob/master/game/addons/citizen/Assets/shaders/citizen_eye.shader> | Facepunch Studios Ltd | MIT (notice below) |

## Techniques followed (no code copied)

| Used in | Technique | Credit |
|---|---|---|
| `fx/picasso_fx_billow.shader` | Two-phase flow-map distortion (cross-faded phases half a cycle apart) | Alex Vlachos, "Water Flow in Portal 2", SIGGRAPH 2010 (Valve) |
| `postfx/picasso_postfx_style.shader` (style 2, Oil paint) | Four-quadrant Kuwahara filter | M. Kuwahara et al., "Processing of RI-angiocardiographic images", 1976 |
| `postfx/picasso_postfx_style.shader` (styles 1 and 3) | Sobel edge operator | Irwin Sobel and Gary Feldman, 1968 |
| `postfx/picasso_postfx_style.shader` (style 4, Pixel art) | 4 × 4 ordered dither matrix | Bryce Bayer, 1973 |
| `postfx/picasso_postfx_style.shader` (style 9, Miniature) | Golden-angle (Vogel) spiral disc sampling | Helmut Vogel, 1979 |
| `fx/picasso_fx_colour.hlsl` (`FxHueTurn`), `picasso/picasso_finish.shader` (`FinishHueTurn`) | Hue rotation as a rotation about the grey axis | Rodrigues' rotation formula |
| `picasso/picasso_finish.shader` (`FinishFilmColour`) | Two-beam thin-film interference (colour of a film by its thickness and the viewing angle) | Textbook optics (e.g. Hecht, *Optics*, thin-film interference) |
| `picasso/picasso_finish.shader` (Hex layer) | Hexagonal grid by the nearer of two offset rectangular lattices | Common technique, written for Picasso |

## Original Picasso shaders

Written for Picasso; their textures (`Assets/textures/fx`) were made in Houdini for Picasso.

| Shader | What it is |
|---|---|
| `postfx/picasso_postfx_grade.shader` (all but `Sharpened`) | The look's colour grade, lens and film pass |
| `postfx/picasso_postfx_style.shader` (all but the Retro TV parts above) | The look's picture styles |
| `postfx/picasso_postfx_common.hlsl` (all but the hashes) | Their shared taps |
| `fx/picasso_fx_billow.shader` | High-quality smoke |
| `fx/picasso_fx_blaze.shader` | High-quality fire |
| `fx/picasso_fx_plasma.shader` | Plasma orbs |
| `fx/picasso_fx_electric.shader` | Electric arcs |
| `fx/picasso_fx_aurora.shader` | High-quality ribbons |
| `fx/picasso_fx_colour.hlsl` | Colour helpers for the five above |
| `picasso/picasso_finish.shader` (all but `FinishHash`, credited above) | The finish editor's material: metal, roughness, iridescence, holographic foil, layers and their motion |
| `fx/picasso_fx_soft.shader`, `fx/picasso_fx_litsmoke.shader`, `fx/picasso_fx_dissolve.shader`, `fx/picasso_fx_sparks.shader`, `fx/picasso_fx_ribbon.shader`, `fx/picasso_fx_rim.shader`, `fx/picasso_fx_glitter.shader`, `fx/picasso_fx_fire.shader`, `fx/picasso_fx_heat.shader`, `fx/picasso_fx_flag.shader`, `fx/picasso_fx_line.shader`, `fx/picasso_fx_overlay.shader` and their includes `fx/picasso_fx_input.hlsl`, `fx/picasso_fx_pixelinput.hlsl`, `fx/picasso_fx_vs.hlsl`, `fx/picasso_fx_ps.hlsl` | The stock effect shaders |
| `picasso/picasso_paint.shader`, `picasso/picasso_sticker.shader` (+ `picasso_sticker.hlsl`), `picasso/picasso_model_transition.shader`, `picasso/picasso_studio_floor.shader`, `picasso/picasso_studio_backdrop.shader` (+ `picasso_studio.hlsl`) | Paint, stickers, the model switch and the menu studio |

All of them build on s&box's own shader library (`common/*.hlsl`, `postprocess/*.hlsl`), which ships with the engine
and is not part of this addon.

## Licence notices

### AMD FidelityFX CAS (MIT)

```
Copyright (c) 2020 Advanced Micro Devices, Inc. All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```

### Hash without Sine (MIT)

```
Copyright (c) 2014 David Hoskins.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### CRT shader by Timothy Lottes (public domain)

The source file opens with "PUBLIC DOMAIN CRT STYLED SCAN-LINE SHADER by Timothy Lottes"; no notice is required.

### Facepunch s&box citizen eye (MIT)

```
Copyright (c) 2025 Facepunch Studios Ltd

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
