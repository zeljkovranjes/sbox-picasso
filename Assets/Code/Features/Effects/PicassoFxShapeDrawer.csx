/// <summary>
/// Draws a <c>Draw( shape )</c> layer in 3D on the body: each stroke as a line (a loop closes on itself), each filled
/// stroke also as hatch lines laid edge to edge across it, each tube as a round line, each box and ball as a tinted dev
/// model. The lines and models are made when the shape changes (its <see cref="PicassoFxShape.Version"/>), and only
/// moved each frame, in place, so a still shape allocates nothing.
/// </summary>
public sealed class PicassoFxShapeDrawer
{
	public const int MaxLines = 64;
	const string BoxModel = "models/dev/box.vmdl";
	const string BallModel = "models/dev/sphere.vmdl";
	// The dev models' sizes, in inches
	const float BoxSize = 50f;
	const float BallSize = 64f;
	// Hatch lines are this much wider than their spacing, so the fill has no gaps
	const float HatchOverlap = 1.15f;

	GameObject _root;
	List<LineRenderer> _lines = new List<LineRenderer>();
	List<GameObject> _solids = new List<GameObject>();
	PicassoFxShapeGeometry _geometry = new PicassoFxShapeGeometry();

	int _shapeId = -1;
	int _version = -1;
	int _strokeLines;
	int _hatchLines;
	int _tubeLines;
	float _hatchSpacing;

	// What was applied last, so the style is only set when it changes
	Color _colour;
	float _width = -1f;
	int _additive = -1;
	float _inches = -1f;

	public PicassoFxShapeDrawer( GameObject root )
	{
		_root = root;
	}

	public void Draw( PicassoFxLayer layer, Vector3 place, Rotation turn, float inches, float bodyScale )
	{
		var shape = layer.Shape;
		if ( shape is null ) return;
		if ( shape.Id != _shapeId || shape.Version != _version ) Rebuild( shape );
		Style( layer, inches, bodyScale );

		var line = 0;
		for ( int s = 0; s < shape.StrokeCount && line < _strokeLines; s++, line++ )
		{
			var points = _lines[line].VectorPoints;
			var start = shape.StrokeStarts[s];
			var end = shape.StrokeEnd( s );
			for ( int i = start; i < end; i++ ) points[i - start] = At( shape.Xs[i], shape.Ys[i], shape.Zs[i], place, turn, inches );
			if ( shape.StrokeKinds[s] != PicassoFxShape.Open ) points[end - start] = points[0];
		}

		for ( int h = 0; h < _hatchLines; h++, line++ )
		{
			var points = _lines[line].VectorPoints;
			var y = _geometry.HatchY[h];
			points[0] = At( _geometry.HatchFrom[h], y, 0f, place, turn, inches );
			points[1] = At( _geometry.HatchTo[h], y, 0f, place, turn, inches );
		}

		var solid = 0;
		for ( int k = 0; k < shape.SolidKinds.Count; k++ )
		{
			var v = shape.Solids;
			var at = k * 7;
			if ( shape.SolidKinds[k] == PicassoFxShape.SolidTube )
			{
				if ( line >= _lines.Count ) continue;
				var points = _lines[line++].VectorPoints;
				points[0] = At( v[at], v[at + 1], v[at + 2], place, turn, inches );
				points[1] = At( v[at + 3], v[at + 4], v[at + 5], place, turn, inches );
				continue;
			}

			var o = _solids[solid++];
			o.WorldPosition = At( v[at], v[at + 1], v[at + 2], place, turn, inches );
			o.WorldRotation = turn;
			o.WorldScale = shape.SolidKinds[k] == PicassoFxShape.SolidBox
				? new Vector3( v[at + 5], v[at + 3], v[at + 4] ) * (inches / BoxSize)
				: Vector3.One * (v[at + 6] * 2f * inches / BallSize);
		}
	}

	// The shape's frame (x right, y up, z out) into the world
	static Vector3 At( float x, float y, float z, Vector3 place, Rotation turn, float inches ) => place + turn * new Vector3( z * inches, -x * inches, y * inches );

