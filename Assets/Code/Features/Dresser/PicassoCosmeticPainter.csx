/// <summary>
/// The picked cosmetic's colour, the Dresser's Colour tab (shown while one is picked): its parts to colour (the whole
/// item, then each of its materials, as chips), the finishes as swatches, a colour field with its live swatch that opens
/// the colour picker, and, under "Fine tune", the hue and strength strips Customize paints with; then which of its parts
/// show ("Parts": a row a material, its eye hides the part and shows it again; a rigid item of several materials only,
/// also under a skin). While one of its skins is in use (<see cref="PicassoCosmeticSkins"/>, the Skins tab) its own
/// colours give way to a note leading there. The whole item's colour shows on every part without its own; a part's own
/// wins. A part is picked from the chips or on the item itself (a pinned one): the part under the mouse lights up, a
/// click picks it. A picked colour becomes the nearest paint the finish can show (a hue blended in from the finish's
/// own colour).
/// </summary>
public sealed class PicassoCosmeticPainter : Sandbox.UI.Panel
{
	const string OwnColour = "Own colour";
	// "" is the whole item
	const string Whole = "";

	PicassoDresserSystem _dresser;
	Scene _scene;
	System.Action _changed;
	System.Action _before;
	PicassoFinishes _finishes = new PicassoFinishes();
	PicassoFaceColours _colours = new PicassoFaceColours();

	int _index = -1;
	string _part = Whole;
	string _hovered = Whole;
	string _partsFor = "";
	// The built item the parts were last shown for: the rack builds a new one when the item at that place changes
	PicassoWornCosmetic _partsOn;

	Sandbox.UI.Panel _parts;
	List<Sandbox.UI.Panel> _partChips = new List<Sandbox.UI.Panel>();
	List<string> _partNames = new List<string>();
	List<Sandbox.UI.Panel> _swatches = new List<Sandbox.UI.Panel>();
	List<string> _swatchFinishes = new List<string>();
	PicassoSlider _hue;
	PicassoSlider _tint;
	PicassoButton _useWhole;
	Sandbox.UI.Panel _swatchRow;
	Sandbox.UI.Label _finishHeading;
	Sandbox.UI.Label _oneColour;
	Sandbox.UI.Panel _colourField;
	Sandbox.UI.Panel _colourSwatch;
	Sandbox.UI.Label _colourHex;
	PicassoPropertySection _more;
	// The cosmetic's own colours (hidden while one of its skins is in use, the note shown instead) and its skins
	Sandbox.UI.Panel _own;
	Sandbox.UI.Panel _skinNote;
	PicassoCosmeticSkins _skins;
	PicassoDropdown _motion;
	PicassoSlider _speed;
	// Which parts show: a row a part (its material), its eye at the end; when the undo was last noted (one step for a
	// section's reset of several)
	PicassoPropertySection _shownParts;
	List<PicassoIconButton> _eyes = new List<PicassoIconButton>();
	List<string> _eyeNames = new List<string>();
	float _undoNotedAt = -1f;

	/// <param name="skins">The cosmetic's skins (shown elsewhere: the Skins tab); a skin in use takes the place of the own colours.</param>
	/// <param name="changed">Told after a colour changes or a part is hidden or shown (to save it).</param>
	/// <param name="before">Told before a part is hidden or shown (to note the undo).</param>
	public PicassoCosmeticPainter( PicassoDresserSystem dresser, Scene scene, PicassoCosmeticSkins skins, System.Action changed, System.Action before )
	{
		_dresser = dresser;
		_scene = scene;
		_skins = skins;
		_changed = changed;
		_before = before;
		AddClass( "cosmetic-paint" );

		// A skin in use: its look is edited under Skins
		_skinNote = AddChild<Sandbox.UI.Panel>( "dresser-note-block" );
		_skinNote.AddChild( new Sandbox.UI.Label( "A skin is in use: its colours are edited under Skins." ) ).AddClass( "dresser-note" );
		var noteTools = _skinNote.AddChild<Sandbox.UI.Panel>( "dresser-note-tools" );
		System.Action own = () =>
		{
			_skins.UseOwnColours();
			Refresh();
		};
		noteTools.AddChild( new PicassoButton( "Its own colours", "ghost", own ) );
		System.Action edit = () =>
		{
			var told = EditSkin;
			if ( told is not null ) told();
		};
		noteTools.AddChild( new PicassoButton( "Edit the skin", "secondary", edit ) );
		_skinNote.AddClass( "hidden" );

		_own = AddChild<Sandbox.UI.Panel>( "own-colours" );
		_parts = _own.AddChild<Sandbox.UI.Panel>( "paint-parts" );
		// Parts are also picked on the item itself: the one under the mouse lights up
		_parts.Tooltip = "Or point at a part on the item and click it";
		_parts.TooltipClass = "picasso-tooltip";

		_finishHeading = _own.AddChild( new Sandbox.UI.Label( "Finish" ) );
		_finishHeading.AddClass( "paint-heading" );
		_swatchRow = _own.AddChild<Sandbox.UI.Panel>( "swatches" );
		Swatch( _swatchRow, "", OwnColour );
		foreach ( var finish in _finishes.All ) Swatch( _swatchRow, finish.Name, finish.Name );
		_oneColour = _own.AddChild( new Sandbox.UI.Label( "Clothes that bend with your body take one colour over all their parts and show every part. Turn on Free placement (F) to colour or hide its parts one by one." ) );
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

		// Which parts show, also under a skin; each part's eye hides it and shows it again
		_shownParts = AddChild( new PicassoPropertySection( "Parts", true ) );
		_shownParts.AddClass( "hidden" );

		SetClass( "hidden", true );
	}

