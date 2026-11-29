/// <summary>
/// The picked cosmetic's colour, in a panel beside your character, open only once asked for (the Dresser's Colour on
/// the picked item's strip, or the 3D menu's Colour; its close icon or Escape shuts it, and letting the item go does
/// too): its parts (the whole item, then each of its materials, as chips), the finishes as swatches, a colour field
/// with its live swatch that opens the colour picker, and, under "Fine tune", the hue and strength strips Customize
/// paints with. The whole item's colour shows on every part without its own; a part's own wins. A part is picked from
/// the chips or on the item itself (a pinned one): the part under the mouse lights up, a click picks it.
/// A picked colour becomes the nearest paint the finish can show (a hue blended in from the finish's own colour).
/// </summary>
public sealed class PicassoCosmeticPainter : Sandbox.UI.Panel
{
	const string OwnColour = "Own colour";
	// "" is the whole item
	const string Whole = "";

	PicassoDresserSystem _dresser;
	Scene _scene;
	System.Action _changed;
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();

	int _index = -1;
	// Open: asked for, and stays so as other items are picked, until closed or nothing is picked
	bool _open;
	string _part = Whole;
	string _hovered = Whole;
	string _partsFor = "";

	Sandbox.UI.Label _title;
	Sandbox.UI.Panel _parts;
	List<Sandbox.UI.Panel> _partChips = new List<Sandbox.UI.Panel>();
	List<string> _partNames = new List<string>();
	List<Sandbox.UI.Panel> _swatches = new List<Sandbox.UI.Panel>();
	List<string> _swatchFinishes = new List<string>();
	PicassoSlider _hue;
	PicassoSlider _tint;
	PicassoButton _useWhole;
	Sandbox.UI.Label _hint;
	Sandbox.UI.Panel _swatchRow;
	Sandbox.UI.Label _oneColour;
	Sandbox.UI.Panel _colourField;
	Sandbox.UI.Panel _colourSwatch;
	Sandbox.UI.Label _colourHex;
	PicassoPropertySection _more;
	// The cosmetic's own colours (hidden while one of its skins is in use) and its skins
	Sandbox.UI.Panel _own;
	PicassoCosmeticSkins _skins;
	PicassoDropdown _motion;
	PicassoSlider _speed;

