/// <summary>
/// Lines drawn in the 3D view over everything (gizmos, the paint brush's ring), made of real line renderers so the
/// menu's studio camera sees them: it only draws objects with its tag, and the engine's debug overlay has no tags.
/// Each frame: <see cref="Begin"/>, add lines, rings and cones, then <see cref="End"/>, which hides what wasn't drawn
/// again. Renderers are pooled, each keeps its own points list (the renderer re-reads it every frame), and colours
/// and widths are only set when they change, so a steady drawing allocates nothing. Lines are local: never networked,
/// never saved. <see cref="Destroy"/> when done.
/// </summary>
public sealed class PicassoLines
{
	/// <summary>The tag the menu's studio camera draws (PicassoMenuStudio's): lines for the menu's view carry it.</summary>
	public const string StudioTag = "picasso-studio";

	string _name;
	string _tag;
	GameObject _root;
	List<LineRenderer> _lines = new List<LineRenderer>();
	List<List<Vector3>> _points = new List<List<Vector3>>();
	List<Color> _colours = new List<Color>();
	List<float> _starts = new List<float>();
	List<float> _ends = new List<float>();
	int _used;

	/// <param name="name">The holder object's name.</param>
	/// <param name="tag">A tag the camera draws (the studio's); "" for none.</param>
	public PicassoLines( string name, string tag )
	{
		_name = name;
		_tag = tag;
	}

	/// <summary>Starts this frame's drawing.</summary>
	public void Begin()
	{
		_used = 0;
	}

	/// <summary>A straight line, <paramref name="width"/> world units wide.</summary>
	public void Line( Vector3 from, Vector3 to, Color colour, float width )
	{
		var points = Next( colour, width, width );
		points.Add( from );
		points.Add( to );
	}

	/// <summary>A cone (an arrow's head): <paramref name="width"/> wide at its base, a point at its tip, facing the camera.</summary>
	public void Cone( Vector3 from, Vector3 to, Color colour, float width )
	{
		var points = Next( colour, width, 0f );
		points.Add( from );
		points.Add( to );
	}

	/// <summary>A circle round <paramref name="centre"/>, square to <paramref name="axis"/>, of <paramref name="segments"/> pieces.</summary>
	public void Ring( Vector3 centre, Vector3 axis, float radius, Color colour, float width, int segments )
	{
		var other = MathF.Abs( axis.z ) < 0.9f ? Vector3.Up : Vector3.Forward;
		var u = Vector3.Cross( axis, other ).Normal;
		var v = Vector3.Cross( axis, u ).Normal;
		var points = Next( colour, width, width );
		for ( int i = 0; i <= segments; i++ )
		{
			var angle = i * MathF.PI * 2f / segments;
			points.Add( centre + (u * MathF.Cos( angle ) + v * MathF.Sin( angle )) * radius );
		}
	}

	/// <summary>Hides every line not drawn since <see cref="Begin"/>.</summary>
	public void End()
	{
		for ( int i = _used; i < _lines.Count; i++ )
			if ( _lines[i].IsValid() && _lines[i].Enabled ) _lines[i].Enabled = false;
	}

	/// <summary>Hides every line (nothing to draw this frame).</summary>
	public void Hide()
	{
		Begin();
		End();
	}

	/// <summary>Removes the lines for good.</summary>
	public void Destroy()
	{
		if ( _root.IsValid() ) _root.Destroy();
		_root = null;
		_lines.Clear();
		_points.Clear();
		_colours.Clear();
		_starts.Clear();
		_ends.Clear();
		_used = 0;
	}

	// The next pooled line, its points emptied for filling, its colour and widths set if they changed
	List<Vector3> Next( Color colour, float start, float end )
	{
		if ( !_root.IsValid() )
		{
			Destroy();
			_root = new GameObject( true, _name );
			_root.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_root.NetworkMode = NetworkMode.Never;
			if ( _tag != "" ) _root.Tags.Add( _tag );
		}

		if ( _used == _lines.Count )
		{
			var made = _root.Components.Create<LineRenderer>();
			made.UseVectorPoints = true;
			made.VectorPoints = new List<Vector3>();
			made.Lighting = false;
			made.CastShadows = false;
			made.Opaque = true;
			made.RenderOptions.Game = false;
			made.RenderOptions.Overlay = true;
			_lines.Add( made );
			_points.Add( made.VectorPoints );
			_colours.Add( Color.Transparent );
			_starts.Add( -1f );
			_ends.Add( -1f );
		}

		var line = _lines[_used];
		if ( !line.Enabled ) line.Enabled = true;
		if ( !Same( _colours[_used], colour ) )
		{
			_colours[_used] = colour;
			line.Color = colour;
		}
		if ( MathF.Abs( _starts[_used] - start ) > start * 0.02f + 0.0001f || MathF.Abs( _ends[_used] - end ) > end * 0.02f + 0.0001f )
		{
			_starts[_used] = start;
			_ends[_used] = end;
			line.Width = start == end ? new Curve( new Curve.Frame( 0f, start ) ) : new Curve( new Curve.Frame( 0f, start ), new Curve.Frame( 1f, end ) );
		}
		var points = _points[_used];
		points.Clear();
		_used++;
		return points;
	}

	static bool Same( Color a, Color b ) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
}
