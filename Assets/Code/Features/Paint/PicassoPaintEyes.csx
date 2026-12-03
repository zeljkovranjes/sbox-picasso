/// <summary>
/// Shows eye paint on a character (yours, or another player's): small rigid copies of its eyeballs (the meshes of its
/// eye material, see <see cref="PicassoBodyMesh.IsEye"/>), each following the bone it is nearest in the bind pose (the
/// citizen's eye_L and eye_R, so they dart and look with the eyes), a hair larger than the eye and wearing the eye
/// layer's translucent picture. Copies of the body itself can't be used: overrides by material tag don't take on a
/// second renderer of the body's model, and the body's own "eyes" material is Customize's. The citizen's two eyes
/// share one texture square (mirrored), so one picture paints both. Local objects named "Picasso eye paint" (never
/// networked, no shadows), which Customize's Eyes only view keeps showing. Read once per model.
/// </summary>
public sealed class PicassoPaintEyes
{
	/// <summary>The holder's object name (Customize's eye view keeps every object whose name starts "Picasso eye").</summary>
	public const string HolderName = "Picasso eye paint";
	// How much larger than the eye its paint is drawn, about its middle, so it lies just over the eyeball
	const float Lift = 1.01f;
	// The coarse grid over the texture's square telling whether two eyes share it
	const int Cells = 32;

	string _path = "";
	// Per eye: the bone it follows and its model (bone space)
	List<int> _bones = new List<int>();
	List<Model> _models = new List<Model>();
	SkinnedModelRenderer _body;
	GameObject _holder;
	List<ModelRenderer> _renderers = new List<ModelRenderer>();
	Material _shown;
	Material _clear;

	/// <summary>Whether it shows paint now.</summary>
	public bool Showing => _holder is not null && _holder.IsValid();

	/// <summary>
	/// Shows <paramref name="look"/> (the eye layer's translucent material; null for no eye paint) over
	/// <paramref name="body"/>'s eyes, placed on their bones as the body stands now: call it every frame it shows.
	/// </summary>
	public void Show( SkinnedModelRenderer body, Material look )
	{
		if ( look is null || body is null || !body.IsValid() || body.Model is null )
		{
			Hide();
			return;
		}
		var path = body.Model.ResourcePath ?? "";
		if ( path != _path ) Read( body.Model, path );
		if ( _models.Count == 0 )
		{
			Hide();
			return;
		}
		if ( _body != body || !Showing ) Make( body );
		if ( _shown != look )
		{
			_shown = look;
			foreach ( var renderer in _renderers ) renderer.MaterialOverride = look;
		}
		Place();
	}

