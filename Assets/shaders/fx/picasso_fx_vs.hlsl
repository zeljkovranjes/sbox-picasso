// The Picasso fx billboard shaders' vertex side: each vertex reads its particle's record (FxFetch) and is pushed out
// from the centre here, facing the camera (FxBillboard), along its motion (FxStreak) or across a ribbon (FxRibbon).
// Building the quads on the GPU keeps the drawer's per-frame work to writing one record a particle.
#ifndef PICASSO_FX_VS_HLSL
#define PICASSO_FX_VS_HLSL

// Four float4s a record (PicassoFxShaderRenderer writes them each frame):
//   0  centre xyz (a ribbon: its point on the centre line), w half the size (a ribbon: half the width), inches
//   1  velocity xyz, inches a second (a ribbon: the direction along it), w roll in radians (a ribbon: how far along)
//   2  tint rgba (sRGB)
//   3  x age (0 born .. 1 gone), y seed (0..1), w 1 while drawn
StructuredBuffer<float4> g_FxRecords < Attribute( "FxRecords" ); >;

// Fills the vertex from its record; false when the record (or a ribbon segment's other end) isn't drawn this frame
bool FxFetch( inout VertexInput v, bool bRibbon )
{
	uint nRecord = (uint)( v.vLife.x + 0.5 ) * 4;
	uint nOther = (uint)( v.vLife.y + 0.5 ) * 4;
	float4 vA = g_FxRecords[ nRecord ];
	float4 vB = g_FxRecords[ nRecord + 1 ];
	float4 vC = g_FxRecords[ nRecord + 2 ];
	float4 vD = g_FxRecords[ nRecord + 3 ];
	float flOther = g_FxRecords[ nOther + 3 ].w;
	v.vCentreWs = vA.xyz;
	v.vVelocityWs = vB.xyz;
	v.vColor = saturate( vC );
	v.vCorner = bRibbon ? float4( v.vCorner.x, vB.w, vA.w, 0.0 ) : float4( v.vCorner.xy, vA.w, vB.w );
	v.vLife = float4( vD.x, vD.y, 0.0, 0.0 );
	return vD.w > 0.5 && flOther > 0.5;
}

PixelInput FxFinish( VertexInput v, float3 vPositionWs, float2 vUv, float3 vRight, float3 vUp, float flSpeed )
{
	PixelInput o;
	o.vPositionWs = vPositionWs - g_vHighPrecisionLightingOffsetWs.xyz;
	o.vPositionPs = Position3WsToPs( vPositionWs );
	o.vNormalWs = -g_vCameraDirWs;
	o.vTextureCoords = float4( vUv, v.vCorner.xy );
	o.vVertexColor = float4( SrgbGammaToLinear( v.vColor.rgb ), v.vColor.a );
	o.vLightmapUV = float2( 0.0, 0.0 );
	#if ( PS_INPUT_HAS_TANGENT_BASIS )
		o.vTangentUWs = vRight;
		o.vTangentVWs = vUp;
	#endif
	#if ( S_USE_PER_VERTEX_CURVATURE )
		o.flSSSCurvature = 0.0;
	#endif
	o.vLife = float4( v.vLife.xy, v.vCorner.z, flSpeed );
	o.vRightWs = vRight;
	o.vUpWs = vUp;
	return o;
}

// A record not drawn: every vertex behind the near plane, so its triangles are clipped away
PixelInput FxHide( PixelInput o, bool bShown )
{
	if ( !bShown ) o.vPositionPs = float4( 0.0, 0.0, -1.0, 1.0 );
	return o;
}

// The camera's right (s&box: x forward, y left, z up)
float3 FxCameraRight()
{
	return normalize( cross( g_vCameraDirWs, g_vCameraUpDirWs ) );
}

// A square facing the camera's plane, turned by the particle's roll (not when the shader defines FX_UPRIGHT before
// including this: a flame rises, whatever roll its sprite was given)
PixelInput FxBillboard( VertexInput v )
{
	bool bShown = FxFetch( v, false );
	#if defined( FX_UPRIGHT )
		v.vCorner.w = 0.0;
	#endif
	float3 vCamRight = FxCameraRight();
	float3 vCamUp = g_vCameraUpDirWs;
	float s, c;
	sincos( v.vCorner.w, s, c );
	float3 vRight = vCamRight * c + vCamUp * s;
	float3 vUp = vCamUp * c - vCamRight * s;
	float3 vPositionWs = v.vCentreWs + ( v.vCorner.x * vRight + v.vCorner.y * vUp ) * v.vCorner.z;
	float2 vUv = float2( v.vCorner.x * 0.5 + 0.5, 0.5 - v.vCorner.y * 0.5 );
	float3 vAcross = v.vVelocityWs - g_vCameraDirWs * dot( v.vVelocityWs, g_vCameraDirWs );
	return FxHide( FxFinish( v, vPositionWs, vUv, vRight, vUp, length( vAcross ) ), bShown );
}

// A streak along the particle's motion across the screen: its head (u = 1) at the particle, its tail
// flStretchSeconds of travel behind, flWidth of the size thick. A still particle is a short streak lying right.
PixelInput FxStreak( VertexInput v, float flStretchSeconds, float flWidth )
{
	bool bShown = FxFetch( v, false );
	float3 vAcross = v.vVelocityWs - g_vCameraDirWs * dot( v.vVelocityWs, g_vCameraDirWs );
	float flSpeed = length( vAcross );
	float3 vAlong = flSpeed > 0.001 ? vAcross / flSpeed : FxCameraRight();
	float3 vSide = normalize( cross( vAlong, g_vCameraDirWs ) );
	float flSize = v.vCorner.z;
	float flLength = flSize * 2.0 + flSpeed * flStretchSeconds;
	float flAlong = v.vCorner.x * 0.5 + 0.5;
	float3 vPositionWs = v.vCentreWs + vAlong * ( flSize - ( 1.0 - flAlong ) * flLength ) + vSide * v.vCorner.y * flSize * flWidth;
	float2 vUv = float2( flAlong, 0.5 - v.vCorner.y * 0.5 );
	return FxHide( FxFinish( v, vPositionWs, vUv, vAlong, vSide, flSpeed ), bShown );
}

// A ribbon's edge vertex: its centre-line point pushed sideways (corner x, -1 or 1) by its half width, turned to
// face the camera round the ribbon's direction. u is how far along (corner y), v across. Faced by the camera's view
// direction, as FxStreak is: facing by the way from each point to g_vCameraPositionWs drew almost nothing (only the
// stretches lying level, 2026-11-28; a test strip ring drew whole by the view direction).
PixelInput FxRibbon( VertexInput v )
{
	bool bShown = FxFetch( v, true );
	float flLength = length( v.vVelocityWs );
	float3 vAlong = flLength > 0.0001 ? v.vVelocityWs / flLength : g_vCameraUpDirWs;
	float3 vSide = cross( vAlong, g_vCameraDirWs );
	float flSide = length( vSide );
	vSide = flSide > 0.0001 ? vSide / flSide : FxCameraRight();
	float3 vPositionWs = v.vCentreWs + vSide * v.vCorner.x * v.vCorner.z;
	float2 vUv = float2( v.vCorner.y, 0.5 - v.vCorner.x * 0.5 );
	return FxHide( FxFinish( v, vPositionWs, vUv, vAlong, vSide, 0.0 ), bShown );
}

#endif
