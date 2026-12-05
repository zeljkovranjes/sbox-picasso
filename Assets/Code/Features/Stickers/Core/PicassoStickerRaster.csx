/// <summary>
/// Draws a <see cref="PicassoStickerDesign"/> into the two pictures the sticker shader reads, square canvases over the
/// sticker units -<see cref="Extent"/> to <see cref="Extent"/> (room for a border round the -1 to 1 artwork):
/// <list type="bullet">
/// <item><see cref="Colour"/>: its print, RGBA with premultiplied alpha (so it filters cleanly), the lenticular back image
/// beside the front (twice as wide) when it has one;</item>
/// <item><see cref="Info"/>: R its signed distance field (0.5 on the outline, rising inside; <see cref="DistanceRange"/>
/// sticker units from 0 to 1), which the shader cuts the die-cut border, the edge highlight and the wear from; G where the
/// material shows (its foil layers, or its light ink when it has none); B 0; A 255.</item>
/// </list>
/// Done in steps like <see cref="PicassoShapeRaster"/>; <see cref="Run"/> does it all. <see cref="BeginPrint"/> draws the
/// front print alone (no back, field, info or border path): a picker's picture, a fraction of the work.
/// </summary>
public sealed class PicassoStickerRaster
{
	public const float Extent = 1.2f;
	public const float DistanceRange = 0.6f;

	public int Size { get; private set; }
	public int ColourWidth { get; private set; }
	public byte[] Colour { get; private set; }
	public byte[] Info { get; private set; }
	public bool Done { get; private set; }
	public List<string> Errors { get; private set; } = new List<string>();
	/// <summary>The border's outline as a closed loop of sticker-unit points (x,y pairs), for effects run round it.</summary>
	public List<float> BorderPath { get; private set; } = new List<float>();

	PicassoStickerDesign _design;
	PicassoShapeRaster _shape = new PicassoShapeRaster();
	PicassoShapeDistance _distance;
	PicassoShapeMask _union;
	float[] _front;
	float[] _back;
	float[] _foil;
	bool _anyFoil;
	int _layer;
	int _stage;
	int _row;
	bool _shapeStarted;
	bool _print;

	/// <summary>Whether only the front print is drawn (<see cref="BeginPrint"/>): <see cref="Info"/> stays null.</summary>
	public bool PrintOnly => _print;

	public void Begin( PicassoStickerDesign design, int size ) => Start( design, size, false );

	/// <summary>Starts drawing the front print alone, the same pixels <see cref="Begin"/> prints there.</summary>
	public void BeginPrint( PicassoStickerDesign design, int size ) => Start( design, size, true );

	void Start( PicassoStickerDesign design, int size, bool print )
	{
		_design = design;
		_print = print;
		Size = size;
		Done = false;
		Colour = null;
		Info = null;
		_distance = null;
		Errors = new List<string>();
		BorderPath = new List<float>();
		var hasBack = !print && design.HasBack();
		ColourWidth = hasBack ? size * 2 : size;
		_front = new float[size * size * 4];
		_back = hasBack ? new float[size * size * 4] : null;
		_foil = new float[size * size];
		_union = new PicassoShapeMask( size );
		_anyFoil = false;
		foreach ( var layer in design.Layers )
		{
			if ( layer.Foil ) _anyFoil = true;
		}

		_layer = 0;
		_stage = 0;
		_row = 0;
		_shapeStarted = false;
	}

	public void Run()
	{
		while ( !Step( 1 << 30 ) ) { }
	}

	/// <summary>Does about <paramref name="budget"/> pixels of work; true once both pictures are ready.</summary>
	public bool Step( int budget )
	{
		var spent = 0;
		while ( !Done && spent < budget )
		{
			if ( _stage == 0 ) spent += LayerStep( budget - spent );
			else if ( _stage == 1 )
			{
				if ( _distance is null )
				{
					_distance = new PicassoShapeDistance();
					var reach = (int)Math.Ceiling( DistanceRange * 0.5f * Size / ( 2f * Extent ) ) + 2;
					_distance.Begin( _union, reach );
				}

				_distance.Step( budget - spent );
				spent += budget - spent;
				if ( _distance.Done ) Pack();
			}
			else if ( _stage == 2 ) spent += PackStep( budget - spent );
			else
			{
				if ( !_print ) BorderPath = Trace();
				Done = true;
			}
		}

		return Done;
	}

	// On to packing the pictures (a print alone has no field to wait for)
	void Pack()
	{
		_stage = 2;
		_row = 0;
		Colour = new byte[ColourWidth * Size * 4];
		if ( !_print ) Info = new byte[Size * Size * 4];
	}

