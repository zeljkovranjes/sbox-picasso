/// <summary>
/// The body model's skin as triangles a mouse ray can hit, as the body stands now. Scripts can't read a vertex's bone
/// weights, so each vertex is bound to its nearest bone in the bind pose and follows that bone alone: close enough to
/// find the triangle under the mouse in any pose. Each full-detail mesh (<see cref="PicassoBodyMeshPiece"/>) is bound
/// a few hundred vertices a frame (<see cref="Prepare"/>), only once it shows, and its triangles bucketed by bone, so
/// a ray tests only the buckets whose sphere it passes through.
/// </summary>
public sealed class PicassoBodyMesh
{
	// Vertices bound per Prepare call: each tests every bone, so this keeps a frame well inside the instruction budget
	const int VerticesPerStep = 600;
	// Added round each bucket's sphere, in inches: a posed triangle strays from its one bone
	const float BucketMargin = 0.75f;
	// Buckets also split a bone's triangles into cubes this many inches wide (in the bone's space), so a ray past a
	// big bone (the head carries the whole face) tests only the triangles near it
	const float CellSize = 1.5f;
	const int CellsPerAxis = 32;
	// Room added round a bone's sphere of buckets, in inches, so rounding can't make it miss a bucket a ray meets
	const float BoneGroupSlack = 0.1f;
	// A bucket's order is its piece's place times this, plus its own place in the piece
	const int OrderStride = 100000;
	const string FaceTarget = "face";
	const string SkinTarget = "skin";
	/// <summary>The material target of an eye layer's paint: drawn on Paint's own eye meshes (see PicassoPaintEyes).</summary>
	public const string EyesTarget = "eyes";
	/// <summary>
	/// Added to a layer's key for its mirrored side: the triangles whose texture coordinates lie one texture width to the
	/// left (the citizen's right arm, hand and foot reuse the left ones' texture at u - 1), painted on a canvas of their
	/// own so each side keeps its own paint (<see cref="PicassoPaintLayer.ShowMirror"/>).
	/// </summary>
	public const string MirrorSuffix = "@mirror";

	/// <summary>Whether <paramref name="layer"/> is a mirrored side's key (<see cref="MirrorSuffix"/>).</summary>
	public static bool IsMirror( string layer ) => layer is not null && layer.EndsWith( MirrorSuffix );

	/// <summary>The layer a mirrored side's key belongs to (any other key as it is).</summary>
	public static string BaseOf( string layer ) => IsMirror( layer ) ? layer.Substring( 0, layer.Length - MirrorSuffix.Length ) : layer ?? "";

	PicassoPaintParts _parts = new PicassoPaintParts();
	string _path = "";
	bool _usable;
	// Whether the vertices were read, not only the pieces' layers
	bool _full;
	Vertex[] _vertices;
	uint[] _indices;
	List<PicassoBodyMeshPiece> _pieces = new List<PicassoBodyMeshPiece>();

	Transform[] _bind;
	Vector3[] _bindPosition;
	int[] _bonePart;
	List<int> _bindBones = new List<int>();

	// Per vertex: its bone plus one (0 while unbound) and its place in that bone's bind space; per triangle: its part
	int[] _vertexBone;
	Vector3[] _vertexLocal;
	int[] _trianglePart;

	// The pose, worked out at most once a frame for what the hits need. Bones are kept as their parts, not as
	// Transforms: a script copies a Transform it stores or returns onto the heap (128 bytes), which a hit did for every
	// bucket and vertex it looked at
	SkinnedModelRenderer _body;
	int _frame = 1;
	Vector3[] _bonePosition;
	Rotation[] _boneRotation;
	Vector3[] _boneScale;
	// The bone's largest scale on any axis: how much it can grow a sphere
	float[] _boneReach;
	int[] _boneFrame;
	Vector3[] _posed;
	int[] _posedFrame;

	// The piece being bound and its next vertex
	PicassoBodyMeshPiece _binding;
	int _nextVertex;

	// A hit's buckets on the ray and where the ray enters each one's sphere, nearest first, ties in bucket order (kept, so
	// hits don't allocate)
	List<PicassoBodyMeshBucket> _candidates = new List<PicassoBodyMeshBucket>();
	List<float> _entries = new List<float>();
	List<int> _orders = new List<int>();
	// Triangle tests every hit of a frame may spend between them (each about a hundred instructions, posing included)
	const int TestsPerFrame = 40000;
	int _testedFrame = -1;
	int _tested;

