/// <summary>
/// Customize's Body side (the morpher's home, a column of its own at the workspace's right edge), three glass panels
/// with stage between them:
/// - Body: presets (builds Slim, Athletic, Heavy; statures Short, Tall: one of each combines, a click on the worn one
///   takes it off) and Size; the reset icon in its header puts the whole body back, with Undo in a toast;
/// - Proportions: every other dial, in "Head and torso" and "Arms and legs" (it scrolls when the screen is short);
/// - Skin: the model's skin tones as picture tiles (your avatar's first; see <see cref="PicassoChoiceTiles"/>), shown
///   only when the model has two or more.
/// Only dials the worn model has bones for are offered. Every part's own proportions are also in its callout's panel,
/// with handles to drag on the body.
/// </summary>
public sealed class PicassoBodyDock : Sandbox.UI.Panel
{
	const string AvatarChoice = "Avatar";

	PicassoLookSystem _looks;
	PicassoBodyDials _dials;
	PicassoBodyDialRows _rows;
	List<Sandbox.UI.Panel> _chips = new List<Sandbox.UI.Panel>();
	List<PicassoBodyPreset> _chipPresets = new List<PicassoBodyPreset>();
	PicassoIconButton _reset;
	bool _resetEnabled = true;
	// The header of the panel made last
	Sandbox.UI.Panel _header;

	public PicassoBodyDock( PicassoLookSystem looks, PicassoBodyRig rig, SkinnedModelRenderer body )
	{
		_looks = looks;
		_dials = looks.Dials;
		_rows = new PicassoBodyDialRows( looks );
		AddClass( "picasso-body-dock" );

		var shape = Glass( "Body", "body-shape" );
		System.Action reset = () => ResetBody();
		_reset = _header.AddChild( new PicassoIconButton( "reset", "Reset body", "", reset ) );
		_reset.AddClass( "dock-reset" );

		if ( rig is null || !rig.HasSegments )
		{
			var empty = shape.AddChild<Sandbox.UI.Panel>( "picasso-empty" );
			empty.AddChild( new Sandbox.UI.Label( "No proportions here" ) ).AddClass( "empty-title" );
			empty.AddChild( new Sandbox.UI.Label( "This model has no bones Picasso can size." ) ).AddClass( "empty-text" );
		}
		else
		{
			// Builds on one row, statures on the next
			var presets = shape.AddChild<Sandbox.UI.Panel>( "body-presets" );
			var builds = presets.AddChild<Sandbox.UI.Panel>( "preset-row" );
			var statures = presets.AddChild<Sandbox.UI.Panel>( "preset-row" );
			foreach ( var preset in _dials.Presets ) Chip( preset.Owns.Contains( "height" ) ? statures : builds, preset );

			var size = shape.AddChild( new PicassoPropertySection( "Character size", true ) );
			_rows.Add( size, _dials.Find( "height" ) ).SetTip( "Your whole character, feet on the floor. Double-click puts it back" );

			// The rest by where they are: the head and the trunk, then the limbs
			var proportions = Glass( "Proportions", "body-proportions" );
			var scroll = proportions.AddChild<Sandbox.UI.Panel>( "body-panel-scroll picasso-scroll" );
			var trunk = scroll.AddChild( new PicassoPropertySection( "Head and torso", true ) );
			var limbs = scroll.AddChild( new PicassoPropertySection( "Arms and legs", true ) );
			foreach ( var dial in _dials.All )
			{
				if ( dial.IsWhole() || rig.TopOf( dial.Segments, 0 ) < 0 ) continue;
				var trunkDial = dial.Part == "Head" || dial.Part == "Torso";
				_rows.Add( trunkDial ? trunk : limbs, dial ).SetTip( dial.Part + ". Or drag its handle on the body" );
			}
			if ( trunk.Rows.Count == 0 ) trunk.AddClass( "hidden" );
			if ( limbs.Rows.Count == 0 ) limbs.AddClass( "hidden" );
		}

		if ( body is not null && body.Model is not null && body.Model.MaterialGroupCount >= 2 ) Skins( body );
		PicassoMotion.Stagger( this );
	}

	// One of the side's glass panels: a header with its title (kept in _header for its tools), then what is added to it
	Sandbox.UI.Panel Glass( string title, string kind )
	{
		var panel = AddChild<Sandbox.UI.Panel>( "customize-panel body-panel" );
		panel.AddClass( kind );
		_header = panel.AddChild<Sandbox.UI.Panel>( "dock-header" );
		_header.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "dock-title" );
		return panel;
	}

	// The model's skins as picture tiles: the head (as you wear it) in each skin
	void Skins( SkinnedModelRenderer body )
	{
		var model = body.Model;
		var path = model.ResourcePath ?? "";
		var panel = Glass( "Skin", "body-skin" );
		var values = new List<string>();
		var labels = new List<string>();
		var icons = new List<string>();
		values.Add( "" );
		labels.Add( AvatarChoice );
		icons.Add( "person" );
		for ( int i = 0; i < model.MaterialGroupCount; i++ )
		{
			var name = model.GetMaterialGroupName( i );
			values.Add( name );
			labels.Add( PicassoLabel.WordsWithout( name, "skin" ) );
			icons.Add( "" );
		}

		// Pictured on the head when the model has a head group (else the whole model)
		var head = "";
		foreach ( var group in model.BodyParts )
			if ( group.Name.ToLowerInvariant() == "head" ) head = group.Name;
		var stills = _looks.ChoiceStills;
		System.Func<string, Texture> still = value => stills.Still( path, head, HeadChoice( head ), value );
		System.Func<string, bool> failed = value => stills.Failed( path, head, HeadChoice( head ), value );
		System.Func<string> get = () => _looks.Look.Skin;
		System.Action<string> set = value => _looks.Look.Skin = value;
		var tiles = panel.AddChild( new PicassoChoiceTiles( _looks, values, labels, icons, still, failed, get, set ) );
		tiles.AddClass( "compact" );
		tiles.AddClass( "picasso-scroll" );
	}

	// The head look your look picks (its first while it is your avatar's)
	int HeadChoice( string head ) => head == "" ? 0 : Math.Max( 0, _looks.Look.BodyGroup( head ) );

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
