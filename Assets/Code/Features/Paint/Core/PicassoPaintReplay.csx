/// <summary>
/// Draws a canvas's strokes again over its base paint (<see cref="PicassoPaintRaster.Base"/>), a share a frame: the
/// whole canvas (<see cref="Whole"/>: loaded, an undo) or one rectangle (<see cref="Rect"/>: a stroke edited, only the
/// strokes lying there played again, kept inside it). A new rectangle while one is being drawn joins it and starts
/// over. While busy, whoever shows the canvas keeps showing the last picture (<see cref="Busy"/>), so nothing flickers.
/// Stroke ids renumbered by an edit that removes or moves a stroke (<see cref="Renumber"/>) are done first, a share a
/// step too. One replay belongs to one canvas. With <see cref="Sheets"/> (a body canvas), strokes on hidden layers are
/// skipped and the rest laid as opaque as their layer, each still numbered by its place in the list. Engine-free.
/// </summary>
public sealed class PicassoPaintReplay
{
	/// <summary>How many texels' stroke ids are renumbered a step (a 512-texel canvas in four).</summary>
	public const int RenumberPerStep = 65536;

	PicassoItemPaintPlayer _player = new PicassoItemPaintPlayer();
	PicassoPaintRaster _raster;
	bool _busy;
	bool _whole;
	int _left;
	int _top;
	int _right;
	int _bottom;
	// Stroke ids still to renumber: by this map, from this texel on (null: none)
	int[] _map;
	int _mapAt;

	/// <summary>Whether strokes are still being drawn again (or their ids renumbered).</summary>
	public bool Busy => _busy || _map is not null;

	/// <summary>The layers the strokes lie on (null: every stroke shows as painted).</summary>
	public PicassoPaintSheets Sheets { get; set; }

	/// <summary>Draws the whole canvas again: base paint, then every stroke.</summary>
	public void Whole( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part )
	{
		_raster = raster;
		_whole = true;
		_map = null;
		raster.Unclip();
		raster.ResetRect( 0, 0, raster.Size - 1, raster.Size - 1 );
		if ( Sheets is null ) _player.Start( raster, strokes, part );
		else _player.StartOnly( raster, Sheets.Played( strokes ), part, Sheets.Shown( strokes ) );
		_busy = true;
	}

	/// <summary>
	/// Gives the canvas's stroke ids new numbers (<paramref name="map"/>[old], from an edit that removed or moved a
	/// stroke), a share a step, before anything is drawn again. Call it before the edit's <see cref="Rect"/>.
	/// </summary>
	public void Renumber( PicassoPaintRaster raster, int[] map )
	{
		if ( !PicassoPaintRaster.Renumbers( map ) ) return;
		// One still under way (two edits in a row) is finished first: the maps apply one after the other
		if ( _map is not null ) _raster.RenumberRange( _map, _mapAt, _raster.Ids.Length );
		_raster = raster;
		_map = map;
		_mapAt = 0;
	}

	/// <summary>Draws the rectangle (texels inclusive) again from <paramref name="strokes"/> as they are now.</summary>
	public void Rect( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part, int left, int top, int right, int bottom )
	{
		if ( right < left || bottom < top ) return;
		if ( _busy && _whole )
		{
			Whole( raster, strokes, part );
			return;
		}
		if ( _busy )
		{
			left = Math.Min( left, _left );
			top = Math.Min( top, _top );
			right = Math.Max( right, _right );
			bottom = Math.Max( bottom, _bottom );
		}
		_raster = raster;
		_whole = false;
		_left = Math.Max( 0, left );
		_top = Math.Max( 0, top );
		_right = Math.Min( raster.Size - 1, right );
		_bottom = Math.Min( raster.Size - 1, bottom );
		raster.Unclip();
		raster.ResetRect( _left, _top, _right, _bottom );
		raster.Clip( _left, _top, _right, _bottom );
		var touching = PicassoPaintStrokeEdit.Touching( strokes, raster.Size, _left, _top, _right, _bottom );
		if ( Sheets is null ) _player.StartOnly( raster, strokes, part, touching );
		else
		{
			var shown = new List<int>( touching.Count );
			foreach ( var place in touching )
				if ( Sheets.Of( strokes[place].Layer ).Visible ) shown.Add( place );
			_player.StartOnly( raster, Sheets.Played( strokes ), part, shown );
		}
		_busy = true;
	}

	/// <summary>Draws until about <paramref name="texels"/> texels are touched; true once done (or idle).</summary>
	public bool Step( float texels )
	{
		if ( _map is not null )
		{
			var end = Math.Min( _raster.Ids.Length, _mapAt + RenumberPerStep );
			_raster.RenumberRange( _map, _mapAt, end );
			_mapAt = end;
			if ( _mapAt < _raster.Ids.Length ) return false;
			_map = null;
			return !_busy;
		}
		if ( !_busy ) return true;
		if ( !_player.Step( texels ) ) return false;
		_raster.Unclip();
		_raster.Recount();
		_busy = false;
		return true;
	}

	/// <summary>Draws everything left now (tests, and small jobs).</summary>
	public void Finish()
	{
		while ( !Step( 1000000f ) ) { }
	}

	/// <summary>Stops drawing (the canvas is being replaced).</summary>
	public void Stop()
	{
		if ( _busy && _raster is not null ) _raster.Unclip();
		_busy = false;
		_map = null;
	}
}