	int LayerStep( int budget )
	{
		if ( _layer >= _design.Layers.Count )
		{
			if ( _print ) Pack();
			else _stage = 1;
			return 1;
		}

		var layer = _design.Layers[_layer];
		// A print shows the front: the back's layers aren't on it
		if ( _print && layer.Back )
		{
			_layer++;
			return 1;
		}

		if ( !_shapeStarted )
		{
			_shapeStarted = true;
			_shape.Begin( layer.Shape, Size, Extent );
			_row = -1;
		}

		if ( !_shape.Done )
		{
			_shape.Step( budget );
			if ( !_shape.Done ) return budget;
			foreach ( var e in _shape.Errors ) Errors.Add( $"Layer {_layer + 1}: {e}" );
		}

		var mask = _shape.Mask;
		if ( _row < 0 ) _row = mask.MinY;
		var spent = 0;
		var r = PicassoStickerMaterials.Channel( layer.Colour, 0 );
		var g = PicassoStickerMaterials.Channel( layer.Colour, 1 );
		var b = PicassoStickerMaterials.Channel( layer.Colour, 2 );
		var opacity = layer.Opacity;
		var into = layer.Back && _back is not null ? _back : _front;
		var foilLayer = layer.Foil;
		var size = Size;
		while ( !mask.IsEmpty() && _row <= mask.MaxY && spent < budget )
		{
			var first = -1;
			var last = -1;
			for ( var x = mask.MinX; x <= mask.MaxX; x++ )
			{
				var i = _row * size + x;
				var a = mask.Data[i] * opacity;
				if ( a <= 0f ) continue;
				var k = 1f - a;
				var p = i * 4;
				into[p] = r * a + into[p] * k;
				into[p + 1] = g * a + into[p + 1] * k;
				into[p + 2] = b * a + into[p + 2] * k;
				var alpha = a + into[p + 3] * k;
				into[p + 3] = alpha;
				_foil[i] = foilLayer ? a + _foil[i] * k : _foil[i] * k;
				if ( alpha > _union.Data[i] ) _union.Data[i] = alpha;
				if ( first < 0 ) first = x;
				last = x;
			}

			if ( first >= 0 ) _union.Include( first, last, _row );
			spent += mask.MaxX - mask.MinX + 1;
			_row++;
		}

		if ( mask.IsEmpty() || _row > mask.MaxY )
		{
			_layer++;
			_shapeStarted = false;
		}

		return Math.Max( spent, 1 );
	}

	int PackStep( int budget )
	{
		var spent = 0;
		var size = Size;
		var toUnits = 2f * Extent / size;
		while ( _row < size && spent < budget )
		{
			var y = _row;
			for ( var x = 0; x < size; x++ )
			{
				var i = y * size + x;
				var p = i * 4;
				var c = ( y * ColourWidth + x ) * 4;
				Colour[c] = Byte( _front[p] );
				Colour[c + 1] = Byte( _front[p + 1] );
				Colour[c + 2] = Byte( _front[p + 2] );
				Colour[c + 3] = Byte( _front[p + 3] );
				if ( _print ) continue;
				if ( _back is not null )
				{
					var cb = ( y * ColourWidth + size + x ) * 4;
					Colour[cb] = Byte( _back[p] );
					Colour[cb + 1] = Byte( _back[p + 1] );
					Colour[cb + 2] = Byte( _back[p + 2] );
					Colour[cb + 3] = Byte( _back[p + 3] );
				}

				var d = _distance.At( x, y ) * toUnits;
				Info[p] = Byte( 0.5f - d / DistanceRange );
				// Without foil layers the material shows through light ink: how light the print is there
				var foil = _anyFoil ? _foil[i] : _front[p] * 0.3f + _front[p + 1] * 0.59f + _front[p + 2] * 0.11f;
				Info[p + 1] = Byte( foil );
				Info[p + 2] = 0;
				Info[p + 3] = 255;
			}

			spent += size;
			_row++;
		}

		if ( _row >= size ) _stage = 3;
		return Math.Max( spent, 1 );
	}

	static byte Byte( float v )
	{
		if ( v <= 0f ) return 0;
		if ( v >= 1f ) return 255;
		return (byte)( v * 255f + 0.5f );
	}

	/// <summary>
	/// The outline of the sticker with its border, as one closed loop: for 96 directions round the middle of what is
	/// printed, the farthest point out along it where the field crosses the border's edge (a star-shaped trace, good for
	/// effects running round the edge).
	/// </summary>
	List<float> Trace()
	{
		var path = new List<float>();
		if ( _union.IsEmpty() ) return path;
		var toUnits = 2f * Extent / Size;
		var cx = ( _union.MinX + _union.MaxX ) * 0.5f;
		var cy = ( _union.MinY + _union.MaxY ) * 0.5f;
		var edge = _design.Border / toUnits;
		var steps = 96;
		for ( var s = 0; s < steps; s++ )
		{
			var a = s * 2f * (float)Math.PI / steps;
			var dx = (float)Math.Cos( a );
			var dy = -(float)Math.Sin( a );
			var reach = Size * 0.75f;
			var found = 0f;
			for ( var t = 0f; t < reach; t += 1f )
			{
				var x = (int)( cx + dx * t );
				var y = (int)( cy + dy * t );
				if ( x < 0 || y < 0 || x >= Size || y >= Size ) break;
				if ( _distance.At( x, y ) <= edge ) found = t;
			}

			path.Add( ( cx + dx * found - Size * 0.5f ) * toUnits );
			path.Add( -( cy + dy * found - Size * 0.5f ) * toUnits );
		}

		return path;
	}
}
