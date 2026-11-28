/// <summary>
/// The flat glowing ribbons a run draws for the effect-code additions: sprites' trails, connecting lines, spring
/// chains (and later lightning and recorded trails). Each ribbon's points carry their own colour and width, filled a
/// frame at a time (<see cref="Begin"/>, <see cref="Point"/>, <see cref="End"/>, then <see cref="Draw"/>); ribbons not
/// filled this frame don't draw. They are drawn by <see cref="PicassoFxBands"/> on a child object carrying the
/// effect's tags (the menu studio shows them, your own first-person camera doesn't: <see cref="HideFromViewer"/>). The
/// point lists are kept, so a frame allocates nothing once warm; the child goes with the component.
/// </summary>
public sealed class PicassoFxRibbons : Component
{
	/// <summary>Ribbons a run may hold at most (every cap is far below this together).</summary>
	public const int MostRibbons = 256;

	List<List<Vector3>> _points = new List<List<Vector3>>();
	List<List<Color>> _colours = new List<List<Color>>();
	List<List<float>> _widths = new List<List<float>>();
	PicassoFxBands _bands = new PicassoFxBands();
	int _used;
	int _open = -1;

	/// <summary>Ribbons filled this frame.</summary>
	public int Used => _used;

	/// <summary>Starts this frame's ribbons: none yet.</summary>
	public void Clear()
	{
		_used = 0;
		_open = -1;
	}

	/// <summary>Starts a new ribbon; false when the run holds <see cref="MostRibbons"/> already.</summary>
	public bool Begin()
	{
		if ( _used >= MostRibbons ) return false;
		if ( _used == _points.Count )
		{
			_points.Add( new List<Vector3>() );
			_colours.Add( new List<Color>() );
			_widths.Add( new List<float>() );
		}
		_open = _used++;
		_points[_open].Clear();
		_colours[_open].Clear();
		_widths[_open].Clear();
		return true;
	}

	/// <summary>Adds a point to the ribbon begun last (not finite: left out).</summary>
	public void Point( Vector3 at, Color colour, float width )
	{
		if ( _open < 0 || !PicassoFxCaps.Finite( at ) ) return;
		_points[_open].Add( at );
		_colours[_open].Add( colour );
		_widths[_open].Add( float.IsFinite( width ) ? Math.Clamp( width, 0.01f, PicassoFxLayer.MaxWidth * 4f ) : 0.1f );
	}

	/// <summary>Ends the ribbon begun last.</summary>
	public void End() => _open = -1;

	/// <summary>Hides every ribbon from your own first-person camera, or shows them again.</summary>
	public void HideFromViewer( bool hide ) => _bands.HideFromViewer( hide );

	/// <summary>Every ribbon glowing (adds light, how they start) or covering what is behind it by its colour's alpha.</summary>
	public void Blend( bool additive ) => _bands.Additive( additive );

	/// <summary>Builds every ribbon filled this frame; the rest don't draw.</summary>
	public void Draw()
	{
		if ( !Enabled ) return;
		// A record a point and a break after each ribbon
		var records = 0;
		for ( int i = 0; i < _used; i++ )
			if ( _points[i].Count >= 2 ) records += _points[i].Count + 1;

		_bands.Begin( records );
		for ( int i = 0; i < _used; i++ )
		{
			var points = _points[i];
			if ( points.Count < 2 ) continue;
			var colours = _colours[i];
			var widths = _widths[i];
			var last = points.Count - 1;
			for ( int k = 0; k <= last; k++ ) _bands.Point( points[k], points[Math.Min( k + 1, last )] - points[Math.Max( k - 1, 0 )], widths[k] * 0.5f, colours[k] );
			_bands.Break();
		}
		_bands.End();
	}

	protected override void OnEnabled() => _bands.Open( GameObject, "Picasso effect ribbons" );

	protected override void OnDisabled() => _bands.Close();
}
