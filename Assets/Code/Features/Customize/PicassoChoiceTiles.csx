/// <summary>
/// A body group's looks (or the model's skins) as a grid of picture tiles, your avatar's first: each a still of the
/// look (see <see cref="PicassoChoiceStills"/>), or an icon (your avatar's, None), over its name. Resting on a tile
/// shows it on your character at once (the camera is on the part), leaving puts back what you had, a click keeps it
/// (saved once it settles). The picked tile is full strength with a 1px line under its name, the rest dimmer. A group
/// that can hide its part ends with None (see <see cref="PicassoBodyChoices"/>). Without pictures (no
/// <c>still</c>), tiles are names over a line.
/// </summary>
public sealed class PicassoChoiceTiles : Sandbox.UI.Panel
{
	// The longest name three tiles a row still show whole (names only)
	const int LongName = 9;
	// How often tiles still waiting for their picture ask again
	const float StillSeconds = 0.3f;

	PicassoLookSystem _looks;
	System.Func<string> _get;
	System.Action<string> _set;
	System.Func<string, Texture> _still;
	System.Func<string, bool> _failed;
	List<Sandbox.UI.Panel> _tiles = new List<Sandbox.UI.Panel>();
	List<string> _values = new List<string>();
	// Per tile with a still to come: its picture panel and whether it is in (or given up)
	List<Sandbox.UI.Panel> _pictures = new List<Sandbox.UI.Panel>();
	List<bool> _stilled = new List<bool>();
	float _stillAt;
	// While a tile is only being looked at: what you had before, put back when the mouse leaves
	bool _previewing;
	string _kept = "";
	string _shown;

	/// <summary>Each tile's value, in order ("" your avatar's).</summary>
	public List<string> Values => _values;

	/// <param name="values">Each tile's value ("" your avatar's), in order.</param>
	/// <param name="labels">What each tile reads.</param>
	/// <param name="icons">Per tile, an icon (Assets/ui/actions) instead of a still, or "" for its still; null: no pictures.</param>
	/// <param name="still">A tile's still by its value, null while it is made; null: names only.</param>
	/// <param name="failed">Whether a tile's still can't be made (it then keeps its name alone).</param>
	/// <param name="get">The value your look has now.</param>
	/// <param name="set">Puts a value on your look (shown at once, nothing saved).</param>
	public PicassoChoiceTiles( PicassoLookSystem looks, List<string> values, List<string> labels, List<string> icons,
		System.Func<string, Texture> still, System.Func<string, bool> failed, System.Func<string> get, System.Action<string> set )
	{
		_looks = looks;
		_get = get;
		_set = set;
		_still = still;
		_failed = failed;
		AddClass( "picasso-choice-tiles" );
		var pictured = still is not null && icons is not null;
		SetClass( "pictures", pictured );
		if ( !pictured )
		{
			// Names past what a third of the row holds: two wider columns
			var longest = 0;
			for ( int i = 0; i < labels.Count; i++ ) longest = Math.Max( longest, labels[i].Length );
			SetClass( "wide", longest > LongName );
		}

		for ( int i = 0; i < values.Count; i++ )
		{
			var value = values[i];
			var tile = AddChild<Sandbox.UI.Panel>( "choice" );
			if ( pictured )
			{
				// One entry per tile, so a tile's index finds its picture (an icon's is never asked for)
				var picture = tile.AddChild<Sandbox.UI.Panel>( "choice-picture" );
				if ( icons[i] != "" )
				{
					PicassoIcons.Add( picture, icons[i] ).AddClass( "choice-icon" );
					_pictures.Add( null );
					_stilled.Add( true );
				}
				else
				{
					// Until the still is in: a small drawn mark in the middle
					picture.AddChild<Sandbox.UI.Panel>( "choice-wait" );
					_pictures.Add( picture );
					_stilled.Add( false );
				}
			}
			PicassoText.Clip( tile.AddChild( new Sandbox.UI.Label( labels[i] ) ) ).AddClass( "choice-name" );
			System.Action over = () => Preview( value );
			System.Action leave = EndPreview;
			System.Action pick = () => Pick( value );
			tile.AddEventListener( "onmouseover", over );
			tile.AddEventListener( "onmouseout", leave );
			tile.AddEventListener( "onclick", pick );
			_tiles.Add( tile );
			_values.Add( value );
		}
		ShowPicked( get() );
	}

	void Preview( string value )
	{
		if ( !_previewing )
		{
			_kept = _get();
			_previewing = true;
		}
		_set( value );
	}

	void EndPreview()
	{
		if ( !_previewing ) return;
		_previewing = false;
		_set( _kept );
	}

	/// <summary>Keeps <paramref name="value"/> (a click on its tile).</summary>
	public void Pick( string value )
	{
		_kept = value;
		_set( value );
		_looks.SaveSoon();
		ShowPicked( value );
	}

	void ShowPicked( string value )
	{
		if ( value == _shown ) return;
		_shown = value;
		for ( int i = 0; i < _tiles.Count; i++ ) _tiles[i].SetClass( "picked", _values[i] == value );
	}

	public override void Tick()
	{
		base.Tick();
		// Something else may change it (the part's reset, the code editor); a look only previewed isn't picked
		ShowPicked( _previewing ? _kept : _get() );
		AskStills();
	}

	// Tiles still waiting for their picture ask again, a few times a second
	void AskStills()
	{
		if ( _still is null || _pictures.Count == 0 || RealTime.Now - _stillAt < StillSeconds ) return;
		_stillAt = RealTime.Now;
		for ( int i = 0; i < _pictures.Count; i++ )
		{
			if ( _stilled[i] ) continue;
			var still = _still( _values[i] );
			if ( still is null )
			{
				// A still that couldn't be made: the tile keeps its name and stops asking
				if ( _failed is not null && _failed( _values[i] ) )
				{
					_stilled[i] = true;
					_pictures[i].AddClass( "failed" );
				}
				continue;
			}
			_stilled[i] = true;
			_pictures[i].Style.SetBackgroundImage( still );
			_pictures[i].AddClass( "stilled" );
		}
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		EndPreview();
	}
}
