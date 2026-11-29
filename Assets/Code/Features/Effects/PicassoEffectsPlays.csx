/// <summary>
/// The Effects page's "When it plays" picker for the open effect, flat inside the page's folded "Advanced" section
/// (its rows join that section's, so its reset and search cover them): when it plays, always or on an event; once, for
/// some seconds or until the next time; on which part getting hit or which key; then, under "Skin colour", a skin
/// part's colour change for a while or for good, its colour with a live swatch. No code needed, yet the code is the
/// truth: a change writes the matching block into the effect's script (<see cref="PicassoFxTrigger"/>; the code editor
/// shows it), and the picker follows the script while its block is still the picker's own ("Set in the code"
/// otherwise). Changes are written 0.4 s after the last one.
/// </summary>
public sealed class PicassoEffectsPlays : Sandbox.UI.Panel
{
	const float WriteAfter = 0.4f;

	PicassoEffectsSystem _effects;
	PicassoCodeEditor _editor;
	PicassoFxTrigger _trigger = new PicassoFxTrigger();

	PicassoDropdown _event;
	PicassoSegmented _mode;
	PicassoSlider _seconds;
	PicassoDropdown _part;
	Sandbox.UI.TextEntry _key;
	PicassoDropdown _skinPart;
	Sandbox.UI.TextEntry _colour;
	PicassoColourSwatch _swatch;
	PicassoSegmented _forGood;
	Sandbox.UI.Label _note;
	PicassoPropertyRow _modeRow;
	PicassoPropertyRow _secondsRow;
	PicassoPropertyRow _partRow;
	PicassoPropertyRow _keyRow;
	PicassoPropertyRow _skinRow;
	PicassoPropertyRow _colourRow;
	PicassoPropertyRow _forGoodRow;
	PicassoPropertySection _section;
	Sandbox.UI.Panel _skin;

	string _id = "";
	string _shownSource;
	string _shownKey = "";
	string _shownColour = "";
	bool _filling;
	bool _pending;
	float _changedAt;

	public PicassoEffectsPlays( PicassoEffectsSystem effects, PicassoCodeEditor editor, PicassoPropertySection section )
	{
		_effects = effects;
		_editor = editor;
		AddClass( "plays" );

		_section = section;
		AddChild( new Sandbox.UI.Label( "When it plays" ) ).AddClass( "fx-subhead" );
		var head = Row( this, new PicassoPropertyRow( "When", "plays-event" ) );
		head.SetHint( "Always, or each time something happens" );
		_event = head.AddDropdown();
		for ( int i = 0; i < _trigger.Events.Count; i++ ) _event.Add( _trigger.Events[i], _trigger.Words[i] );
		_event.Changed = value => Changed();

		_modeRow = Row( this, new PicassoPropertyRow( "How long", "plays-mode" ) );
		_mode = new PicassoSegmented();
		_modeRow.AddControl( _mode );
		_mode.Add( PicassoFxTrigger.Once, "Once", "", "Plays once each time" );
		_mode.Add( PicassoFxTrigger.For, "A time", "", "Shows for the seconds below each time" );
		_mode.Add( PicassoFxTrigger.Toggle, "Till next", "", "Shows until the next time, then hides" );
		_mode.Changed = value => Changed();

		_secondsRow = Row( this, new PicassoPropertyRow( "Seconds", "plays-seconds" ) );
		_seconds = _secondsRow.AddSlider();
		_seconds.Min = 0.1f;
		_seconds.Max = 10f;
		_seconds.Step = 0.1f;
		_seconds.Default = 2f;
		_seconds.Decimals = 1;
		_seconds.Unit = " s";
		_seconds.Changed = value => Changed();

		_partRow = Row( this, new PicassoPropertyRow( "Part hit", "plays-part" ) );
		_part = _partRow.AddDropdown();
		_part.Add( "", "Any part" );
		foreach ( var part in _trigger.Parts ) _part.Add( part, Title( part ) );
		_part.Changed = value => Changed();

		_keyRow = Row( this, new PicassoPropertyRow( "Key", "plays-key" ) );
		_keyRow.SetHint( "One letter or number; plays while the menu is closed" );
		_key = Field( _keyRow, "a letter or number" );

		_skin = AddChild<Sandbox.UI.Panel>( "plays" );
		_skin.AddChild( new Sandbox.UI.Label( "Skin colour" ) ).AddClass( "fx-subhead" );
		_skinRow = Row( _skin, new PicassoPropertyRow( "Skin", "plays-skin" ) );
		_skinRow.SetHint( "Colour a part of you as it plays" );
		_skinPart = _skinRow.AddDropdown();
		_skinPart.Add( "", "No change" );
		foreach ( var part in _trigger.Parts ) _skinPart.Add( part, "Colour the " + part );
		_skinPart.Changed = value => Changed();

		_colourRow = Row( _skin, new PicassoPropertyRow( "Colour", "plays-colour" ) );
		_colour = Field( _colourRow, "#ff3030" );
		_swatch = _colour.Parent.AddChild( new PicassoColourSwatch() );
		_swatch.Watch( _colour );
		System.Action pick = PickColour;
		_swatch.Clicked = pick;

		_forGoodRow = Row( _skin, new PicassoPropertyRow( "Keep it", "plays-good" ) );
		_forGood = new PicassoSegmented();
		_forGoodRow.AddControl( _forGood );
		_forGood.Add( "moment", "A moment", "", "The colour goes back after the effect has played" );
		_forGood.Add( "good", "For good", "", "The colour stays while the effect is worn" );
		_forGood.Changed = value => Changed();

		_note = AddChild( new Sandbox.UI.Label( "" ) );
		_note.AddClass( "plays-note" );
		Note( "" );
	}