	// Triangles bucketed, or drawn into a mask or shade, per call: a dense model (an animal's fur in one piece) would
	// otherwise run one frame past the script's instruction budget, every frame, and never finish
	const int TrianglesPerStep = 1500;
	// The piece being bucketed, its stage (0 triangles into cells, 1 each bucket's sphere, 2 the bones' spheres) and
	// where that stage is
	PicassoBodyMeshPiece _bucketing;
	int _bucketStage;
	int _bucketAt;
	Dictionary<int, PicassoBodyMeshBucket> _byCell = new Dictionary<int, PicassoBodyMeshBucket>();
	// The part mask and the shade being drawn: what, and how far each has got
	PicassoBodyMeshDraw _partsDraw = new PicassoBodyMeshDraw();
	PicassoBodyMeshDraw _shadeDraw = new PicassoBodyMeshDraw();
	Vector2[] _drawPoints = new Vector2[3];

	/// <summary>The model read, by path ("" for none).</summary>
	public string Path => _path;

	/// <summary>Whether the model's meshes could be read: false for a model whose vertex data doesn't add up.</summary>
	public bool Usable => _usable;

	public List<PicassoBodyMeshPiece> Pieces => _pieces;

	/// <summary>Whether its vertices were read (<see cref="Use"/>), not only its layers (<see cref="UseLayers"/>).</summary>
	public bool Full => _full;

	/// <summary>When set ("eyes"), hits meet only pieces painting on that target: the eyes are painted through the lids.</summary>
	public string HitOnly { get; set; } = "";

	/// <summary>Whether the model read has a piece painting on <paramref name="target"/> (its eyes: "eyes").</summary>
	public bool HasTarget( string target )
	{
		foreach ( var piece in _pieces )
			if ( piece.Target == target ) return true;
		return false;
	}

	/// <summary>Reads <paramref name="model"/> whole (vertices to bind and hit), unless it is the one read whole already.</summary>
	public void Use( Model model )
	{
		var path = model is null ? "" : model.ResourcePath ?? "";
		if ( path == _path && _full ) return;
		Read( model, path, true );
	}

	/// <summary>
	/// Reads only which layer each of <paramref name="model"/>'s meshes paints (for <see cref="LayerShown"/>), unless
	/// it is the one read already: no vertex data is copied, nothing can be hit or drawn until <see cref="Use"/>.
	/// </summary>
	public void UseLayers( Model model )
	{
		var path = model is null ? "" : model.ResourcePath ?? "";
		if ( path == _path ) return;
		Read( model, path, false );
	}

	void Read( Model model, string path, bool full )
	{
		_path = path;
		_full = full;
		_pieces.Clear();
		_binding = null;
		_bucketing = null;
		_partsDraw.Key = "";
		_shadeDraw.Key = "";
		_usable = false;
		_vertices = null;
		_indices = null;
		_vertexBone = null;
		_vertexLocal = null;
		_posed = null;
		_posedFrame = null;
		_trianglePart = null;
		_byCell.Clear();
		if ( path == "" ) return;
		if ( !full )
		{
			ReadPieces( model, false );
			return;
		}

		_vertices = model.GetVertices();
		_indices = model.GetIndices();
		if ( _vertices is null || _indices is null )
		{
			Log.Warning( $"Picasso paint: {path} has no vertex data to paint on" );
			return;
		}

		ReadPieces( model, true );
		ReadBones( model );
		_vertexBone = new int[_vertices.Length];
		_vertexLocal = new Vector3[_vertices.Length];
		_posed = new Vector3[_vertices.Length];
		_posedFrame = new int[_vertices.Length];
		_trianglePart = new int[_indices.Length / 3];
	}

	/// <summary>Starts a new frame: the body has moved, so posed vertices are worked out again as hits need them.</summary>
	public void NewFrame( SkinnedModelRenderer body )
	{
		_body = body;
		_frame++;
	}

	/// <summary>The renderer the last <see cref="NewFrame"/> posed the mesh as (null before the first).</summary>
	public SkinnedModelRenderer Posing => _body;

