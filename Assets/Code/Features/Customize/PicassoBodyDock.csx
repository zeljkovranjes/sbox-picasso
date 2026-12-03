/// <summary>
/// Customize's Body dock (the morpher's home, at the workspace's right edge): presets first (builds Slim, Athletic,
/// Heavy; statures Short, Tall: one of each combines, a click on the worn one takes it off), then Height, then every
/// other proportion folded under "All proportions". The reset icon in the header puts the whole body back, with Undo
/// in a toast. Only dials the worn model has bones for are offered. Every part's own proportions are also in its
/// callout's panel, with handles to drag on the body.
/// </summary>
public sealed class PicassoBodyDock : Sandbox.UI.Panel
{
	PicassoLookSystem _looks;
	PicassoBodyDials _dials;
	PicassoBodyDialRows _rows;
	List<Sandbox.UI.Panel> _chips = new List<Sandbox.UI.Panel>();
	List<PicassoBodyPreset> _chipPresets = new List<PicassoBodyPreset>();
	PicassoIconButton _reset;
	bool _resetEnabled = true;

	public PicassoBodyDock( PicassoLookSystem looks, PicassoBodyRig rig )
	{
		_looks = looks;
		_dials = looks.Dials;
		_rows = new PicassoBodyDialRows( looks );
		AddClass( "picasso-body-dock" );

		var header = AddChild<Sandbox.UI.Panel>( "dock-header" );
		header.AddChild( new Sandbox.UI.Label( "Body" ) ).AddClass( "dock-title" );
		System.Action reset = () => ResetBody();
		_reset = header.AddChild( new PicassoIconButton( "reset", "Reset body", "", reset ) );
		_reset.AddClass( "dock-reset" );

		if ( rig is null || !rig.HasSegments )
		{
			var empty = AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( "No proportions here" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "This model has no bones Picasso can size." ) ).AddClass( "empty-text" );
			return;
		}

		// Builds on one row, statures on the next
		var presets = AddChild<Sandbox.UI.Panel>( "body-presets" );
		var builds = presets.AddChild<Sandbox.UI.Panel>( "preset-row" );
		var statures = presets.AddChild<Sandbox.UI.Panel>( "preset-row" );
		foreach ( var preset in _dials.Presets ) Chip( preset.Owns.Contains( "height" ) ? statures : builds, preset );

		var basic = AddChild( new PicassoPropertySection( "Character size", true ) );
		_rows.Add( basic, _dials.Find( "height" ) ).SetTip( "Your whole character, feet on the floor. Double-click puts it back" );

		var all = AddChild( new PicassoPropertySection( "All proportions", false ) );
		foreach ( var dial in _dials.All )
		{
			if ( dial.IsWhole() || rig.TopOf( dial.Segments, 0 ) < 0 ) continue;
			_rows.Add( all, dial ).SetTip( dial.Part + ". Or drag its handle on the body" );
		}
	}

	// A preset's word; picked (underlined) while your body has exactly its amounts
	void Chip( Sandbox.UI.Panel row, PicassoBodyPreset preset )
	{
		var chip = row.AddChild<Sandbox.UI.Panel>( "preset" );
		chip.AddChild( new Sandbox.UI.Label( preset.Label ) ).AddClass( "preset-name" );
		chip.Tooltip = preset.Owns.Contains( "height" ) ? preset.Label + " stature: height, neck, arms and legs" : preset.Label + " build: shoulders, chest, waist, hips, arms and legs";
		chip.TooltipClass = "picasso-tooltip";
		System.Action pick = () => Pick( preset );
		chip.AddEventListener( "onclick", pick );
		_chips.Add( chip );
		_chipPresets.Add( preset );
	}

	/// <summary>Puts the preset on; the one you wear comes off again (its dials back to the model's own).</summary>
	public void Pick( PicassoBodyPreset preset )
	{
		var look = _looks.Look;
		if ( _dials.Wears( preset, look ) )
		{
			for ( int i = 0; i < preset.Owns.Count; i++ ) look.SetBodyAmount( preset.Owns[i], 0f );
		}
		else _dials.Apply( preset, look );
		_looks.SaveSoon();
	}

	/// <summary>Every proportion back to the model's own, with Undo in a toast; returns the undo (null when nothing was changed).</summary>
	public System.Action ResetBody()
	{
		var look = _looks.Look;
		if ( look.Body is null || look.Body.Count == 0 ) return null;
		var kept = new List<PicassoBodyAmount>();
		foreach ( var amount in look.Body ) kept.Add( new PicassoBodyAmount { Dial = amount.Dial, Amount = amount.Amount } );
		look.Body.Clear();
		_looks.Save();

		System.Action undo = () =>
		{
			var now = _looks.Look;
			foreach ( var amount in kept ) now.SetBodyAmount( amount.Dial, amount.Amount );
			_looks.Save();
		};
		PicassoToasts.Show( this, "Body reset", "info", "Undo", undo );
		return undo;
	}

	public override void Tick()
	{
		base.Tick();
		_rows.Sync();
		var look = _looks.Look;
		for ( int i = 0; i < _chips.Count; i++ ) _chips[i].SetClass( "picked", _dials.Wears( _chipPresets[i], look ) );
		var changed = look.Body is not null && look.Body.Count > 0;
		if ( changed == _resetEnabled ) return;
		_resetEnabled = changed;
		_reset.SetEnabled( changed, "Your body is as its model made it" );
	}
}