	void Rebuild( PicassoFxShape shape )
	{
		_shapeId = shape.Id;
		_version = shape.Version;
		shape.Settle();
		_geometry.Use( shape );

		var tubes = 0;
		var models = 0;
		for ( int k = 0; k < shape.SolidKinds.Count; k++ )
		{
			if ( shape.SolidKinds[k] == PicassoFxShape.SolidTube ) tubes++;
			else models++;
		}

		_strokeLines = Math.Min( shape.StrokeCount, MaxLines );
		_hatchLines = _geometry.HatchY.Count;
		_tubeLines = tubes;
		_hatchSpacing = _hatchLines > 1 ? MathF.Abs( _geometry.HatchY[_hatchLines - 1] - _geometry.HatchY[0] ) / (PicassoFxShapeGeometry.HatchRows - 1) : 0.1f;

		var wanted = _strokeLines + _hatchLines + _tubeLines;
		while ( _lines.Count < wanted )
		{
			var made = _root.Components.Create<LineRenderer>();
			made.UseVectorPoints = true;
			made.VectorPoints = new List<Vector3>();
			made.Lighting = false;
			made.CastShadows = false;
			_lines.Add( made );
		}

		for ( int i = 0; i < _lines.Count; i++ ) _lines[i].Enabled = i < wanted;

		for ( int s = 0; s < _strokeLines; s++ )
		{
			var count = shape.StrokeEnd( s ) - shape.StrokeStarts[s] + (shape.StrokeKinds[s] != PicassoFxShape.Open ? 1 : 0);
			Size( _lines[s], count );
			_lines[s].Face = SceneLineObject.FaceMode.Camera;
		}

		for ( int i = _strokeLines; i < wanted; i++ )
		{
			Size( _lines[i], 2 );
			_lines[i].Face = i >= _strokeLines + _hatchLines ? SceneLineObject.FaceMode.Cylinder : SceneLineObject.FaceMode.Camera;
		}

		while ( _solids.Count > models )
		{
			_solids[_solids.Count - 1].Destroy();
			_solids.RemoveAt( _solids.Count - 1 );
		}

		var solid = 0;
		for ( int k = 0; k < shape.SolidKinds.Count; k++ )
		{
			if ( shape.SolidKinds[k] == PicassoFxShape.SolidTube ) continue;
			if ( solid >= _solids.Count )
			{
				var o = new GameObject( _root, true, "Picasso effect solid" );
				o.NetworkMode = NetworkMode.Never;
				o.Flags = o.Flags | GameObjectFlags.NotSaved;
				var made = o.Components.Create<ModelRenderer>();
				made.RenderType = ModelRenderer.ShadowRenderType.Off;
				_solids.Add( o );
			}

			var renderer = _solids[solid++].Components.Get<ModelRenderer>();
			renderer.Model = Model.Load( shape.SolidKinds[k] == PicassoFxShape.SolidBox ? BoxModel : BallModel );
		}

		_width = -1f;
		_additive = -1;
	}

	static void Size( LineRenderer line, int count )
	{
		var points = line.VectorPoints;
		while ( points.Count < count ) points.Add( Vector3.Zero );
		while ( points.Count > count ) points.RemoveAt( points.Count - 1 );
	}

	void Style( PicassoFxLayer layer, float inches, float bodyScale )
	{
		var width = layer.Width * bodyScale;
		var additive = layer.Solid ? 0 : 1;
		var c = layer.Colour;
		if ( width == _width && additive == _additive && inches == _inches && c.r == _colour.r && c.g == _colour.g && c.b == _colour.b && c.a == _colour.a ) return;
		_width = width;
		_additive = additive;
		_inches = inches;
		_colour = c;

		var hatchWidth = _hatchSpacing * inches * HatchOverlap;
		var lines = _strokeLines + _hatchLines + _tubeLines;
		for ( int i = 0; i < lines; i++ )
		{
			var line = _lines[i];
			line.Color = c;
			line.Additive = additive == 1;
			line.Opaque = additive == 0 && c.a >= 1f;
			line.StartCap = SceneLineObject.CapStyle.Rounded;
			line.EndCap = SceneLineObject.CapStyle.Rounded;
			line.Width = i < _strokeLines ? width : hatchWidth;
		}

		// A tube is as thick as its radius says
		var shape = layer.Shape;
		var tube = _strokeLines + _hatchLines;
		for ( int k = 0; k < shape.SolidKinds.Count && tube < lines; k++ )
		{
			if ( shape.SolidKinds[k] == PicassoFxShape.SolidTube ) _lines[tube++].Width = shape.Solids[k * 7 + 6] * 2f * inches;
		}

		foreach ( var o in _solids ) o.Components.Get<ModelRenderer>().Tint = c;
	}
}