	/// <summary>
	/// Binds a few hundred more vertices of the pieces a renderer showing <paramref name="mask"/> draws, and of the
	/// other pieces on their layers (a layer's mask needs all of its triangles). True once all of them are ready.
	/// </summary>
	public bool Prepare( ulong mask )
	{
		if ( !_usable ) return false;

		var budget = VerticesPerStep;
		while ( budget > 0 )
		{
			if ( _binding is null )
			{
				_binding = NextToBind( mask );
				if ( _binding is null ) return true;
				_nextVertex = _binding.VertexStart;
			}

			var end = _binding.VertexStart + _binding.VertexCount;
			while ( _nextVertex < end && budget > 0 )
			{
				if ( _vertexBone[_nextVertex] == 0 )
				{
					Bind( _nextVertex );
					budget--;
				}
				_nextVertex++;
			}

			if ( _nextVertex < end ) return false;
			// Its triangles into buckets, a share a call; the piece stays this one until that is done too
			if ( !BucketStep( _binding ) ) return false;
			_binding.Ready = true;
			_binding = null;
		}
		return NextToBind( mask ) is null;
	}

	/// <summary>Whether every piece on <paramref name="layer"/> (or the layer it is the mirrored side of) is ready, so its part mask can be drawn.</summary>
	public bool LayerReady( string layer )
	{
		var key = BaseOf( layer );
		foreach ( var piece in _pieces )
			if ( piece.Layer == key && !piece.Ready ) return false;
		return true;
	}

	/// <summary>The layer a renderer showing <paramref name="mask"/> paints on <paramref name="target"/> ("skin" or "face"), or "".</summary>
	public string LayerShown( string target, ulong mask )
	{
		foreach ( var piece in _pieces )
			if ( piece.Target == target && piece.ShownBy( mask ) ) return piece.Layer;
		return "";
	}

	/// <summary>The material target a layer's (or its mirrored side's) paint is put on, or "" for a layer the model doesn't have.</summary>
	public string TargetOf( string layer )
	{
		var key = BaseOf( layer );
		foreach ( var piece in _pieces )
			if ( piece.Layer == key ) return piece.Target;
		return "";
	}

