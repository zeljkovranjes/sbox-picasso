/// <summary>
/// Photo mode's orbit clip, saved as an animated GIF in picasso/photos/ on this machine (never offered to the Workshop):
/// <see cref="Start"/>, then each frame photo mode turns the camera to <see cref="FrameNow"/>'s angle round the
/// subject and calls <see cref="Grab"/>, which draws the camera (without the UI, cut to the photo's frame) every 0.08
/// seconds of real time for one whole turn. Then <see cref="Pack"/> each frame quantizes and LZW-packs a few thousand
/// pixels at a time (<see cref="PicassoGifWriter"/>), so no game frame does it all, and writes the file:
/// <see cref="Saved"/> names it. <see cref="Cancel"/> drops it all.
/// </summary>
public sealed class PicassoPhotoOrbit
{
	// Pixels quantized and packed per game frame (well under Breen's instruction limit)
	const int PiecePixels = 20000;

	CameraComponent _camera;
	PicassoGifWriter _writer;
	List<Color32[]> _frames = new List<Color32[]>();
	Bitmap _render;
	int[] _crop;
	int _width;
	int _height;
	int _count;
	float _started;
	// Packing: the frame being quantized, how far, and its indices
	int _packing;
	int _row;
	byte[] _indices;

	/// <summary>Whether the camera is going round (frames being drawn).</summary>
	public bool Recording { get; private set; }

	/// <summary>Whether the frames are being made into the GIF.</summary>
	public bool Packing { get; private set; }

	public bool Active => Recording || Packing;

	/// <summary>The file last saved ("orbit-….gif" in picasso/photos), "" for none.</summary>
	public string Saved { get; private set; } = "";

	/// <summary>Why the last clip failed ("" when it didn't).</summary>
	public string Failed { get; private set; } = "";

	/// <summary>The clip's frames and size (for the probes and the status line).</summary>
	public int Frames => _count;
	public int Width => _width;
	public int Height => _height;

	/// <summary>0 to 1: how far the turn, then the packing, has come.</summary>
	public float Progress
	{
		get
		{
			if ( Recording ) return _count <= 0 ? 0f : (float)_frames.Count / _count;
			if ( Packing ) return _count <= 0 ? 0f : (_packing + (_indices is null || _height <= 0 ? 0f : (float)_row / _height)) / _count;
			return 0f;
		}
	}

	/// <summary>
	/// Starts a clip of <paramref name="seconds"/> (one whole turn), its longer side <paramref name="longest"/> pixels,
	/// cut to <paramref name="aspect"/> (a photo aspect).
	/// </summary>
	public void Start( CameraComponent camera, float seconds, int longest, string aspect )
	{
		Cancel();
		_camera = camera;
		_count = PicassoPhotoSet.ClipFrames( seconds );
		var screenWidth = Math.Max( 2, (int)Screen.Width );
		var screenHeight = Math.Max( 2, (int)Screen.Height );
		var frame = PicassoPhotoLook.FrameOf( aspect, screenWidth, screenHeight );
		var size = PicassoPhotoSet.ClipSize( frame[2], frame[3], longest );
		_width = size[0];
		_height = size[1];
		// The whole screen drawn small enough that its frame is the clip's size, then cut
		var k = (float)_width / Math.Max( 1, frame[2] );
		var renderWidth = Math.Max( _width, (int)MathF.Ceiling( screenWidth * k ) );
		var renderHeight = Math.Max( _height, (int)MathF.Ceiling( screenHeight * k ) );
		_render = new Bitmap( renderWidth, renderHeight );
		var x = Math.Clamp( (int)MathF.Round( frame[0] * k ), 0, renderWidth - _width );
		var y = Math.Clamp( (int)MathF.Round( frame[1] * k ), 0, renderHeight - _height );
		_crop = new int[] { x, y, _width, _height };
		_writer = new PicassoGifWriter( _width, _height, PicassoPhotoSet.ClipDelayCentis );
		_started = RealTime.Now;
		Failed = "";
		Recording = true;
	}

	/// <summary>The frame the camera should show now (place it at <see cref="PicassoPhotoSet.ClipYaw"/> of it), -1 when none is due.</summary>
	public int FrameNow()
	{
		if ( !Recording ) return -1;
		var due = (RealTime.Now - _started) * 100f / PicassoPhotoSet.ClipDelayCentis;
		return _frames.Count <= due ? _frames.Count : -1;
	}

	/// <summary>Draws frame <paramref name="frame"/> (the camera placed for it); the turn ends after the last.</summary>
	public void Grab( int frame )
	{
		if ( !Recording || frame != _frames.Count || !_camera.IsValid() ) return;
		_camera.RenderToBitmap( _render, false );
		var cut = _render.Crop( new Rect( _crop[0], _crop[1], _crop[2], _crop[3] ) );
		if ( cut.Width != _width || cut.Height != _height )
		{
			var sized = cut.Resize( _width, _height, true );
			cut.Dispose();
			cut = sized;
		}
		_frames.Add( cut.GetPixels32() );
		cut.Dispose();
		if ( _frames.Count < _count ) return;
		Recording = false;
		Packing = true;
		_packing = 0;
		_row = 0;
		_indices = null;
		if ( _render is not null ) _render.Dispose();
		_render = null;
	}

	/// <summary>Packs a piece; true once the file is written (<see cref="Saved"/>) or failed (<see cref="Failed"/>).</summary>
	public bool Pack()
	{
		if ( !Packing ) return false;
		// Quantize a piece of the frame waiting, then pack a piece of what is quantized
		if ( _packing < _frames.Count )
		{
			if ( _indices is null ) _indices = new byte[_width * _height];
			var rows = Math.Max( 1, PiecePixels / Math.Max( 1, _width ) );
			PicassoGifWriter.QuantizeRows( _frames[_packing], _width, _row, rows, _indices );
			_row += rows;
			if ( _row >= _height )
			{
				_writer.AddFrame( _indices );
				_frames[_packing] = null;
				_indices = null;
				_row = 0;
				_packing++;
			}
		}
		var more = _writer.Step( PiecePixels );
		if ( _packing < _frames.Count || more ) return false;
		Packing = false;
		try
		{
			var bytes = _writer.Finish();
			FileSystem.Data.CreateDirectory( PicassoPhotos.Folder );
			var now = System.DateTime.Now;
			var extra = 0;
			var name = PicassoPhotoSet.ClipName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, 0 );
			while ( FileSystem.Data.FileExists( PicassoPhotos.Folder + "/" + name ) && extra < 50 ) name = PicassoPhotoSet.ClipName( now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, ++extra );
			FileSystem.Data.WriteAllBytes( PicassoPhotos.Folder + "/" + name, bytes );
			Saved = name;
		}
		catch ( Exception e )
		{
			Failed = "The clip couldn't be saved: " + e.Message;
		}
		Drop();
		return true;
	}

	/// <summary>Drops a clip under way (nothing is written).</summary>
	public void Cancel()
	{
		Recording = false;
		Packing = false;
		Drop();
	}

	void Drop()
	{
		_frames.Clear();
		_indices = null;
		_writer = null;
		if ( _render is not null ) _render.Dispose();
		_render = null;
	}
}
