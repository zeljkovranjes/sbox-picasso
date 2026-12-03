/// <summary>
/// Plays strokes (<see cref="PicassoItemPaintStroke"/>) back onto a canvas (<see cref="PicassoPaintRaster"/>), in order,
/// a share at a time (<see cref="Step"/>) so a long paint job spreads over frames: each step lays points until it has
/// touched about as many texels as it was given. The same tools, softness, seed and points lay exactly the dabs they
/// laid when painted; each stroke lays as its place in the list plus one (the texels' stroke ids), with its finish,
/// opacity and width, on its own body part (<see cref="PicassoItemPaintStroke.Part"/>) or the canvas's.
/// </summary>
public sealed class PicassoItemPaintPlayer
{
	PicassoPaintTools _tools = new PicassoPaintTools();
	PicassoPaintRaster _raster;
	List<PicassoItemPaintStroke> _strokes = new List<PicassoItemPaintStroke>();
	// The places in the list to lay (each stroke's id is its place plus one)
	List<int> _order = new List<int>();
	int _part;
	int _stroke;
	int _point;
	bool _begun;
	// The next row a fill being laid fills (a fill is laid in bands of rows: a whole one is too much for a frame)
	int _fillRow;
	PicassoPaintStrokeRun _run = new PicassoPaintStrokeRun();
	PicassoPaintBrush _brush = new PicassoPaintBrush();

	/// <summary>Whether every stroke has been laid.</summary>
	public bool Done => _stroke >= _order.Count;

	/// <summary>Starts laying <paramref name="strokes"/> on <paramref name="raster"/> (part <paramref name="part"/> of its mask).</summary>
	public void Start( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part ) => StartOnly( raster, strokes, part, null );

	/// <summary>
	/// Starts laying the strokes of <paramref name="strokes"/> at the places in <paramref name="only"/> (null: all),
	/// each still numbered by its place in the whole list.
	/// </summary>
	public void StartOnly( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part, List<int> only )
	{
		_raster = raster;
		_strokes.Clear();
		if ( strokes is not null ) _strokes.AddRange( strokes );
		_order.Clear();
		if ( only is null )
			for ( int i = 0; i < _strokes.Count; i++ ) _order.Add( i );
		else _order.AddRange( only );
		_part = part;
		_stroke = 0;
		_point = 0;
		_begun = false;
		_fillRow = 0;
	}

	/// <summary>Adds strokes to lay after the ones waiting (the canvas keeps its paint), numbered after them.</summary>
	public void Append( List<PicassoItemPaintStroke> strokes, int part )
	{
		if ( Done )
		{
			_strokes.Clear();
			_order.Clear();
			_stroke = 0;
			_point = 0;
			_begun = false;
			_fillRow = 0;
		}
		_part = part;
		foreach ( var stroke in strokes )
		{
			_order.Add( _strokes.Count );
			_strokes.Add( stroke );
		}
	}

	/// <summary>Lays points until about <paramref name="texels"/> texels are touched; true once every stroke is laid.</summary>
	public bool Step( float texels )
	{
		var spent = 0f;
		while ( !Done && spent < texels )
		{
			var place = _order[_stroke];
			var stroke = _strokes[place];
			var part = stroke.Part > 0 ? stroke.Part : _part;
			if ( !_begun )
			{
				Use( stroke );
				_raster.BeginStroke( place + 1, stroke.Opacity, stroke.Finish );
				_begun = true;
				_point = 0;
				_fillRow = 0;
				if ( !stroke.Fills ) _run.Begin( _raster, _brush, part, stroke.Seed );
			}

			// A fill is laid a band of rows at a time, each row counted as its texels
			if ( stroke.Fills )
			{
				var size = _raster.Size;
				var rows = Math.Max( 1, (int)((texels - spent) / size) );
				var last = Math.Min( size - 1, _fillRow + rows - 1 );
				_raster.FillRows( part, _brush.Colour(), _fillRow, last );
				spent += (last - _fillRow + 1) * size;
				_fillRow = last + 1;
				if ( _fillRow >= size ) Next();
				continue;
			}

			var points = stroke.Points ?? "";
			if ( _point >= PicassoItemPaintPoints.Count( points ) )
			{
				Next();
				continue;
			}

			var u = PicassoItemPaintPoints.Read( points, _point, 0 );
			var v = PicassoItemPaintPoints.Read( points, _point, 1 );
			var r = PicassoItemPaintPoints.Read( points, _point, 2 );
			_point++;
			if ( u < 0 || v < 0 || r < 0 ) continue;
			var cu = PicassoItemPaintPoints.CoordinateOf( u );
			var cv = PicassoItemPaintPoints.CoordinateOf( v );
			var radius = PicassoItemPaintPoints.RadiusOf( r ) * Scale( stroke );
			spent += _run.Cost( cu, cv, radius );
			_run.Add( cu, cv, radius );
		}
		return Done;
	}

	/// <summary>How much wider a stroke lays than painted (kept within 0.25 to 4 times).</summary>
	public static float Scale( PicassoItemPaintStroke stroke ) => stroke.Scale <= 0f ? 1f : Math.Clamp( stroke.Scale, 0.25f, 4f );

	/// <summary>Sets <paramref name="brush"/> to paint as <paramref name="stroke"/> was painted.</summary>
	public static void Dress( PicassoPaintBrush brush, PicassoItemPaintStroke stroke, PicassoPaintTools tools )
	{
		brush.Tool = tools.Find( stroke.Tool );
		brush.Softness = Math.Clamp( stroke.Softness, 0f, 1f );
		var hex = stroke.Colour ?? "";
		brush.Red = Channel( hex, 0 );
		brush.Green = Channel( hex, 1 );
		brush.Blue = Channel( hex, 2 );
	}

	void Use( PicassoItemPaintStroke stroke ) => Dress( _brush, stroke, _tools );

	void Next()
	{
		_stroke++;
		_point = 0;
		_begun = false;
	}

	// One channel (0 red, 1 green, 2 blue) of "#rrggbb", 0 to 1; white when unreadable
	static float Channel( string hex, int channel )
	{
		var at = 1 + channel * 2;
		if ( hex.Length < 7 || hex[0] != '#' ) return 1f;
		var high = Hex( hex[at] );
		var low = Hex( hex[at + 1] );
		return high < 0 || low < 0 ? 1f : (high * 16 + low) / 255f;
	}

	static int Hex( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}
}
