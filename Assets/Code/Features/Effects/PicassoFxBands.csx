/// <summary>
/// Flat bands facing the camera round their line (an effect's drawn lines, tracers and ribbons), drawn from records
/// by the line shader (<c>shaders/fx/picasso_fx_line.shader</c>, <c>FxRibbon</c> in picasso_fx_vs.hlsl), as
/// <see cref="PicassoFxShaderRenderer"/> draws ribbons. A frame: <see cref="Begin"/> with how many records it will
/// write, a <see cref="Point"/> each point of a line and a <see cref="Break"/> after each line, then <see cref="End"/>.
/// The mesh is drawn by a model renderer on a child object of its owner, so it carries the effect's tags: the menu
/// studio's camera draws only tagged things (scripts can't tag a raw scene object), and the viewer tag hides it from
/// your own first-person camera. The mesh's vertices are made once a size (grown in steps of 64 records); a frame
/// writes records only, so nothing is allocated per frame. <see cref="Close"/> removes the child and the buffer. The line
/// material comes from the effects system's <see cref="PicassoFxResources"/>: until it has loaded, nothing is drawn.
/// </summary>
public sealed class PicassoFxBands
{
	const string LineMaterial = "materials/fx/picasso_fx_line.vmat";
	// The engine's tag for your own body in first person (see PicassoFxLayerObject)
	const string ViewerTag = "viewer";
	const int RecordStep = 64;
	// Room round the drawn points in the culling box, past the widest half width (inches)
	const float CullRoom = 8f;

	GameObject _holder;
	// The effects system's loaded files (the line material)
	PicassoFxResources _files;
	ModelRenderer _renderer;
	GpuBuffer<Vector4> _records;
	List<Vector4> _data = new List<Vector4>();
	int _capacity;
	int _written;
	int _drawnBefore;
	bool _shown;
	bool _hidden;
	float _additive = 1f;
	float _widest;
	Vector3 _min;
	Vector3 _max;
	// The side of the points being written: zero faces the camera round the line, else the band lies along it
	Vector3 _side;

	/// <summary>Makes the child object (named <paramref name="name"/>) under <paramref name="owner"/> that draws them.</summary>
	public void Open( GameObject owner, string name )
	{
		Close();
		_holder = new GameObject( owner, true, name );
		_holder.NetworkMode = NetworkMode.Never;
		_holder.Flags = _holder.Flags | GameObjectFlags.NotSaved;
		var effects = owner.Scene.GetSystem<PicassoEffectsSystem>();
		_files = effects is null ? null : effects.Files;
		if ( _hidden ) _holder.Tags.Add( ViewerTag );
		_renderer = _holder.Components.Create<ModelRenderer>();
		_renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		_renderer.Enabled = false;
	}

	/// <summary>Removes the child object and the buffer (made again on the next <see cref="Open"/>).</summary>
	public void Close()
	{
		if ( _holder.IsValid() ) _holder.Destroy();
		_holder = null;
		_renderer = null;
		_records?.Dispose();
		_records = null;
		_capacity = 0;
		_shown = false;
	}

	/// <summary>Hides them from your own first-person camera (Sandbox's <c>viewer</c> tag), or shows them again.</summary>
	public void HideFromViewer( bool hide )
	{
		if ( hide == _hidden ) return;
		_hidden = hide;
		if ( !_holder.IsValid() ) return;
		if ( hide ) _holder.Tags.Add( ViewerTag );
		else _holder.Tags.Remove( ViewerTag );
	}

	/// <summary>Glowing (adds light) or covering (by the tint's alpha).</summary>
	public void Additive( bool additive )
	{
		var value = additive ? 1f : 0f;
		if ( value == _additive ) return;
		_additive = value;
		if ( _renderer is not null ) _renderer.Attributes.Set( "FxAdditive", value );
	}

	/// <summary>Starts a frame of at most <paramref name="wanted"/> records (points and breaks together).</summary>
	public void Begin( int wanted )
	{
		if ( _renderer is null ) return;
		// Grown only once the line material is here; till then no point fits, and End draws nothing
		if ( wanted > _capacity )
		{
			var line = _files is null ? null : _files.MaterialAt( LineMaterial );
			if ( line is not null ) Make( wanted, line );
		}
		_written = 0;
		_widest = 0f;
		_min = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
		_max = new Vector3( float.MinValue, float.MinValue, float.MinValue );
		_side = Vector3.Zero;
	}

	/// <summary>
	/// Lays the points written next flat along <paramref name="side"/> (a unit direction across the line, e.g. a drawn
	/// shape's up for its fill rows, so the rows tile its plane edge to edge), or faces them to the camera round their
	/// line again (<see cref="Vector3.Zero"/>, the default each frame).
	/// </summary>
	public void Side( Vector3 side )
	{
		_side = side;
	}