	/// <summary>Whether its tab shows: the part under the mouse lights up and a click on the item picks a part only then.</summary>
	public bool Active { get; set; } = true;

	/// <summary>What the note's "Edit the skin" does (shows the Skins tab).</summary>
	public System.Action EditSkin { get; set; }

	/// <summary>Follows the worn cosmetic at <paramref name="index"/> (shown), or hides with -1.</summary>
	public void Show( int index )
	{
		if ( index != _index )
		{
			Light( "" );
			_index = index;
			_part = Whole;
			_partsFor = "";
		}
		SetClass( "hidden", index < 0 );
		if ( index < 0 ) return;

		// Skins are kept per player: dressing someone else, only the item's own colours are edited
		_skins.SetClass( "hidden", _dresser.Guest );
		if ( !_dresser.Guest ) _skins.Show( index );
		Refresh();
	}

	/// <summary>Whether one of the item's skins shows in place of its own colours (never while dressing someone else).</summary>
	public bool Skinned => !_dresser.Guest && _skins.SkinActive;

	// The paint being changed: the picked part's own (made from the whole item's on its first change), or the whole item's
	PicassoPaint Paint()
	{
		var cosmetic = _dresser.Editing[_index];
		return _part == Whole ? cosmetic.Paint : cosmetic.PartPaint( _part );
	}