	// A row in its place under a sub-heading, counted among the Advanced section's rows (reset, search)
	PicassoPropertyRow Row( Sandbox.UI.Panel place, PicassoPropertyRow row )
	{
		place.AddChild( row );
		_section.Rows.Add( row );
		return row;
	}

	// A note under the picker, hidden while it says nothing
	void Note( string text )
	{
		_note.Text = text;
		_note.SetClass( "hidden", text == "" );
	}

	// A text field in a row's control place
	static Sandbox.UI.TextEntry Field( PicassoPropertyRow row, string placeholder )
	{
		var box = new Sandbox.UI.Panel();
		box.AddClass( "picasso-search-field" );
		box.AddClass( "plays-field" );
		row.AddControl( box );
		var entry = box.AddChild( new Sandbox.UI.TextEntry() );
		entry.AddClass( "picasso-field" );
		entry.Placeholder = placeholder;
		return entry;
	}

	// The swatch beside the colour opens the colour panel; picking writes the hex into the field
	void PickColour()
	{
		System.Action<string> changed = hex => _colour.Text = hex;
		System.Action<string> committed = hex => _colour.Text = hex;
		PicassoColourPanel.OpenBelow( _swatch, CleanColour( _colour.Text ), changed, committed );
	}

	static string Title( string part ) => part.Substring( 0, 1 ).ToUpperInvariant() + part.Substring( 1 );

	/// <summary>Shows the picker for library effect <paramref name="id"/> ("" for none: hidden).</summary>
	public void Use( string id )
	{
		id = id ?? "";
		SetClass( "hidden", id == "" );
		if ( id == _id ) return;
		if ( _pending ) Write();
		_id = id;
		_shownSource = null;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _id == "" ) return;

		var key = _key.Text ?? "";
		var colour = _colour.Text ?? "";
		if ( !_filling && (key != _shownKey || colour != _shownColour) )
		{
			_shownKey = key;
			_shownColour = colour;
			Changed();
		}