	/// <summary>
	/// The nearest point where <paramref name="ray"/> meets a ready piece a renderer showing <paramref name="mask"/>
	/// draws, posed as the body of the last <see cref="NewFrame"/> stands; null for none. A hit on a piece that takes
	/// no paint (the eyes) comes back with no layer.
	/// </summary>
	public PicassoPaintHit Hit( Ray ray, ulong mask )
	{
		// A renderer that isn't drawn (switched off: a garment worn under another, one still being fitted) has no scene
		// model to pose its bones from, and nothing of it can be seen to paint
		if ( !_usable || _body is null || !_body.IsValid() || _body.SceneModel is null ) return null;

		var origin = ray.Position;
		var direction = ray.Forward;
		var nearest = float.MaxValue;
		PicassoBodyMeshPiece hitPiece = null;
		var hitIndex = -1;
		var hitU = 0f;
		var hitW = 0f;

		// The buckets the ray passes through, nearest first: once a hit is nearer than the next bucket's sphere, stop.
		// Only the buckets of bones whose sphere the ray passes are looked at; ties sort in bucket order, as they did
		// when every bucket was looked at in turn
		_candidates.Clear();
		_entries.Clear();
		_orders.Clear();
		for ( int pi = 0; pi < _pieces.Count; pi++ )
		{
			var piece = _pieces[pi];
			if ( !piece.Ready || !piece.ShownBy( mask ) || (HitOnly != "" && piece.Target != HitOnly) ) continue;

			var bones = piece.Bones;
			for ( int g = 0; g < bones.Count; g++ )
			{
				var boneGroup = bones[g];
				var b = boneGroup.Bone;
				if ( _boneFrame[b] != _frame ) FetchBone( b );
				var position = _bonePosition[b];
				var rotation = _boneRotation[b];
				var scale = _boneScale[b];
				var reach = boneGroup.Radius * _boneReach[b];
				var toBone = position + rotation * (boneGroup.Centre * scale) - origin;
				var boneAlong = Vector3.Dot( toBone, direction );
				if ( boneAlong + reach < 0f || toBone.LengthSquared - boneAlong * boneAlong > reach * reach ) continue;

				var buckets = boneGroup.Buckets;
				for ( int n = 0; n < buckets.Count; n++ )
				{
					var bucket = buckets[n];
					// The bone's PointToWorld and UniformScale, worked out from its parts
					var centre = position + rotation * (bucket.Centre * scale);
					var radius = bucket.Radius * scale.x;
					var toCentre = centre - origin;
					var along = Vector3.Dot( toCentre, direction );
					if ( along + radius < 0f || toCentre.LengthSquared - along * along > radius * radius ) continue;

					var entry = along - radius;
					var order = bucket.Order;
					var at = _entries.Count;
					while ( at > 0 && (_entries[at - 1] > entry || (_entries[at - 1] == entry && _orders[at - 1] > order)) ) at--;
					_entries.Insert( at, entry );
					_orders.Insert( at, order );
					_candidates.Insert( at, bucket );
				}
			}
		}

		// Hits share a budget of triangle tests a frame (a dense model's fur piles thousands of triangles into a few
		// buckets): past it the nearest hit found so far is the answer, or none, rather than the frame's script limit
		if ( _testedFrame != _frame )
		{
			_testedFrame = _frame;
			_tested = 0;
		}
		for ( int c = 0; c < _candidates.Count; c++ )
		{
			if ( _entries[c] > nearest || _tested >= TestsPerFrame ) break;

			var bucket = _candidates[c];
			var triangles = bucket.Triangles;
			_tested += triangles.Count;
			for ( int n = 0; n < triangles.Count; n++ )
			{
				var k = triangles[n];
				// The pose cache checked here rather than through Posed: this loop is the hit's whole cost
				var i0 = (int)_indices[k];
				var i1 = (int)_indices[k + 1];
				var i2 = (int)_indices[k + 2];
				if ( _posedFrame[i0] != _frame ) Pose( i0 );
				if ( _posedFrame[i1] != _frame ) Pose( i1 );
				if ( _posedFrame[i2] != _frame ) Pose( i2 );
				var a = _posed[i0];
				var e1 = _posed[i1] - a;
				var e2 = _posed[i2] - a;
				var p = Vector3.Cross( direction, e2 );
				var det = Vector3.Dot( e1, p );
				if ( det > -0.000001f && det < 0.000001f ) continue;

				var inverse = 1f / det;
				var s = origin - a;
				var u = Vector3.Dot( s, p ) * inverse;
				if ( u < 0f || u > 1f ) continue;
				var q = Vector3.Cross( s, e1 );
				var w = Vector3.Dot( direction, q ) * inverse;
				if ( w < 0f || u + w > 1f ) continue;

				var t = Vector3.Dot( e2, q ) * inverse;
				if ( t <= 0f || t >= nearest ) continue;

				nearest = t;
				hitPiece = bucket.Piece;
				hitIndex = k;
				hitU = u;
				hitW = w;
			}
		}

		if ( hitPiece is null ) return null;
		return MakeHit( hitPiece, hitIndex, hitU, hitW, origin, direction, nearest );
	}

	/// <summary>
	/// Draws which part each texel of <paramref name="layer"/> belongs to into <paramref name="mask"/> (its red channel:
	/// the part's number, 0 where no triangle lies): every triangle's rim a texel wide first, so the texture's filtering
	/// at a seam still finds the part's own paint, then the triangles themselves over the rims. A mirrored side's key
	/// draws only the mirrored triangles, a layer's own key only the others, each shifted into 0..1. A share a call
	/// (<see cref="TrianglesPerStep"/>): call again with the same layer and bitmap until it returns true.
	/// </summary>
	public bool DrawParts( string layer, Bitmap mask ) => Draw( _partsDraw, layer, BaseOf( layer ), 2, -1, mask, Color.Transparent, IsMirror( layer ) ? 1 : 0 );

	/// <summary>
	/// Draws <paramref name="shade"/> over every texel of <paramref name="layer"/> whose part isn't
	/// <paramref name="keep"/> (the parts left out while one is isolated), clear elsewhere; both sides of a mirrored
	/// layer at once (they share the texture's place). A share a call, as <see cref="DrawParts"/>; true once done.
	/// </summary>
	public bool DrawShade( string layer, int keep, Bitmap picture, Color shade ) => Draw( _shadeDraw, layer + "#" + keep, layer, 1, keep, picture, shade, 2 );

