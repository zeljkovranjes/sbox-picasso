/// <summary>
/// Draws an effect's tracers (<see cref="PicassoFxTracers"/>): a pool of glowing lines made on the first tracer, under
/// the effect's root, each set from its streak every frame (tail to head, fading) and hidden when unused.
/// </summary>
public sealed class PicassoFxTracerDrawer
{
	GameObject _root;
	List<LineRenderer> _lines = new List<LineRenderer>();
	List<GameObject> _objects = new List<GameObject>();

	public PicassoFxTracerDrawer( GameObject root )
	{
		_root = root;
	}

	public void Draw( PicassoFxTracers tracers, float scale )
	{
		if ( tracers.Count == 0 && _lines.Count == 0 ) return;
		if ( _lines.Count == 0 ) Make();

		for ( int i = 0; i < _lines.Count; i++ )
		{
			var shown = i < tracers.Count;
			if ( _objects[i].Enabled != shown ) _objects[i].Enabled = shown;
			if ( !shown ) continue;

			var from = tracers.From[i];
			var way = tracers.To[i] - from;
			var line = _lines[i];
			var points = line.VectorPoints;
			points[0] = from + way * tracers.Tail( i );
			points[1] = from + way * tracers.Head( i );
			var c = tracers.Colour[i];
			line.Color = new Color( c.r, c.g, c.b, c.a * tracers.Alpha( i ) );
			line.Width = tracers.Width[i] * scale;
		}
	}

	void Make()
	{
		for ( int i = 0; i < PicassoFxTracers.Most; i++ )
		{
			var o = new GameObject( _root, false, "Picasso tracer" );
			o.NetworkMode = NetworkMode.Never;
			o.Flags = o.Flags | GameObjectFlags.NotSaved;
			var line = o.Components.Create<LineRenderer>();
			line.UseVectorPoints = true;
			line.VectorPoints = new List<Vector3> { Vector3.Zero, Vector3.Zero };
			line.Additive = true;
			line.Opaque = false;
			line.Lighting = false;
			line.CastShadows = false;
			line.StartCap = SceneLineObject.CapStyle.Rounded;
			line.EndCap = SceneLineObject.CapStyle.Rounded;
			_lines.Add( line );
			_objects.Add( o );
		}
	}
}