	/// <summary>Takes the paint off the eyes (its objects go).</summary>
	public void Hide()
	{
		if ( _holder is not null && _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_body = null;
		_shown = null;
		_renderers.Clear();
	}

	// The eye renderers on the bones, as the body stands this frame
	void Place()
	{
		var scene = _body.SceneModel;
		if ( scene is null ) return;
		var shows = _body.Enabled && _body.GameObject.Active;
		for ( int i = 0; i < _renderers.Count; i++ )
		{
			var renderer = _renderers[i];
			if ( !renderer.IsValid() ) continue;
			if ( renderer.Enabled != shows ) renderer.Enabled = shows;
			renderer.WorldTransform = scene.GetBoneWorldTransform( _bones[i] );
		}
	}

	void Make( SkinnedModelRenderer body )
	{
		Hide();
		_body = body;
		_holder = new GameObject( body.GameObject, true, HolderName );
		_holder.NetworkMode = NetworkMode.Never;
		for ( int i = 0; i < _models.Count; i++ )
		{
			var eye = new GameObject( _holder, true, HolderName );
			eye.NetworkMode = NetworkMode.Never;
			var renderer = eye.Components.Create<ModelRenderer>();
			renderer.Model = _models[i];
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
			_renderers.Add( renderer );
		}
	}

	// Whether the model's eyes share one texture square
	bool _shared;

	/// <summary>
	/// Whether <paramref name="model"/>'s eyes share one picture: two or more eyes whose texture squares overlap (the
	/// citizen's both span the whole square, mirrored), so what is painted on one shows on the other.
	/// </summary>
	public bool SharedOn( Model model )
	{
		if ( model is null ) return false;
		var path = model.ResourcePath ?? "";
		if ( path != _path ) Read( model, path );
		return _shared;
	}

	// Each eye's model from model's eye meshes (its most detailed level), in the space of the bone it follows
	void Read( Model model, string path )
	{
		Hide();
		_path = path;
		_bones.Clear();
		_models.Clear();
		_shared = false;
		var vertices = model.GetVertices();
		var indices = model.GetIndices();
		if ( vertices is null || indices is null ) return;

		// The bones the eyes may follow: those named for an eye, else every bone
		var candidates = new List<int>();
		for ( int b = 0; b < model.BoneCount; b++ )
		{
			var name = model.GetBoneName( b ).ToLowerInvariant();
			if ( name.Contains( "eye" ) && !name.Contains( "lid" ) && !name.Contains( "brow" ) ) candidates.Add( b );
		}
		if ( candidates.Count == 0 )
			for ( int b = 0; b < model.BoneCount; b++ ) candidates.Add( b );
		var places = new List<Vector3>( candidates.Count );
		foreach ( var bone in candidates ) places.Add( model.GetBoneTransform( bone ).Position );
		// Each eye triangle's corners, grouped by the bone its first corner is nearest
		var groupBones = new List<int>();
		var groupCorners = new List<List<int>>();
		var indexAt = 0;
		foreach ( var mesh in model.MeshInfo.Meshes )
		{
			if ( (mesh.LodMask & 1) == 0 ) continue;
			var meshIndices = 0;
			foreach ( var call in mesh.DrawCalls )
			{
				var start = indexAt + meshIndices;
				meshIndices += call.Indices;
				if ( !PicassoBodyMesh.IsEye( PicassoBodyMesh.NameOf( call.Material ) ) ) continue;
				var end = Math.Min( start + call.Indices, indices.Length );
				for ( int k = start; k + 2 < end; k += 3 )
				{
					var bone = Nearest( candidates, places, vertices[(int)indices[k]].Position );
					var group = groupBones.IndexOf( bone );
					if ( group < 0 )
					{
						group = groupBones.Count;
						groupBones.Add( bone );
						groupCorners.Add( new List<int>() );
					}
					groupCorners[group].Add( (int)indices[k] );
					groupCorners[group].Add( (int)indices[k + 1] );
					groupCorners[group].Add( (int)indices[k + 2] );
				}
			}
			indexAt += meshIndices;
		}

		// Shared: two different eyes (bind-pose middles further apart than either eye's size) covering mostly the same
		// part of the texture: each eye's triangles mark the cells of a coarse grid over the texture's square (wrapped,
		// as the texture repeats); bounding boxes can't tell, an eye's island is far bigger than its front
		var grids = new List<bool[]>();
		var counts = new List<int>();
		var centres = new List<Vector3>();
		var radii = new List<float>();
		for ( int g = 0; g < groupBones.Count; g++ )
		{
			var made = Build( model.GetBoneTransform( groupBones[g] ), vertices, groupCorners[g] );
			if ( made is null ) continue;
			_bones.Add( groupBones[g] );
			_models.Add( made );
			var corners = groupCorners[g];
			var grid = new bool[Cells * Cells];
			var count = 0;
			// One cell a triangle, its middle's: an eye's triangles are dense over its island, so their middles cover the
			// island's cells (filling each triangle's box cost tens of millions: the back of the eyeball spans the square)
			for ( int k = 0; k + 2 < corners.Count; k += 3 )
			{
				var a = vertices[corners[k]].TexCoord0;
				var b = vertices[corners[k + 1]].TexCoord0;
				var c = vertices[corners[k + 2]].TexCoord0;
				var x = (int)MathF.Floor( (a.x + b.x + c.x) / 3f * Cells );
				var y = (int)MathF.Floor( (a.y + b.y + c.y) / 3f * Cells );
				var cell = (((y % Cells) + Cells) % Cells) * Cells + ((x % Cells) + Cells) % Cells;
				if ( grid[cell] ) continue;
				grid[cell] = true;
				count++;
			}
			var centre = Vector3.Zero;
			foreach ( var index in corners ) centre += vertices[index].Position;
			centre /= corners.Count;
			var radius = 0f;
			foreach ( var index in corners ) radius = MathF.Max( radius, (vertices[index].Position - centre).Length );
			for ( int other = 0; other < grids.Count; other++ )
			{
				if ( (centres[other] - centre).Length <= MathF.Max( radius, radii[other] ) ) continue;
				var both = 0;
				var theirs = grids[other];
				for ( int i = 0; i < grid.Length; i++ )
					if ( grid[i] && theirs[i] ) both++;
				if ( both * 2 > Math.Min( count, counts[other] ) ) _shared = true;
			}
			grids.Add( grid );
			counts.Add( count );
			centres.Add( centre );
			radii.Add( radius );
		}
	}

	static int Nearest( List<int> bones, List<Vector3> places, Vector3 position )
	{
		var best = bones[0];
		var bestDistance = float.MaxValue;
		for ( int i = 0; i < bones.Count; i++ )
		{
			var distance = (places[i] - position).LengthSquared;
			if ( distance >= bestDistance ) continue;
			bestDistance = distance;
			best = bones[i];
		}
		return best;
	}

	// One eye's mesh in its bone's space, a hair larger about its middle
	Model Build( Transform bind, Vertex[] vertices, List<int> corners )
	{
		if ( corners.Count < 3 ) return null;
		var used = new Dictionary<int, int>();
		var points = new List<Vertex>();
		var triangles = new List<int>( corners.Count );
		var middle = Vector3.Zero;
		foreach ( var index in corners )
		{
			if ( !used.ContainsKey( index ) )
			{
				var source = vertices[index];
				var vertex = new Vertex();
				vertex.Position = bind.PointToLocal( source.Position );
				vertex.Normal = bind.Rotation.Inverse * source.Normal;
				vertex.Tangent = source.Tangent;
				vertex.TexCoord0 = source.TexCoord0;
				vertex.Color = Color32.White;
				used[index] = points.Count;
				points.Add( vertex );
				middle += vertex.Position;
			}
			triangles.Add( used[index] );
		}
		middle /= points.Count;
		var mins = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		var maxs = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		for ( int i = 0; i < points.Count; i++ )
		{
			var vertex = points[i];
			vertex.Position = middle + (vertex.Position - middle) * Lift;
			points[i] = vertex;
			mins = Vector3.Min( mins, vertex.Position );
			maxs = Vector3.Max( maxs, vertex.Position );
		}

		_clear ??= PicassoPaintLayer.Translucent( Texture.Transparent );
		var mesh = new Mesh( _clear );
		mesh.CreateVertexBuffer<Vertex>( points.Count, Vertex.Layout, points );
		mesh.CreateIndexBuffer( triangles.Count, triangles );
		mesh.Bounds = new BBox( mins, maxs );
		return new ModelBuilder().AddMesh( mesh ).Create();
	}
}
