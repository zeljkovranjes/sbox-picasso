/// <summary>
/// Draws a canvas's strokes again over its base paint (<see cref="PicassoPaintRaster.Base"/>), a share a frame: the
/// whole canvas (<see cref="Whole"/>: loaded, an undo) or one rectangle (<see cref="Rect"/>: a stroke edited, only the
/// strokes lying there played again, kept inside it). A new rectangle while one is being drawn joins it and starts
/// over. While busy, whoever shows the canvas keeps showing the last picture (<see cref="Busy"/>), so nothing flickers.
/// Stroke ids renumbered by an edit that removes or moves a stroke (<see cref="Renumber"/>) are done first, a share a
/// step too. Once the strokes are laid, whether anything is painted is worked out again, a share a step as well (a
/// look over every texel is too much for one frame). One replay belongs to one canvas. With <see cref="Sheets"/> (a
/// body canvas), strokes on hidden layers are skipped and the rest laid as opaque as their layer, each still numbered
/// by its place in the list. Engine-free.
/// </summary>
public sealed class PicassoPaintReplay
{
	/// <summary>How many texels' stroke ids are renumbered a step (a 512-texel canvas in four).</summary>
	public const int RenumberPerStep = 65536;

	/// <summary>How many texels a step looks over for paint once the strokes are laid (a 512-texel canvas in four).</summary>
	public const int CountPerStep = 65536;

	PicassoItemPaintPlayer _player = new PicassoItemPaintPlayer();
	PicassoPaintRaster _raster;
	// Strokes being laid; then the texels being looked over for paint, from this one on
	bool _busy;
	bool _counting;
	int _countAt;
	bool _whole;
	int _left;
	int _top;
	int _right;
	int _bottom;
	// Stroke ids still to renumber: by this map, from this texel on (null: none)
	int[] _map;
	int _mapAt;

	/// <summary>Whether strokes are still being drawn again (or their ids renumbered, or the paint counted).</summary>
	public bool Busy => _busy || _counting || _map is not null;

	/// <summary>Whether pixels or stroke ids are still being changed (busy, not just counting the paint).</summary>
	public bool Drawing => _busy || _map is not null;

	/// <summary>Stops a count of the paint under way (a stroke painted live sets whether there is paint itself).</summary>
	public void Interrupt() => _counting = false;

	/// <summary>The layers the strokes lie on (null: every stroke shows as painted).</summary>
	public PicassoPaintSheets Sheets { get; set; }

	/// <summary>Draws the whole canvas again: base paint, then every stroke.</summary>
	public void Whole( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part )
	{
		_raster = raster;
		_whole = true;
		_counting = false;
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
		_counting = false;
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

	/// <summary>
	/// Lays the strokes of <paramref name="strokes"/> at <paramref name="places"/> over the canvas as it is (nothing is
	/// drawn again under them): a stroke just kept on top that is too much to lay at once, like a fill. Call it while
	/// nothing is drawn (<see cref="Drawing"/>); anything under way would be finished first, at once.
	/// </summary>
	public void Append( PicassoPaintRaster raster, List<PicassoItemPaintStroke> strokes, int part, List<int> places )
	{
		if ( Drawing ) Finish();
		_counting = false;
		_raster = raster;
		// An edit's rectangle while these are laid can't be merged with them: the whole canvas is drawn again then
		_whole = true;
		raster.Unclip();
		_player.StartOnly( raster, Sheets is null ? strokes : Sheets.Played( strokes ), part, places );
		_busy = true;
	}

	/// <summary>Works out again whether anything is painted (the eraser may have taken it all), a share a step.</summary>
	public void Recount( PicassoPaintRaster raster )
	{
		// Laying strokes ends with a count anyway
		if ( _busy ) return;
		_raster = raster;
		_counting = true;
		_countAt = 0;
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
			return !Busy;
		}
		if ( _busy )
		{
			if ( !_player.Step( texels ) ) return false;
			_raster.Unclip();
			_busy = false;
			_counting = true;
			_countAt = 0;
		}
		if ( !_counting ) return true;
		var length = _raster.Pixels.Length;
		var to = Math.Min( length, _countAt + CountPerStep );
		if ( _raster.Painted( _countAt, to ) ) _raster.HasPaint = true;
		else if ( to < length )
		{
			_countAt = to;
			return false;
		}
		else _raster.HasPaint = false;
		_counting = false;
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
		_counting = false;
		_map = null;
	}
}
