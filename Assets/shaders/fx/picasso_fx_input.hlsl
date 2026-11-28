// The vertex every Picasso fx billboard shader reads. PicassoFxShaderRenderer makes these once (six a record, two
// triangles) and writes each frame only the records they point at (picasso_fx_vs.hlsl, FxRecords): a script-made
// Sandbox.Vertex costs heap memory every time, a record nothing. Positions are world inches from the records: the
// object's transform is ignored (the renderer moves and scales its model only to place the culling box).
//   TEXCOORD0  xy the corner (-1..1); a ribbon: x the side (-1 or 1)
//   TEXCOORD1  x the record this vertex belongs to, y the other end's record (a ribbon segment; the same for a quad)
//   POSITION, COLOR0, NORMAL, TANGENT  unused (filled from the record by FxFetch)
float3 vCentreWs : POSITION < Semantic( PosXyz ); >;
float4 vColor : COLOR0 < Semantic( Color ); >;
float3 vVelocityWs : NORMAL < Semantic( OptionallyCompressedTangentFrame ); >;
float4 vCorner : TEXCOORD0 < Semantic( LowPrecisionUv ); >;
float4 vLife : TEXCOORD1 < Semantic( LowPrecisionUv1 ); >;
float4 vExtra : TANGENT < Semantic( TangentU_SignV ); >;
