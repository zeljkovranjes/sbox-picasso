/// <summary>
/// A body group's looks (or the model's skins) as tiles in a part's panel, your avatar's first: resting on a tile shows
/// it on your character at once (the camera is on the part), leaving puts back what you had, a click keeps it (saved
/// once it settles). The picked tile is full white with a line under it, the rest dimmer. A group that can hide its part
/// ends with None (see <see cref="PicassoBodyChoices"/>).
/// </summary>
public sealed class PicassoChoiceTiles : Sandbox.UI.Panel
{
	// The longest name three tiles a row still show whole
	const int LongName = 9;

	PicassoLookSystem _looks;
	System.Func<string> _get;
	System.Action<string> _set;
	List<Sandbox.UI.Panel> _tiles = new List<Sandbox.UI.Panel>();
	List<string> _values = new List<string>();
	// While a tile is only being looked at: what you had before, put back when the mouse leaves
	bool _previewing;
	string _kept = "";

	/// <param name="values">Each tile's value ("" your avatar's), in order.</param>
	/// <param name="labels">What each tile reads.</param>
	/// <param name="get">The value your look has now.</param>
	/// <param name="set">Puts a value on your look (shown at once, nothing saved).</param>
	/// <summary>Each tile's value, in order ("" your avatar's).</summary>
	public List<string> Values => _values;

	public PicassoChoiceTiles( PicassoLookSystem looks, List<string> values, List<string> labels, System.Func<string> get, System.Action<string> set )
	{
		_looks = looks;
		_get = get;
		_set = set;
		AddClass( "picasso-choice-tiles" );
		// Names past what a third of the row holds: two wider columns
		var longest = 0;
		for ( int i = 0; i < labels.Count; i++ ) longest = Math.Max( longest, labels[i].Length );
		SetClass( "wide", longest > LongName );

		for ( int i = 0; i < values.Count; i++ )
		{
			var value = values[i];
			var tile = AddChild<Sandbox.UI.Panel>( "choice" );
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
		for ( int i = 0; i < _tiles.Count; i++ ) _tiles[i].SetClass( "picked", _values[i] == value );
	}

	public override void Tick()
	{
		base.Tick();
		// Something else may change it (the part's reset, the code editor); a look only previewed isn't picked
		ShowPicked( _previewing ? _kept : _get() );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		EndPreview();
	}
}