		if ( _pending )
		{
			if ( RealTime.Now - _changedAt >= WriteAfter ) Write();
			return;
		}

		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 ) return;
		var source = _effects.EffectSource( index );
		if ( source != _shownSource ) Fill( source );
	}

	// The picker follows the script: its block read back, or "set in the code"
	void Fill( string source )
	{
		_shownSource = source;
		_filling = true;
		var own = _trigger.Read( source );
		_event.Set( own ? _trigger.Event : "", false );
		_mode.Set( _trigger.Mode, false );
		_seconds.Set( _trigger.Seconds, false );
		_part.Set( _trigger.HurtPart, false );
		_key.Text = _trigger.Key;
		_skinPart.Set( _trigger.SkinPart, false );
		_colour.Text = _trigger.SkinColour;
		_forGood.Set( _trigger.SkinForGood ? "good" : "moment", false );
		_shownKey = _key.Text ?? "";
		_shownColour = _colour.Text ?? "";
		_filling = false;
		Note( own ? "" : "Set in the code: its When it plays block was changed by hand. Pick here to write it again." );
		Rows();
	}

	void Changed()
	{
		if ( _filling ) return;
		_pending = true;
		_changedAt = RealTime.Now;
		Rows();
	}

	// Only the rows the chosen event and mode use
	void Rows()
	{
		var happens = _event.Value;
		var always = happens == "" || happens == PicassoFxTrigger.Always;
		_modeRow.SetClass( "hidden", always );
		_secondsRow.SetClass( "hidden", always || _mode.Value != PicassoFxTrigger.For );
		_partRow.SetClass( "hidden", happens != "hurt" );
		_keyRow.SetClass( "hidden", happens != "key" );
		_skin.SetClass( "hidden", always );
		_colourRow.SetClass( "hidden", always || _skinPart.Value == "" );
		_forGoodRow.SetClass( "hidden", always || _skinPart.Value == "" );
	}

	// Writes the picked trigger into the effect's script (through the code editor when it has the effect open)
	void Write()
	{
		_pending = false;
		var index = _effects.Library.IndexOf( _id );
		if ( index < 0 || _event.Value == "" ) return;

		// The code open on it: what was typed is kept first (the code window doesn't save until asked)
		var editing = _effects.Editing == _id && _editor.IsOpen;
		if ( editing )
		{
			_editor.Save();
			_editor.Close();
		}
		index = _effects.Library.IndexOf( _id );
		var source = _effects.EffectSource( index );

		_trigger.Event = _event.Value;
		_trigger.Mode = _mode.Value == "" ? PicassoFxTrigger.Once : _mode.Value;
		_trigger.Seconds = _seconds.Value;
		_trigger.HurtPart = _part.Value;
		_trigger.Key = CleanKey( _key.Text );
		_trigger.SkinPart = _skinPart.Value;
		_trigger.SkinColour = CleanColour( _colour.Text );
		_trigger.SkinForGood = _forGood.Value == "good";

		if ( _trigger.AnsweredInCode( source, _trigger.Event ) )
		{
			Note( $"This script has its own {_trigger.FunctionOf( _trigger.Event )}: change it in the code." );
			_shownSource = null;
		}
		else
		{
			var written = _trigger.Write( source );
			_effects.SetSource( index, written );
			Note( "" );
		}

		if ( editing ) _editor.Open( index );
	}

	// One lower-case letter or number
	static string CleanKey( string text )
	{
		text = (text ?? "").Trim().ToLowerInvariant();
		if ( text.Length == 0 ) return "g";
		var c = text[0];
		return (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ? text.Substring( 0, 1 ) : "g";
	}

	// "#rrggbb", else the picker's red
	static string CleanColour( string text )
	{
		text = (text ?? "").Trim().ToLowerInvariant();
		if ( !text.StartsWith( "#" ) ) text = "#" + text;
		if ( text.Length != 7 ) return "#ff3030";
		for ( int i = 1; i < 7; i++ )
		{
			var c = text[i];
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')) ) return "#ff3030";
		}

		return text;
	}
}