	// Carries a drawing over layer's triangles on from where it got: two passes (rims, then fills, each in its part's
	// colour) for a mask, one (the shade, past the part kept) for a shade; side 0 draws the unmirrored triangles, 1 the
	// mirrored ones, 2 both; true once every triangle is drawn
	bool Draw( PicassoBodyMeshDraw draw, string key, string layer, int passes, int keep, Bitmap picture, Color shade, int side )
	{
		if ( draw.Key != key ) draw.Start( key );
		var size = (float)picture.Width;
		picture.SetAntialias( false );
		var shading = passes == 1;
		if ( shading )
		{
			picture.SetPen( Color.Transparent, 0f );
			picture.SetFill( shade );
		}
		var budget = TrianglesPerStep;
		var drawing = -1;
		while ( draw.Pass < passes )
		{
			while ( draw.Piece < _pieces.Count )
			{
				var piece = _pieces[draw.Piece];
				if ( piece.Layer != layer || !piece.Ready )
				{
					draw.Piece++;
					draw.At = -1;
					continue;
				}
				if ( draw.At < 0 ) draw.At = piece.IndexStart;
				var end = piece.IndexStart + piece.IndexCount;
				while ( draw.At < end )
				{
					if ( budget <= 0 ) return false;
					budget--;
					var k = draw.At;
					draw.At += 3;
					if ( side != 2 && Mirrored( k ) != (side == 1) ) continue;
					var part = _trianglePart[k / 3];
					if ( shading )
					{
						if ( part != keep ) DrawWrapped( picture, k, size, _drawPoints );
						continue;
					}
					if ( part != drawing )
					{
						drawing = part;
						var colour = new Color( part / 255f, 0f, 0f, 1f );
						if ( draw.Pass == 0 ) picture.SetPen( colour, 2f );
						else picture.SetFill( colour );
					}
					DrawWrapped( picture, k, size, _drawPoints );
				}
				draw.Piece++;
				draw.At = -1;
			}
			draw.Pass++;
			draw.Piece = 0;
			draw.At = -1;
			drawing = -1;
		}
		draw.Key = "";
		return true;
	}

	// The pieces; with check, whether they add up to the vertex data read (usable)
	void ReadPieces( Model model, bool check )
	{
		var indexAt = 0;
		var vertexAt = 0;
		foreach ( var mesh in model.MeshInfo.Meshes )
		{
			// Full detail only: GetVertices / GetIndices hold the meshes of the first level of detail, in order
			if ( (mesh.LodMask & 1) == 0 ) continue;

			var group = _parts.FromGroup( GroupName( model, mesh.MeshGroupMask ) );
			var meshIndices = 0;
			foreach ( var call in mesh.DrawCalls )
			{
				var piece = new PicassoBodyMeshPiece();
				piece.Index = _pieces.Count;
				piece.Name = mesh.Name;
				piece.GroupMask = mesh.MeshGroupMask;
				piece.GroupPart = group;
				// A mesh's draw calls follow one another in the indices; their StartIndex isn't always set
				piece.IndexStart = indexAt + meshIndices;
				piece.IndexCount = call.Indices;
				piece.VertexStart = vertexAt;
				piece.VertexCount = mesh.Vertices;

				var name = MaterialName( call.Material );
				if ( IsEye( name ) )
				{
					// Both eyes share one picture on the citizen (the same UV square, mirrored): a layer of their own
					piece.Layer = name;
					piece.Target = EyesTarget;
					piece.GroupPart = PicassoPaintParts.Eyes;
				}
				else if ( name != "" && !IsFeature( name ) )
				{
					piece.Layer = name;
					piece.Target = name.Contains( "head" ) || name.Contains( "face" ) ? FaceTarget : SkinTarget;
					piece.Skin = PicassoPaintOverlay.IsSkin( call.Material );
				}
				_pieces.Add( piece );
				meshIndices += call.Indices;
			}

			indexAt += meshIndices;
			vertexAt += mesh.Vertices;
		}

		if ( !check ) return;
		_usable = indexAt == _indices.Length && vertexAt == _vertices.Length;
		if ( !_usable )
			Log.Warning( $"Picasso paint: {_path}'s meshes don't add up to its vertex data ({vertexAt}/{_vertices.Length} vertices, {indexAt}/{_indices.Length} indices), so it can't be painted" );
	}

	void ReadBones( Model model )
	{
		var count = model.BoneCount;
		_bind = new Transform[count];
		_bindPosition = new Vector3[count];
		_bonePart = new int[count];
		_bonePosition = new Vector3[count];
		_boneRotation = new Rotation[count];
		_boneScale = new Vector3[count];
		_boneReach = new float[count];
		_boneFrame = new int[count];
		_bindBones.Clear();

		for ( int b = 0; b < count; b++ )
		{
			_bind[b] = model.GetBoneTransform( b );
			_bindPosition[b] = _bind[b].Position;
			var name = model.GetBoneName( b );
			_bonePart[b] = _parts.FromBone( name );
			if ( Deforms( name ) ) _bindBones.Add( b );
		}
	}

