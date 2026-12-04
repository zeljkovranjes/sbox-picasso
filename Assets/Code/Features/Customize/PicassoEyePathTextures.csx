/// <summary>
/// The pictures traced eye paths draw from: per side, its up to three paths (<see cref="PicassoEyeFrame.Paths"/>) drawn
/// by <see cref="PicassoEyePathRaster"/> into one RGB signed-distance texture, made once per set of paths and kept (the
/// most recent <see cref="MostKept"/>). Drawing is spread over frames (<see cref="Step"/>, from the look system):
/// <see cref="For"/> answers null until a picture is ready. One per <see cref="PicassoEyeMaterials"/>.
/// </summary>
public sealed class PicassoEyePathTextures
{
	const int MostKept = 24;
	// Raster work a frame, in pixels (see PicassoEyePathRaster.Work): about a million script instructions, well inside
	// a call's budget (r17 drew whole long edges at once and could pass it)
	const int WorkPerFrame = 40000;

	Dictionary<string, Texture> _made = new Dictionary<string, Texture>();
	List<string> _order = new List<string>();
	List<string> _waiting = new List<string>();
	List<string[]> _waitingPaths = new List<string[]>();
	PicassoEyePathRaster _raster = new PicassoEyePathRaster();
	byte[] _rgba = new byte[PicassoEyePathRaster.Size * PicassoEyePathRaster.Size * 4];
	Color[] _colours;
	string _making = "";
	string[] _makingPaths;
	int _channel;
	// The last answer, by the very strings asked with (asking again allocates nothing)
	string _lastA;
	string _lastB;
	string _lastC;
	Texture _lastTexture;

	/// <summary>
	/// The picture for paths <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/> ("" none), or null while
	/// it is being drawn (it is queued); null for no paths at all.
	/// </summary>
	public Texture For( string a, string b, string c )
	{
		if ( string.IsNullOrEmpty( a ) && string.IsNullOrEmpty( b ) && string.IsNullOrEmpty( c ) ) return null;
		if ( _lastTexture is not null && (object)a == _lastA && (object)b == _lastB && (object)c == _lastC ) return _lastTexture;
		var key = (a ?? "") + "\n" + (b ?? "") + "\n" + (c ?? "");
		if ( _made.ContainsKey( key ) )
		{
			_lastA = a;
			_lastB = b;
			_lastC = c;
			_lastTexture = _made[key];
			return _lastTexture;
		}
		if ( key != _making && !_waiting.Contains( key ) )
		{
			_waiting.Add( key );
			_waitingPaths.Add( new string[] { a ?? "", b ?? "", c ?? "" } );
		}
		return null;
	}

	/// <summary>Whether every path <paramref name="frame"/> draws has its picture.</summary>
	public bool Ready( PicassoEyeFrame frame )
	{
		var n = PicassoEyePath.MostPaths;
		var paths = frame.Paths;
		for ( int side = 0; side < 2; side++ )
		{
			var a = paths[side * n];
			var b = paths[side * n + 1];
			var c = paths[side * n + 2];
			if ( (!string.IsNullOrEmpty( a ) || !string.IsNullOrEmpty( b ) || !string.IsNullOrEmpty( c )) && For( a, b, c ) is null ) return false;
		}
		return true;
	}

	/// <summary>Every frame: draws a little of the picture being made, or starts the next.</summary>
	public void Step()
	{
		if ( _making == "" )
		{
			if ( _waiting.Count == 0 ) return;
			_making = _waiting[0];
			_makingPaths = _waitingPaths[0];
			_waiting.RemoveAt( 0 );
			_waitingPaths.RemoveAt( 0 );
			for ( int i = 0; i < _rgba.Length; i++ ) _rgba[i] = (byte)((i & 3) == 3 ? 255 : 0);
			_channel = -1;
			return;
		}
		if ( !_raster.Busy )
		{
			_channel++;
			while ( _channel < 3 && _makingPaths[_channel] == "" ) _channel++;
			if ( _channel >= 3 )
			{
				Finish();
				return;
			}
			_raster.Begin( _makingPaths[_channel], _rgba, _channel );
			return;
		}
		_raster.Work( WorkPerFrame );
	}

	void Finish()
	{
		var size = PicassoEyePathRaster.Size;
		if ( _colours is null ) _colours = new Color[size * size];
		for ( int i = 0; i < _colours.Length; i++ )
			_colours[i] = new Color( _rgba[i * 4] / 255f, _rgba[i * 4 + 1] / 255f, _rgba[i * 4 + 2] / 255f, 1f );
		var bitmap = new Bitmap( size, size );
		bitmap.SetPixels( _colours );
		_made[_making] = bitmap.ToTexture( false );
		_order.Add( _making );
		while ( _order.Count > MostKept )
		{
			var old = _order[0];
			_order.RemoveAt( 0 );
			if ( _made[old] == _lastTexture ) _lastTexture = null;
			_made[old].Dispose();
			_made.Remove( old );
		}
		_making = "";
	}
}
