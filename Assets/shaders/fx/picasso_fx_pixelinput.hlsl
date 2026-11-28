// What the Picasso fx billboard shaders pass from vertex to pixel, besides common/pixelinput.hlsl's (whose
// vTextureCoords carry xy the texture's uv and zw the corner, -1..1).
#include "common/pixelinput.hlsl"

// x age (0..1), y seed (0..1), z half the size in inches, w the speed across the screen (inches a second)
float4 vLife : TEXCOORD8;
// The quad's right and up in the world (rotated with the particle): a normal map's x and y
float3 vRightWs : TEXCOORD9;
float3 vUpWs : TEXCOORD10;