	// Helper bones that carry no skin: the root, IK targets, aim matrices, hold points
	static bool Deforms( string bone )
	{
		var name = bone.ToLowerInvariant();
		return !(name.Contains( "root" ) || name.Contains( "_ik" ) || name.StartsWith( "ik_" ) || name.Contains( "aim_" ) || name.StartsWith( "hold_" ));
	}

	// The body group (by name) whose choices show a mesh in <paramref name="mask"/>, or ""
	static string GroupName( Model model, ulong mask )
	{
		foreach ( var part in model.BodyParts )
			foreach ( var choice in part.Choices )
				if ( (choice.Mask & mask) != 0UL ) return part.Name;
		return "";
	}

	// A material's file name, lower case, without its folder or extension
	static string MaterialName( Material material )
	{
		if ( material is null ) return "";
		var name = (material.ResourcePath ?? material.Name ?? "").ToLowerInvariant();
		name = name.Substring( name.LastIndexOf( '/' ) + 1 );
		return name.EndsWith( ".vmat" ) ? name.Substring( 0, name.Length - 5 ) : name;
	}

	// The face's features take no paint: as Customize tells them, by name
	static bool IsFeature( string name ) => name.Contains( "eye" ) || name.Contains( "mouth" ) || name.Contains( "teeth" ) || name.Contains( "tongue" );

	/// <summary>Whether a material (its file name, lower case) draws an eyeball (see <see cref="PicassoPaintParts.IsEyeMaterial"/>).</summary>
	public static bool IsEye( string name ) => PicassoPaintParts.IsEyeMaterial( name );

	/// <summary>A material's file name, lower case, without its folder or extension.</summary>
	public static string NameOf( Material material ) => MaterialName( material );

	PicassoBodyMeshPiece NextToBind( ulong mask )
	{
		foreach ( var piece in _pieces )
			if ( !piece.Ready && piece.ShownBy( mask ) ) return piece;

		foreach ( var piece in _pieces )
		{
			if ( piece.Ready || piece.Layer == "" ) continue;
			foreach ( var shown in _pieces )
				if ( shown.Layer == piece.Layer && shown.ShownBy( mask ) ) return piece;
		}
		return null;
	}

	void Bind( int vertex )
	{
		var position = _vertices[vertex].Position;
		var best = _bindBones[0];
		var bestDistance = float.MaxValue;
		for ( int i = 0; i < _bindBones.Count; i++ )
		{
			var bone = _bindBones[i];
			var distance = (_bindPosition[bone] - position).LengthSquared;
			if ( distance >= bestDistance ) continue;
			bestDistance = distance;
			best = bone;
		}

		_vertexBone[vertex] = best + 1;
		_vertexLocal[vertex] = _bind[best].PointToLocal( position );
	}

