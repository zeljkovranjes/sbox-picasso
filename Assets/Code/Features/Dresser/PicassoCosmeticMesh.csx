/// <summary>
/// A cosmetic model's own triangles (its most detailed level only), each knowing which part (material) it belongs to:
/// what finds the part under the mouse on the item, so you can pick a part by clicking it. Read from the model's mesh
/// information (each draw call's index count and material), in the model's own space: GetVertices and GetIndices are
/// that level's meshes one after another, a mesh's draw calls follow one another in the indices (their StartIndex isn't
/// always set), and indices count from the mesh's first vertex. Made once per model.
/// </summary>
public sealed class PicassoCosmeticMesh
{
	List<Vector3> _corners = new List<Vector3>();
	List<string> _parts = new List<string>();

	public PicassoCosmeticMesh( Model model )
	{
		var vertices = model.GetVertices();
		var indices = model.GetIndices();
		var vertexStart = 0;
		var indexStart = 0;
		foreach ( var mesh in model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;

			var first = indexStart;
			foreach ( var call in mesh.DrawCalls )
			{
				var part = call.Material is not null ? call.Material.ResourceName : "";
				var end = Math.Min( first + call.Indices, indices.Length ) - 2;
				for ( int i = first; i < end; i += 3 )
				{
					var a = vertexStart + (int)indices[i];
					var b = vertexStart + (int)indices[i + 1];
					var c = vertexStart + (int)indices[i + 2];
					if ( a >= vertices.Length || b >= vertices.Length || c >= vertices.Length ) continue;

					_corners.Add( vertices[a].Position );
					_corners.Add( vertices[b].Position );
					_corners.Add( vertices[c].Position );
					_parts.Add( part );
				}
				first += call.Indices;
			}
			vertexStart += mesh.Vertices;
			indexStart += mesh.Triangles * 3;
		}
	}

	/// <summary>
	/// The part the ray from <paramref name="from"/> along <paramref name="along"/> (in the model's own space) meets
	/// first, or "" when it misses the item. Parts <paramref name="hiding"/> hides (null: none) aren't there.
	/// </summary>
	public string PartAt( Vector3 from, Vector3 along, PicassoCosmetic hiding )
	{
		var found = "";
		var nearest = float.MaxValue;
		for ( int t = 0; t < _parts.Count; t++ )
		{
			var distance = Meets( from, along, _corners[t * 3], _corners[t * 3 + 1], _corners[t * 3 + 2] );
			if ( distance <= 0f || distance >= nearest ) continue;
			if ( hiding is not null && hiding.Hides( _parts[t] ) ) continue;
			nearest = distance;
			found = _parts[t];
		}
		return found;
	}

	// How far along the ray it meets the triangle, or -1 when it misses (Möller–Trumbore, both faces)
	static float Meets( Vector3 from, Vector3 along, Vector3 a, Vector3 b, Vector3 c )
	{
		var ab = b - a;
		var ac = c - a;
		var p = Vector3.Cross( along, ac );
		var determinant = Vector3.Dot( ab, p );
		if ( MathF.Abs( determinant ) < 0.0000001f ) return -1f;

		var inverse = 1f / determinant;
		var s = from - a;
		var u = Vector3.Dot( s, p ) * inverse;
		if ( u < 0f || u > 1f ) return -1f;

		var q = Vector3.Cross( s, ab );
		var v = Vector3.Dot( along, q ) * inverse;
		if ( v < 0f || u + v > 1f ) return -1f;

		return Vector3.Dot( ac, q ) * inverse;
	}
}