	// The paint shown: the picked part's colour as it shows now, or the whole item's
	PicassoPaint Shown()
	{
		var cosmetic = _dresser.Editing[_index];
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

	// Its parts as chips and as rows with their eyes, made again when another cosmetic is shown; the picked chip
	// underlined, each eye open or crossed out
	void ShowParts( PicassoWornCosmetic on )
	{
		_partsOn = on;
		var key = _index + ":" + (on.Model is not null ? on.Model.ResourcePath : "");
		if ( key != _partsFor )
		{
			_partsFor = key;
			_parts.DeleteChildren( true );
			_partChips.Clear();
			_partNames.Clear();
			_shownParts.Content.DeleteChildren( true );
			_shownParts.Rows.Clear();
			_eyes.Clear();
			_eyeNames.Clear();
			PartChip( Whole, "Whole item" );
			foreach ( var material in on.Materials )
			{
				if ( material == "" || _partNames.Contains( material ) ) continue;
				PartChip( material, Pretty( material ) );
				if ( on.NearParts.Contains( material ) ) ShownRow( material );
			}
		}

		// One part, or clothes with several (they bend with the body: one colour over all of them): the whole item only
		var parted = on.PartsColour && _partNames.Count > 2;
		_parts.SetClass( "hidden", !parted );
		_swatchRow.SetClass( "hidden", !on.PartsColour );
		_finishHeading.SetClass( "hidden", !on.PartsColour );
		_oneColour.SetClass( "hidden", on.PartsColour );
		for ( int i = 0; i < _partChips.Count; i++ ) _partChips[i].SetClass( "on", _partNames[i] == _part );

		// Parts hide only on a rigid item of several (it is put together from them); one always shows
		_shownParts.SetClass( "hidden", !on.PartsHide || _eyes.Count < 2 );
		var shown = 0;
		for ( int i = 0; i < _eyeNames.Count; i++ )
			if ( !Hidden( _eyeNames[i] ) ) shown++;
		for ( int i = 0; i < _eyes.Count; i++ )
		{
			var hidden = Hidden( _eyeNames[i] );
			var title = Pretty( _eyeNames[i] );
			var eye = _eyes[i];
			eye.SetIcon( hidden ? "eye-off" : "eye" );
			eye.Rename( hidden ? "Show " + title : "Hide " + title );
			eye.SetEnabled( hidden || shown > 1, "One part always shows: take the item off to hide all of it" );
			_shownParts.Rows[i].SetClass( "part-off", hidden );
		}
	}

	// A part's row: its name (the part lights up on the item while the mouse is over it) and its eye, which hides the
	// part and shows it again. A hidden part's row counts as changed: its reset, and the section's, show it again
	void ShownRow( string material )
	{
		var title = Pretty( material );
		var row = _shownParts.Add( new PicassoPropertyRow( title, "cosmetic-part" ) );
		row.AddClass( "part-shown" );
		row.SetTip( "Hidden parts aren't drawn, for you or anyone" );
		System.Action flip = () => SetShown( material, Hidden( material ) );
		var eye = new PicassoIconButton( "eye", "Hide " + title, "", flip );
		eye.AddClass( "part-eye" );
		row.AddControl( eye );
		System.Func<bool> hidden = () => Hidden( material );
		row.ChangedWhen = hidden;
		System.Action show = () => SetShown( material, true );
		row.ResetWith = show;
		System.Action enter = () => _hovered = material;
		System.Action leave = () => _hovered = Whole;
		row.AddEventListener( "onmouseenter", enter );
		row.AddEventListener( "onmouseleave", leave );
		_eyes.Add( eye );
		_eyeNames.Add( material );
	}

	// Whether the picked cosmetic hides part <paramref name="material"/>
	bool Hidden( string material ) => _index >= 0 && _index < _dresser.Editing.Count && _dresser.Editing[_index].Hides( material );

	// Shows part <paramref name="material"/> again or hides it (never the last one shown), as one undo step (several in
	// one frame, a section's reset, are one step too)
	void SetShown( string material, bool shown )
	{
		if ( _index < 0 || _index >= _dresser.Editing.Count || Hidden( material ) != shown ) return;
		if ( !shown )
		{
			var left = 0;
			foreach ( var name in _eyeNames )
				if ( name != material && !Hidden( name ) ) left++;
			if ( left == 0 ) return;
		}
		if ( _undoNotedAt != RealTime.Now )
		{
			_undoNotedAt = RealTime.Now;
			_before();
		}
		_dresser.Editing[_index].SetShown( material, shown );
		Edited();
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
		_dresser.Editing[_index].ClearPart( _part );
		Edited();
	}

	// The picked swatch, the colour field, the strips at the paint's values, the strength strip running from the
	// finish's own colour to the hue's, and whether the picked part has its own colour
	void Refresh()
	{
		if ( _index < 0 || _index >= _dresser.Editing.Count ) return;
		_own.SetClass( "hidden", Skinned );
		_skinNote.SetClass( "hidden", !Skinned );

		var on = _dresser.EditingAt( _index );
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

		var own = _part != Whole && _dresser.Editing[_index].FindPart( _part ) is not null;
		_useWhole.SetClass( "hidden", !own );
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
		if ( Skinned ) return _skins.Active && _skins.TakeClick();
		if ( !Active ) return false;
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
		return _dresser.EditingPartAt( _index, camera.ScreenPixelToRay( Mouse.Position ) );
	}

	/// <summary>Opens the picked cosmetic's colour picker (the 3D context menu's Colour, the worn list's colour icon).</summary>
	public void PickColour()
	{
		if ( _index < 0 ) return;
		if ( Skinned ) _skins.OpenPicker();
		else OpenPicker();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _index < 0 || HasClass( "hidden" ) ) return;
		// A cosmetic just put on (or put on in place of another) is built a frame later: its parts show once it is there
		var built = _dresser.EditingAt( _index );
		if ( _partsFor == "" || (built is not null && built != _partsOn) ) Show( _index );
		_own.SetClass( "hidden", Skinned );
		_skinNote.SetClass( "hidden", !Skinned );
		if ( Skinned || !Active )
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
		var on = _index >= 0 ? _dresser.EditingAt( _index ) : null;
		if ( on is not null ) on.Lit = part;
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		Light( "" );
	}
}