	// Sorts a bound piece's triangles into buckets by the bone of their first vertex and the cube of that bone's bind
	// space their middle is in, each round a sphere, and gives each triangle its part: about TrianglesPerStep triangles'
	// worth a call, carried on from where the last call got; true once the piece is done
	bool BucketStep( PicassoBodyMeshPiece piece )
	{
		if ( _bucketing != piece )
		{
			_bucketing = piece;
			_bucketStage = 0;
			_bucketAt = piece.IndexStart;
			piece.Buckets.Clear();
			_byCell.Clear();
		}
		var budget = TrianglesPerStep;
		var end = piece.IndexStart + piece.IndexCount;
		if ( _bucketStage == 0 )
		{
			while ( _bucketAt < end && budget > 0 )
			{
				var k = _bucketAt;
				_bucketAt += 3;
				budget--;
				var bone = _vertexBone[(int)_indices[k]] - 1;
				_trianglePart[k / 3] = _parts.Of( piece.GroupPart, _bonePart[bone] );
				if ( !piece.Mirrored && piece.Target != EyesTarget && Mirrored( k ) ) piece.Mirrored = true;

				var middle = (_vertices[(int)_indices[k]].Position + _vertices[(int)_indices[k + 1]].Position + _vertices[(int)_indices[k + 2]].Position) / 3f;
				var key = bone * CellsPerAxis * CellsPerAxis * CellsPerAxis + Cell( _bind[bone].PointToLocal( middle ) );
				if ( !_byCell.ContainsKey( key ) )
				{
					var made = new PicassoBodyMeshBucket();
					made.Bone = bone;
					made.Piece = piece;
					_byCell[key] = made;
					piece.Buckets.Add( made );
				}
				_byCell[key].Triangles.Add( k );
			}
			if ( _bucketAt < end ) return false;
			_bucketStage = 1;
			_bucketAt = 0;
			_byCell.Clear();
		}

		if ( _bucketStage == 1 )
		{
			// Each bucket's sphere costs about four times its triangles
			while ( _bucketAt < piece.Buckets.Count && budget > 0 )
			{
				var bucket = piece.Buckets[_bucketAt];
				_bucketAt++;
				budget -= bucket.Triangles.Count * 4;
				var bind = _bind[bucket.Bone];
				var sum = Vector3.Zero;
				foreach ( var k in bucket.Triangles ) sum += bind.PointToLocal( _vertices[(int)_indices[k]].Position );
				var centre = sum / bucket.Triangles.Count;

				var reach = 0f;
				foreach ( var k in bucket.Triangles )
				{
					for ( int corner = 0; corner < 3; corner++ )
					{
						var distance = (bind.PointToLocal( _vertices[(int)_indices[k + corner]].Position ) - centre).Length;
						if ( distance > reach ) reach = distance;
					}
				}

				bucket.Centre = centre;
				bucket.Radius = reach + BucketMargin;
			}
			if ( _bucketAt < piece.Buckets.Count ) return false;
			_bucketStage = 2;
		}

		// The buckets again by bone, each bone's in a sphere round all of their spheres (centred on their middle)
		piece.Bones.Clear();
		var byBone = new Dictionary<int, PicassoBodyMeshBoneGroup>();
		for ( int i = 0; i < piece.Buckets.Count; i++ )
		{
			var bucket = piece.Buckets[i];
			bucket.Order = piece.Index * OrderStride + i;
			if ( !byBone.ContainsKey( bucket.Bone ) )
			{
				var made = new PicassoBodyMeshBoneGroup();
				made.Bone = bucket.Bone;
				byBone[bucket.Bone] = made;
				piece.Bones.Add( made );
			}
			byBone[bucket.Bone].Buckets.Add( bucket );
		}
		foreach ( var boneGroup in piece.Bones )
		{
			var sum = Vector3.Zero;
			foreach ( var bucket in boneGroup.Buckets ) sum += bucket.Centre;
			var centre = sum / boneGroup.Buckets.Count;
			var reach = 0f;
			foreach ( var bucket in boneGroup.Buckets ) reach = MathF.Max( reach, (bucket.Centre - centre).Length + bucket.Radius );
			boneGroup.Centre = centre;
			boneGroup.Radius = reach + BoneGroupSlack;
		}
		_bucketing = null;
		return true;
	}

	// A point's cube, numbered, in a bone's space: CellsPerAxis cubes along each axis, centred on the bone
	static int Cell( Vector3 local )
	{
		var half = CellsPerAxis / 2;
		var x = Math.Clamp( (int)MathF.Floor( local.x / CellSize ) + half, 0, CellsPerAxis - 1 );
		var y = Math.Clamp( (int)MathF.Floor( local.y / CellSize ) + half, 0, CellsPerAxis - 1 );
		var z = Math.Clamp( (int)MathF.Floor( local.z / CellSize ) + half, 0, CellsPerAxis - 1 );
		return x + (y + z * CellsPerAxis) * CellsPerAxis;
	}

	// A bone as it stands this frame, kept as its parts
	void FetchBone( int bone )
	{
		_boneFrame[bone] = _frame;
		var world = _body.SceneModel.GetBoneWorldTransform( bone );
		var scale = world.Scale;
		_bonePosition[bone] = world.Position;
		_boneRotation[bone] = world.Rotation;
		_boneScale[bone] = scale;
		_boneReach[bone] = MathF.Max( MathF.Abs( scale.x ), MathF.Max( MathF.Abs( scale.y ), MathF.Abs( scale.z ) ) );
	}

	Vector3 Posed( int vertex )
	{
		if ( _posedFrame[vertex] != _frame ) Pose( vertex );
		return _posed[vertex];
	}

