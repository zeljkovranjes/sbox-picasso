/// <summary>
/// The Paint workspace's colours (the right dock's Colour section): the palette, the colours you painted with lately
/// (kept as you paint, newest first) and your saved colours, small squares nine to a row. A click paints with that
/// colour; a right-click makes it the second colour (as in MS Paint). Saved colours: Save colour (+) keeps the colour,
/// Remove (-) takes it out again once it is the colour; a right-click on a saved one also removes it. Saved colours are
/// remembered (<see cref="PicassoUiMemory"/>, Steam Cloud).
/// </summary>
public sealed class PicassoPaintSwatches : Sandbox.UI.Panel
{
	const string SavedKey = "paint/saved-colours";
	const int MostSaved = 18;
	const int MostRecent = 9;

	Sandbox.UI.Panel _recent;
	Sandbox.UI.Panel _saved;
	PicassoIconButton _remove;
	string _current = "";

	/// <summary>Told a swatch's colour picked for the colour (a click) or the second colour (a right-click).</summary>
	public System.Action<string> Picked { get; set; }
	public System.Action<string> PickedSecond { get; set; }

	public PicassoPaintSwatches()
	{
		AddClass( "paint-swatches" );
		Heading( "Palette" );
		var palette = AddChild<Sandbox.UI.Panel>( "swatch-row" );
		foreach ( var hex in PicassoColours.Palette() ) Swatch( palette, hex, false );

		Heading( "Recent" );
		_recent = AddChild<Sandbox.UI.Panel>( "swatch-row" );

		var savedHead = AddChild<Sandbox.UI.Panel>( "swatch-head" );
		savedHead.AddChild( new Sandbox.UI.Label( "Saved" ) ).AddClass( "swatch-heading" );
		savedHead.AddChild<Sandbox.UI.Panel>( "swatch-spacer" );
		System.Action save = SaveCurrent;
		savedHead.AddChild( new PicassoIconButton( "add", "Save colour", "", save ) );
		System.Action remove = () => Remove( _current );
		_remove = savedHead.AddChild( new PicassoIconButton( "remove", "Remove saved colour", "", remove ) );
		_saved = AddChild<Sandbox.UI.Panel>( "swatch-row" );
		ShowRecent();
		ShowSaved();
	}

	void Heading( string title )
	{
		AddChild( new Sandbox.UI.Label( title ) ).AddClass( "swatch-heading" );
	}

	/// <summary>Notes the colour you paint with now ("#RRGGBB"): Remove applies to it.</summary>
	public void Current( string hex )
	{
		hex = (hex ?? "").ToUpperInvariant();
		if ( hex == _current ) return;
		_current = hex;
		ShowRemove();
	}

	/// <summary>Remembers <paramref name="hex"/> as painted with lately (when it isn't the newest already).</summary>
	public void Painted( string hex )
	{
		var recent = PicassoColours.Recent();
		if ( recent.Count > 0 && recent[0] == (hex ?? "").ToUpperInvariant() ) return;
		PicassoColours.Remember( hex );
		ShowRecent();
	}

	void ShowRecent()
	{
		_recent.DeleteChildren( true );
		var recent = PicassoColours.Recent();
		for ( int i = 0; i < recent.Count && i < MostRecent; i++ ) Swatch( _recent, recent[i], false ).SetClass( "row-in", i == 0 );
		if ( recent.Count == 0 ) _recent.AddChild( new Sandbox.UI.Label( "Colours you paint with show here" ) ).AddClass( "swatch-empty" );
	}

	List<string> Saved()
	{
		var list = new List<string>();
		foreach ( var part in PicassoUiMemory.Get( SavedKey, "" ).Split( ',' ) )
		{
			var hex = part.Trim().ToUpperInvariant();
			if ( hex != "" && PicassoColours.Parse( hex ) is not null && !list.Contains( hex ) ) list.Add( hex );
		}
		return list;
	}

	void ShowSaved()
	{
		_saved.DeleteChildren( true );
		var saved = Saved();
		foreach ( var hex in saved ) Swatch( _saved, hex, true );
		if ( saved.Count == 0 ) _saved.AddChild( new Sandbox.UI.Label( "Save colours you use often with +" ) ).AddClass( "swatch-empty" );
		ShowRemove();
	}

	void ShowRemove()
	{
		var saved = Saved().Contains( _current );
		_remove.SetEnabled( saved, "Pick a saved colour to remove it" );
	}

	void SaveCurrent()
	{
		var saved = Saved();
		if ( _current == "" || saved.Contains( _current ) ) return;
		saved.Insert( 0, _current );
		while ( saved.Count > MostSaved ) saved.RemoveAt( saved.Count - 1 );
		PicassoUiMemory.Set( SavedKey, string.Join( ",", saved ) );
		ShowSaved();
		if ( _saved.HasChildren ) _saved.GetChild( 0, false ).AddClass( "row-in" );
	}

	void Remove( string hex )
	{
		var saved = Saved();
		if ( !saved.Remove( hex ) ) return;
		PicassoUiMemory.Set( SavedKey, string.Join( ",", saved ) );
		ShowSaved();
	}

	Sandbox.UI.Panel Swatch( Sandbox.UI.Panel row, string hex, bool saved )
	{
		var colour = PicassoColours.Parse( hex );
		var swatch = row.AddChild<Sandbox.UI.Panel>( "paint-swatch" );
		if ( !colour.HasValue ) return swatch;
		swatch.Style.BackgroundColor = colour.Value;
		swatch.Tooltip = hex + (saved ? "\nClick to paint with it, right-click to remove it" : "\nClick to paint with it, right-click for the second colour");
		swatch.TooltipClass = "picasso-tooltip";
		string picked = hex.ToUpperInvariant();
		System.Action first = () => { var act = Picked; if ( act is not null ) act( picked ); };
		swatch.AddEventListener( "onclick", first );
		System.Action second = () =>
		{
			if ( saved )
			{
				Remove( picked );
				return;
			}
			var act = PickedSecond;
			if ( act is not null ) act( picked );
		};
		swatch.AddEventListener( "onrightclick", second );
		return swatch;
	}
}
