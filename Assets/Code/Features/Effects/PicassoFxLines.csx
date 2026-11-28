/// <summary>
/// Lines an effect draws (a drawn shape's strokes, hatching and tubes; tracers), drawn by <see cref="PicassoFxBands"/>
/// the moment <see cref="Draw"/> is called. The engine's <c>LineRenderer</c> reads its points in PreRender, which runs
/// before the effects are placed (FinishUpdate), so its lines always showed where the joint was a frame before; these
/// show where it is. Set the lines (<see cref="Use"/>, <see cref="Points"/>, <see cref="Size"/>, <see cref="Set"/>,
/// <see cref="Show"/>), then <see cref="Draw"/> once a frame. Each line is a flat band facing the camera, or lying flat
/// along a given side (<see cref="Flat"/>: a fill's rows, tiling its plane); a tube is a band as wide as it is thick
/// (lines are unlit, so it looks the same). The bands' child object comes and goes with
/// the component (a hidden layer or effect disables it) and carries the effect's tags, so the menu studio shows them
/// and your own first-person camera doesn't (<see cref="HideFromViewer"/>); the points stay, so nothing is allocated
/// per frame.
/// </summary>
public sealed class PicassoFxLines : Component
{
	List<List<Vector3>> _points = new List<List<Vector3>>();
	List<Color> _colours = new List<Color>();
	List<float> _widths = new List<float>();
	List<bool> _shown = new List<bool>();
	List<Vector3> _sides = new List<Vector3>();
	PicassoFxBands _bands = new PicassoFxBands();

	/// <summary>How many lines it holds.</summary>
	public int Count => _points.Count;

	/// <summary>Holds at least <paramref name="count"/> lines (new ones empty and hidden) and hides those past it.</summary>
	public void Use( int count )
	{
		while ( _points.Count < count )
		{
			_points.Add( new List<Vector3>() );
			_colours.Add( Color.White );
			_widths.Add( 1f );
			_shown.Add( false );
			_sides.Add( Vector3.Zero );
		}

		for ( int i = count; i < _shown.Count; i++ ) _shown[i] = false;
	}

	/// <summary>Line <paramref name="line"/>'s points (world), set in place.</summary>
	public List<Vector3> Points( int line ) => _points[line];

	/// <summary>Gives line <paramref name="line"/> exactly <paramref name="count"/> points (new ones at zero).</summary>
	public void Size( int line, int count )
	{
		var points = _points[line];
		while ( points.Count < count ) points.Add( Vector3.Zero );
		while ( points.Count > count ) points.RemoveAt( points.Count - 1 );
	}

	/// <summary>Line <paramref name="line"/>'s colour and width (inches).</summary>
	public void Set( int line, Color colour, float width )
	{
		_colours[line] = colour;
		_widths[line] = width;
	}

	/// <summary>Shows or hides line <paramref name="line"/>.</summary>
	public void Show( int line, bool shown ) => _shown[line] = shown;

	/// <summary>
	/// Lays line <paramref name="line"/> flat along <paramref name="side"/> (a unit direction across it, world), or
	/// faces it to the camera again (<see cref="Vector3.Zero"/>, how a line starts).
	/// </summary>
	public void Flat( int line, Vector3 side ) => _sides[line] = side;

	/// <summary>Every line glowing (adds light) or covering what is behind it by its colour's alpha.</summary>
	public void Blend( bool additive ) => _bands.Additive( additive );

	/// <summary>Hides every line from your own first-person camera, or shows them again.</summary>
	public void HideFromViewer( bool hide ) => _bands.HideFromViewer( hide );

	/// <summary>Builds every shown line from its points now, for this frame.</summary>
	public void Draw()
	{
		if ( !Enabled ) return;
		// A record a point and a break after each line
		var records = 0;
		for ( int i = 0; i < _points.Count; i++ )
			if ( _shown[i] && _points[i].Count >= 2 ) records += _points[i].Count + 1;

		_bands.Begin( records );
		for ( int i = 0; i < _points.Count; i++ )
		{
			var points = _points[i];
			if ( !_shown[i] || points.Count < 2 ) continue;
			var last = points.Count - 1;
			var half = _widths[i] * 0.5f;
			var colour = _colours[i];
			_bands.Side( _sides[i] );
			for ( int k = 0; k <= last; k++ ) _bands.Point( points[k], points[Math.Min( k + 1, last )] - points[Math.Max( k - 1, 0 )], half, colour );
			_bands.Break();
		}
		_bands.End();
	}

	protected override void OnEnabled() => _bands.Open( GameObject, "Picasso effect lines" );

	protected override void OnDisabled() => _bands.Close();
}