	// Works out where a vertex stands this frame, following its bone (the bone's PointToWorld, from its parts)
	void Pose( int vertex )
	{
		_posedFrame[vertex] = _frame;
		var bone = _vertexBone[vertex] - 1;
		if ( _boneFrame[bone] != _frame ) FetchBone( bone );
		_posed[vertex] = _bonePosition[bone] + _boneRotation[bone] * (_vertexLocal[vertex] * _boneScale[bone]);
	}

	PicassoPaintHit MakeHit( PicassoBodyMeshPiece piece, int k, float u, float w, Vector3 origin, Vector3 direction, float distance )
	{
		var i0 = (int)_indices[k];
		var i1 = (int)_indices[k + 1];
		var i2 = (int)_indices[k + 2];
		var a = Posed( i0 );
		var e1 = Posed( i1 ) - a;
		var e2 = Posed( i2 ) - a;
		var uv0 = Uv( i0 );
		var uv1 = Uv( i1 );
		var uv2 = Uv( i2 );

		var hit = new PicassoPaintHit();
		hit.Layer = piece.Layer;
		hit.SkinTarget = piece.Skin ? piece.Target : "";
		hit.Part = _trianglePart[k / 3];
		hit.Triangle = k / 3;
		hit.Uv = uv0 * (1f - u - w) + uv1 * u + uv2 * w;
		// A mirrored triangle (the right side reusing the left side's texture at u - 1) lands on the layer's mirrored side,
		// at its place there
		if ( piece.Layer != "" && piece.Target != EyesTarget && Mirrored( k ) )
		{
			hit.Layer = piece.Layer + MirrorSuffix;
			hit.Uv = new Vector2( hit.Uv.x - MathF.Floor( (uv0.x + uv1.x + uv2.x) / 3f ), hit.Uv.y );
		}
		hit.Position = origin + direction * distance;
		hit.Distance = distance;

		var normal = Vector3.Cross( e1, e2 );
		var worldArea = normal.Length;
		hit.Normal = Vector3.Dot( normal, direction ) > 0f ? -normal.Normal : normal.Normal;

		var du1 = uv1 - uv0;
		var du2 = uv2 - uv0;
		var uvArea = MathF.Abs( du1.x * du2.y - du1.y * du2.x );
		hit.UvPerInch = worldArea > 0.0000001f ? MathF.Sqrt( uvArea / worldArea ) : 0f;
		return hit;
	}

	Vector2 Uv( int vertex )
	{
		var uv = _vertices[vertex].TexCoord0;
		return new Vector2( uv.x, uv.y );
	}

	// Whether triangle k lies one texture width or more to the left (its middle's u below 0): a mirrored side's
	bool Mirrored( int k ) => Uv( (int)_indices[k] ).x + Uv( (int)_indices[k + 1] ).x + Uv( (int)_indices[k + 2] ).x < 0f;

	void DrawWrapped( Bitmap mask, int k, float size, Vector2[] points )
	{
		var a = Uv( (int)_indices[k] );
		var b = Uv( (int)_indices[k + 1] );
		var c = Uv( (int)_indices[k + 2] );
		var shiftU = -MathF.Floor( MathF.Min( a.x, MathF.Min( b.x, c.x ) ) );
		var shiftV = -MathF.Floor( MathF.Min( a.y, MathF.Min( b.y, c.y ) ) );
		var acrossU = MathF.Max( a.x, MathF.Max( b.x, c.x ) ) + shiftU > 1f;
		var acrossV = MathF.Max( a.y, MathF.Max( b.y, c.y ) ) + shiftV > 1f;

		DrawAt( mask, a, b, c, shiftU, shiftV, size, points );
		if ( acrossU ) DrawAt( mask, a, b, c, shiftU - 1f, shiftV, size, points );
		if ( acrossV ) DrawAt( mask, a, b, c, shiftU, shiftV - 1f, size, points );
		if ( acrossU && acrossV ) DrawAt( mask, a, b, c, shiftU - 1f, shiftV - 1f, size, points );
	}

	static void DrawAt( Bitmap mask, Vector2 a, Vector2 b, Vector2 c, float shiftU, float shiftV, float size, Vector2[] points )
	{
		points[0] = new Vector2( (a.x + shiftU) * size, (a.y + shiftV) * size );
		points[1] = new Vector2( (b.x + shiftU) * size, (b.y + shiftV) * size );
		points[2] = new Vector2( (c.x + shiftU) * size, (c.y + shiftV) * size );
		mask.DrawPolygon( points );
	}
}