	/// <summary>
	/// A point of the line being written: where, the line's way through it (from the point before to the one after),
	/// its half width (inches) and colour. Points past the frame's records are dropped.
	/// </summary>
	public void Point( Vector3 at, Vector3 along, float halfWidth, Color colour )
	{
		if ( _written >= _capacity ) return;
		_min = new Vector3( Math.Min( _min.x, at.x ), Math.Min( _min.y, at.y ), Math.Min( _min.z, at.z ) );
		_max = new Vector3( Math.Max( _max.x, at.x ), Math.Max( _max.y, at.y ), Math.Max( _max.z, at.z ) );
		if ( halfWidth > _widest ) _widest = halfWidth;
		var i = _written * 4;
		_written++;
		_data[i] = new Vector4( at.x, at.y, at.z, halfWidth );
		_data[i + 1] = new Vector4( along.x, along.y, along.z, 0f );
		_data[i + 2] = new Vector4( colour.r, colour.g, colour.b, colour.a );
		_data[i + 3] = new Vector4( _side.x, _side.y, _side.z, 1f );
	}

	/// <summary>Ends the line being written: a record not drawn, so no band joins it to the next line.</summary>
	public void Break()
	{
		if ( _written == 0 || _written >= _capacity ) return;
		_data[_written * 4 + 3] = Vector4.Zero;
		_written++;
	}

	/// <summary>Sends the frame's records and places the culling box round them (nothing written: draws nothing).</summary>
	public void End()
	{
		if ( _renderer is null ) return;
		// Records written last frame and not now
		for ( int i = _written; i < _drawnBefore; i++ ) _data[i * 4 + 3] = Vector4.Zero;
		_drawnBefore = _written;
		if ( _written == 0 )
		{
			Hide();
			return;
		}

		_records.SetData( _data, 0 );
		// The shader reads world places from the records: the child only places the culling box (a cube as big as the
		// drawn box's half diagonal holds it however the owner turns; a whole Transform would cost a heap copy)
		var room = _widest + CullRoom;
		var reach = ((_max - _min) * 0.5f + new Vector3( room, room, room )).Length;
		_holder.WorldPosition = (_min + _max) * 0.5f;
		_holder.WorldScale = new Vector3( reach, reach, reach );
		if ( !_shown ) _renderer.Enabled = true;
		_shown = true;
	}

	/// <summary>Draws nothing until the next frame that writes records.</summary>
	public void Hide()
	{
		if ( _renderer is null || !_shown ) return;
		_renderer.Enabled = false;
		_shown = false;
	}

	// The buffer and the kept vertices for at least wanted records: segment k joins record k to k + 1 (six vertices,
	// each pointing at its own record and the other end's)
	void Make( int wanted, Material line )
	{
		var capacity = Math.Max( (wanted + RecordStep - 1) / RecordStep * RecordStep, RecordStep );
		_capacity = capacity;
		_records?.Dispose();
		_records = new GpuBuffer<Vector4>( capacity * 4, GpuBuffer.UsageFlags.Structured, "Picasso fx bands" );
		_data.Clear();
		for ( int i = 0; i < capacity * 4; i++ ) _data.Add( Vector4.Zero );
		_drawnBefore = 0;

		var vertices = new List<Vertex>();
		for ( int k = 0; k + 1 < capacity; k++ )
		{
			vertices.Add( Corner( k, k + 1, -1f ) );
			vertices.Add( Corner( k + 1, k, -1f ) );
			vertices.Add( Corner( k + 1, k, 1f ) );
			vertices.Add( Corner( k, k + 1, -1f ) );
			vertices.Add( Corner( k + 1, k, 1f ) );
			vertices.Add( Corner( k, k + 1, 1f ) );
		}

		var mesh = new Mesh( line );
		mesh.CreateVertexBuffer<Vertex>( vertices.Count, Vertex.Layout, vertices );
		// A unit box: the child's scale makes it the box round what is drawn
		mesh.Bounds = new BBox( new Vector3( -1f, -1f, -1f ), new Vector3( 1f, 1f, 1f ) );
		_renderer.Model = new ModelBuilder().AddMesh( mesh ).Create();
		_renderer.Attributes.Set( "FxRecords", _records );
		_renderer.Attributes.Set( "FxAdditive", _additive );
	}

	// One kept vertex: its record, the segment's other end and its side
	static Vertex Corner( int record, int other, float side )
	{
		var v = new Vertex();
		v.TexCoord0 = new Vector4( side, 0f, 0f, 0f );
		v.TexCoord1 = new Vector4( record, other, 0f, 0f );
		return v;
	}
}