	/// <param name="changed">Told after a colour changes (to save it).</param>
	public PicassoCosmeticPainter( PicassoDresserSystem dresser, Scene scene, System.Action changed )
	{
		_dresser = dresser;
		_scene = scene;
		_changed = changed;
		AddClass( "cosmetic-paint" );

		var header = AddChild<Sandbox.UI.Panel>( "paint-header" );
		header.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "paint-type" );
		_title = header.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "paint-title" );
		System.Action close = () => SetOpen( false );
		AddChild( new PicassoIconButton( "close", "Close", "Esc", close ) ).AddClass( "paint-close" );

		_skins = AddChild( new PicassoCosmeticSkins( dresser, scene ) );
		_own = AddChild<Sandbox.UI.Panel>( "own-colours" );
		_parts = _own.AddChild<Sandbox.UI.Panel>( "paint-parts" );

		_own.AddChild( new Sandbox.UI.Label( "Finish" ) ).AddClass( "paint-heading" );
		_swatchRow = _own.AddChild<Sandbox.UI.Panel>( "swatches" );
		Swatch( _swatchRow, "", OwnColour );
		foreach ( var finish in _finishes.All ) Swatch( _swatchRow, finish.Name, finish.Name );
		_oneColour = _own.AddChild( new Sandbox.UI.Label( "Clothes take one colour over all their parts" ) );
		_oneColour.AddClass( "paint-hint" );

		// The colour: its swatch and hex; a click opens the picker
		_own.AddChild( new Sandbox.UI.Label( "Colour" ) ).AddClass( "paint-heading" );
		_colourField = _own.AddChild<Sandbox.UI.Panel>( "colour-field" );
		_colourSwatch = _colourField.AddChild<Sandbox.UI.Panel>( "colour-field-swatch" );
		_colourHex = _colourField.AddChild( new Sandbox.UI.Label( "" ) );
		_colourHex.AddClass( "colour-field-hex" );
		PicassoIcons.Add( _colourField, "colour" );
		_colourField.Tooltip = "Pick a colour";
		_colourField.TooltipClass = "picasso-tooltip";
		System.Action pickColour = OpenPicker;
		_colourField.AddEventListener( "onclick", pickColour );

		// The two strips the colour is made of, for fine tuning
		_more = _own.AddChild( new PicassoPropertySection( "Fine tune", false ) );
		var hueRow = _more.Add( new PicassoPropertyRow( "Hue", "hue" ) );
		_hue = hueRow.AddSlider();
		_hue.AddClass( "hue" );
		_hue.Default = 0.6f;
		_hue.DisplayScale = 360f;
		_hue.Decimals = 0;
		_hue.Unit = "°";
		System.Action<float> hue = value =>
		{
			Paint().Hue = value;
			Edited();
		};
		_hue.Changed = hue;

		var tintRow = _more.Add( new PicassoPropertyRow( "Strength", "strength" ) );
		_tint = tintRow.AddSlider();
		_tint.AddClass( "strength" );
		_tint.Default = 0f;
		_tint.DisplayScale = 100f;
		_tint.Decimals = 0;
		_tint.Unit = "%";
		System.Action<float> tint = value =>
		{
			Paint().Tint = value;
			Edited();
		};
		_tint.Changed = tint;

		// Motion (animated colour), behind "Fine tune": none or one of the animator's, and its speed
		var motionRow = _more.Add( new PicassoPropertyRow( "Motion", "motion" ) );
		_motion = motionRow.AddDropdown();
		_motion.Add( "", "None" );
		foreach ( var name in new PicassoSkinAnimator().Motions ) _motion.Add( name, name );
		_motion.Default = "";
		System.Action<string> motion = value =>
		{
			Paint().Motion = value;
			Edited();
		};
		_motion.Changed = motion;
		var speedRow = _more.Add( new PicassoPropertyRow( "Speed", "speed" ) );
		_speed = speedRow.AddSlider();
		_speed.Min = 0f;
		_speed.Max = 10f;
		_speed.Default = 1f;
		_speed.Decimals = 1;
		_speed.Unit = "×";
		System.Action<float> speed = value =>
		{
			Paint().Speed = value;
			Edited();
		};
		_speed.Changed = speed;

		System.Action useWhole = UseWhole;
		_useWhole = _own.AddChild( new PicassoButton( "Use the whole item's colour", "ghost", useWhole ) );

		_hint = _own.AddChild( new Sandbox.UI.Label( "Point at a part on the item to light it; click to pick it" ) );
		_hint.AddClass( "paint-hint" );
		SetClass( "hidden", true );
	}

	/// <summary>Whether the panel is open (it shows while a cosmetic is picked).</summary>
	public bool IsOpen => _open;

	/// <summary>Opens the panel for the picked cosmetic, or closes it.</summary>
	public void SetOpen( bool open )
	{
		_open = open && _index >= 0;
		if ( !_open ) Light( "" );
		Show( _index );
	}

	/// <summary>Follows the worn cosmetic at <paramref name="index"/> (showing it while open), or closes with -1.</summary>
	public void Show( int index )
	{
		if ( index != _index )
		{
			Light( "" );
			_index = index;
			_part = Whole;
			_partsFor = "";
		}
		if ( index < 0 ) _open = false;
		SetClass( "hidden", index < 0 || !_open );
		if ( index < 0 ) return;

		var on = _dresser.WornAt( index );
		_title.Text = on is not null && on.Item is not null ? on.Item.Title : "";
		_skins.Show( index );
		Refresh();
	}

	// The paint being changed: the picked part's own (made from the whole item's on its first change), or the whole item's
	PicassoPaint Paint()
	{
		var cosmetic = _dresser.Cosmetics.Worn[_index];
		return _part == Whole ? cosmetic.Paint : cosmetic.PartPaint( _part );
	}

	// The paint shown: the picked part's colour as it shows now, or the whole item's
	PicassoPaint Shown()
	{
		var cosmetic = _dresser.Cosmetics.Worn[_index];
		return _part == Whole ? cosmetic.Paint : cosmetic.PaintOf( _part );
	}

	void Edited()
	{
		Refresh();
		_changed();
	}

	void Swatch( Sandbox.UI.Panel swatches, string finish, string title )
	{
		var swatch = swatches.AddChild<Sandbox.UI.Panel>( "swatch" );
		swatch.Tooltip = title;
		swatch.TooltipClass = "picasso-tooltip";
		var known = _finishes.Find( finish );
		if ( known is null ) swatch.AddClass( "own" );
		else swatch.Style.BackgroundColor = new Color( known.Red, known.Green, known.Blue );

		System.Action pick = () =>
		{
			Paint().Finish = finish;
			Edited();
		};
		swatch.AddEventListener( "onclick", pick );
		_swatches.Add( swatch );
		_swatchFinishes.Add( finish );
	}

	// The colour picker under the colour field: every move paints live, Escape puts the paint back
	void OpenPicker()
	{
		if ( _index < 0 ) return;
		var finish = _finishes.Find( Shown().Finish );
		var paint = Shown();
		var start = PicassoColours.Hex( _colours.Of( finish, paint.Hue, paint.Tint ) );
		var hueWas = paint.Hue;
		var tintWas = paint.Tint;
		System.Action<string> preview = hex =>
		{
			if ( _index < 0 ) return;
			// Back to where it started (Escape, or the "before" swatch): exactly as it was
			if ( hex == start )
			{
				Paint().Hue = hueWas;
				Paint().Tint = tintWas;
				Edited();
				return;
			}
			var colour = PicassoColours.Parse( hex );
			if ( !colour.HasValue ) return;
			var near = _colours.Nearest( _finishes.Find( Paint().Finish ), colour.Value.r, colour.Value.g, colour.Value.b );
			Paint().Hue = near[0];
			Paint().Tint = near[1];
			Edited();
		};
		PicassoColourPanel.OpenBelow( _colourField, start, preview, preview );
	}

	// Its parts as chips, made again when another cosmetic is shown; the picked one underlined
	void ShowParts( PicassoWornCosmetic on )
	{
		var key = _index + ":" + (on.Model is not null ? on.Model.ResourcePath : "");
		if ( key != _partsFor )
		{
			_partsFor = key;
			_parts.DeleteChildren( true );
			_partChips.Clear();
			_partNames.Clear();
			PartChip( Whole, "Whole item" );
			foreach ( var material in on.Materials )
				if ( material != "" && !_partNames.Contains( material ) ) PartChip( material, Pretty( material ) );
		}

		// One part, or clothes with several (they bend with the body: one colour over all of them): the whole item only
		var parted = on.PartsColour && _partNames.Count > 2;
		_parts.SetClass( "hidden", !parted );
		_swatchRow.SetClass( "hidden", !on.PartsColour );
		_oneColour.SetClass( "hidden", on.PartsColour );
		for ( int i = 0; i < _partChips.Count; i++ ) _partChips[i].SetClass( "on", _partNames[i] == _part );
	}

	void PartChip( string material, string title )
	{
		var chip = _parts.AddChild<Sandbox.UI.Panel>( "part-chip" );
		chip.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "part-chip-text" );
		System.Action pick = () => PickPart( material );
		chip.AddEventListener( "onclick", pick );
		System.Action enter = () => _hovered = material;
		System.Action leave = () => _hovered = Whole;
		chip.AddEventListener( "onmouseenter", enter );
		chip.AddEventListener( "onmouseleave", leave );
		_partChips.Add( chip );
		_partNames.Add( material );
	}

	void PickPart( string material )
	{
		_part = material;
		Refresh();
	}

	// A material's name as a part's: its file name, words apart, the first capitalised ("beanie_label" → "Beanie label")
	static string Pretty( string material )
	{
		var name = material;
		var slash = name.LastIndexOf( '/' );
		if ( slash >= 0 ) name = name.Substring( slash + 1 );
		var dot = name.IndexOf( '.' );
		if ( dot > 0 ) name = name.Substring( 0, dot );
		name = name.Replace( "_", " " ).Trim();
		return name.Length == 0 ? "Part" : char.ToUpperInvariant( name[0] ) + name.Substring( 1 );
	}

	void UseWhole()
	{
		if ( _part == Whole ) return;
		_dresser.Cosmetics.Worn[_index].ClearPart( _part );
		Edited();
	}

	// The picked swatch, the colour field, the strips at the paint's values, the strength strip running from the
	// finish's own colour to the hue's, and whether the picked part has its own colour
	void Refresh()
	{
		if ( _index < 0 || _index >= _dresser.Cosmetics.Worn.Count ) return;
		_own.SetClass( "hidden", _skins.SkinActive );

		var on = _dresser.WornAt( _index );
		if ( on is not null ) ShowParts( on );

		var paint = Shown();
		var finish = _finishes.Find( paint.Finish );
		for ( int i = 0; i < _swatches.Count; i++ ) _swatches[i].SetClass( "picked", _swatchFinishes[i] == paint.Finish );
		_hue.Set( paint.Hue, false );
		_tint.Set( paint.Tint, false );
		_motion.Set( paint.Motion ?? "", false );
		_speed.Set( paint.Speed, false );
		var colour = _colours.Of( finish, paint.Hue, paint.Tint );
		_colourSwatch.Style.BackgroundColor = colour;
		_colourHex.Text = PicassoColours.Hex( colour );
		_hue.Knob.Style.BackgroundColor = _colours.Hue( paint.Hue );
		_tint.Knob.Style.BackgroundColor = colour;
		_tint.Bar.Style.Set( "background-image", $"linear-gradient( to right, {Css( _colours.Own( finish ) )}, {Css( _colours.Hue( paint.Hue ) )} )" );

		var own = _part != Whole && _dresser.Cosmetics.Worn[_index].FindPart( _part ) is not null;
		_useWhole.SetClass( "hidden", !own );
		_hint.SetClass( "hidden", on is null || !on.Pinned || _partNames.Count <= 2 );
		if ( on is not null && !on.PartsColour ) _part = Whole;
	}

	// A colour as CSS, in whole numbers (they read the same in every culture)
	static string Css( Color colour ) => $"rgb( {(int)(colour.r * 255f)}, {(int)(colour.g * 255f)}, {(int)(colour.b * 255f)} )";

	/// <summary>
	/// A click on the picked item: picks the part under the mouse; true when it met the item (so the click picks no
	/// other cosmetic).
	/// </summary>
	public bool TakeClick()
	{
		if ( _index < 0 || HasClass( "hidden" ) ) return false;
		if ( _skins.SkinActive ) return _skins.TakeClick();
		if ( _partNames.Count <= 2 ) return false;

		var part = PartUnderMouse();
		if ( part == "" ) return false;
		PickPart( part );
		return true;
	}

	string PartUnderMouse()
	{
		var camera = _scene.Camera;
		if ( camera is null || !camera.IsValid() ) return "";
		return _dresser.PartAt( _index, camera.ScreenPixelToRay( Mouse.Position ) );
	}

	/// <summary>Opens the panel and its colour picker (the 3D context menu's Colour, the slot menu's Colour and skins).</summary>
	public void PickColour()
	{
		SetOpen( true );
		if ( !_open ) return;
		if ( _skins.SkinActive ) _skins.OpenPicker();
		else OpenPicker();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _index < 0 || HasClass( "hidden" ) ) return;
		// A cosmetic just put on is built a frame later: its parts show once it is there
		if ( _partsFor == "" ) Show( _index );
		_own.SetClass( "hidden", _skins.SkinActive );
		if ( _skins.SkinActive )
		{
			Light( "" );
			return;
		}

		// The part named under the mouse in the list, else the one under it on the item, else the picked one
		var lit = _hovered != Whole ? _hovered : "";
		if ( lit == "" && _partNames.Count > 2 && !HasHovered ) lit = PartUnderMouse();
		if ( lit == "" ) lit = _part;
		Light( lit );
	}

	void Light( string part )
	{
		var on = _index >= 0 ? _dresser.WornAt( _index ) : null;
		if ( on is not null ) on.Lit = part;
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Light( "" );
	}
}
