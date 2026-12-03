/// <summary>
/// The finish editor: one panel the Weapons window (a finish's view) and the Scenes inspector (a prop's finish) hold.
/// From the top: a live material ball (the finish on a turning sphere), the presets as chips, then sections in order
/// of what most players change: Surface (material, colour, metalness, roughness, glow), Effects (iridescence and its
/// film colour, holographic), Layer (which, its colour, amount, size, how it is laid on) and Motion (folded: how it
/// moves, how fast, which way). Every change shows at once: the ball is changed in place, and the owner is told
/// (<c>changed</c>, at most every <see cref="TellSeconds"/> while a slider is dragged, and once more when it settles)
/// so the weapon or prop shows it live. The panel edits its own copy of the finish.
/// </summary>
public sealed class PicassoFinishPanel : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/Features/Finishes/PicassoFinishPanel.scss";
	const string BallModel = "models/dev/sphere.vmdl";
	/// <summary>How often a drag tells the owner, at most (each tell may make a material for a prop's new code).</summary>
	public const float TellSeconds = 0.2f;

	PicassoItemFinish _finish;
	System.Action<PicassoItemFinish> _changed;
	PicassoTurntable _ball;
	Material _ballMaterial;
	Sandbox.UI.Panel _chips;
	List<Sandbox.UI.Panel> _chipPanels = new List<Sandbox.UI.Panel>();
	List<string> _chipNames = new List<string>();
	Sandbox.UI.Panel _sections;
	PicassoSlider _rough;
	bool _pending;
	RealTimeSince _sinceTold;

	/// <summary>The finish as edited now (a copy; the owner's is never touched).</summary>
	public PicassoItemFinish Finish => _finish;

	public PicassoFinishPanel( PicassoItemFinish finish, System.Action<PicassoItemFinish> changed )
	{
		StyleSheet.Load( StyleSheetPath );
		AddClass( "picasso-finish-panel" );
		_finish = new PicassoItemFinish();
		if ( finish is not null )
		{
			_finish.Name = finish.Name;
			_finish.CopyLook( finish );
		}
		_finish.Extras.Clamp();
		_changed = changed;

		var stage = AddChild<Sandbox.UI.Panel>( "pf-ball" );
		_ball = stage.AddChild( new PicassoTurntable( BallModel ) );
		_ballMaterial = PicassoFinishMaterial.Make( _finish );
		if ( _ballMaterial is not null ) _ball.Renderer.MaterialOverride = _ballMaterial;
		_ball.Redraw();

		var presets = AddChild( new PicassoPropertySection( "Presets", true ) );
		_chips = presets.Content.AddChild<Sandbox.UI.Panel>( "pf-chips" );
		foreach ( var name in PicassoFinishPresets.Names() ) Chip( name );

		_sections = AddChild<Sandbox.UI.Panel>( "pf-sections" );
		Build();
		MarkPreset();
	}

	/// <summary>A panel over finish code (a prop's): <paramref name="changed"/> gets the new code ("" never: a finish is always written out).</summary>
	public static PicassoFinishPanel ForCode( string code, System.Action<string> changed )
	{
		var finish = PicassoFinishCode.Parse( code ?? "" );
		if ( finish is null )
		{
			finish = PicassoFinishPresets.Make( "Brushed steel" );
			finish.Extras.Clear();
		}
		System.Action<PicassoItemFinish> written = f =>
		{
			var text = new PicassoItemFinishSource().Write( f );
			if ( changed is not null ) changed.Invoke( text );
		};
		return new PicassoFinishPanel( finish, written );
	}

	// ---- Presets

	void Chip( string name )
	{
		var chip = _chips.AddChild<Sandbox.UI.Panel>( "pf-chip" );
		var dot = chip.AddChild<Sandbox.UI.Panel>( "pf-dot" );
		dot.Style.Set( "background-color", PicassoFinishPresets.Swatch( name ) );
		var label = chip.AddChild( new Sandbox.UI.Label( name ) );
		label.AddClass( "pf-chip-name" );
		chip.Tooltip = PicassoFinishPresets.Summary( name );
		_chipPanels.Add( chip );
		_chipNames.Add( name );
		System.Action<Sandbox.UI.PanelEvent> pick = e => { UsePreset( name ); };
		chip.AddEventListener( "onclick", pick );
	}

	/// <summary>Takes preset <paramref name="name"/> (its chip's click): the sections show it and the owner hears at once. False for an unknown name.</summary>
	public bool UsePreset( string name )
	{
		var made = PicassoFinishPresets.Make( name );
		if ( made is null ) return false;
		_finish.CopyLook( made );
		Build();
		Changed( true );
		return true;
	}

	/// <summary>The preset the edited finish matches ("" for none), as its chip shows.</summary>
	public string PickedPreset => PicassoFinishPresets.NameOf( _finish );

	void MarkPreset()
	{
		var picked = PicassoFinishPresets.NameOf( _finish );
		for ( int i = 0; i < _chipPanels.Count; i++ ) _chipPanels[i].SetClass( "picked", _chipNames[i] == picked );
	}

	// ---- The sections (built again when a choice changes which rows show)

	void Build()
	{
		_sections.DeleteChildren( true );
		var extras = _finish.Extras;

		var surface = Section( "Surface", true );
		var basis = new PicassoSegmented();
		basis.Add( PicassoItemFinish.Shiny, "Shiny", "", "Metal or lacquer: reflects" );
		basis.Add( PicassoItemFinish.Plain, "Plain", "", "Paint, plastic, clay" );
		basis.Add( PicassoItemFinish.Glass, "Glass", "", "See-through" );
		basis.Set( _finish.Base, false );
		System.Action<string> setBasis = value =>
		{
			_finish.Base = value;
			Build();
			Changed( true );
		};
		basis.Changed = setBasis;
		Row( surface, "Material", "basis", "What it starts from" ).AddControl( basis );

		var colour = new PicassoWeaponColour( false );
		colour.Set( _finish.Colour );
		System.Action<string> setColour = value =>
		{
			if ( value == "" ) return;
			_finish.Colour = value;
			Changed( false );
		};
		colour.Changed = setColour;
		Row( surface, "Colour", "colour", "" ).AddControl( colour );

		System.Action<float> setMetal = v => { _finish.Metalness = v; Changed( false ); };
		Slider( surface, "Metalness", "0 paint, 1 bare metal", 0f, 1f, 1f, _finish.Metalness, setMetal );
		System.Action<float> setRough = v => { _finish.Roughness = v; Changed( false ); };
		_rough = Slider( surface, "Roughness", "0 mirror, 1 chalk", 0f, 1f, 0.5f, _finish.Roughness < 0f ? ( _finish.Base == PicassoItemFinish.Plain ? PicassoFinishMaterial.PlainRoughness : PicassoFinishMaterial.ShinyRoughness ) : _finish.Roughness, setRough );
		System.Action<float> setGlow = v => { _finish.Glow = v; Changed( false ); };
		Slider( surface, "Glow", "Lights itself in its colour", 0f, 1f, 0f, _finish.Glow, setGlow );

		if ( _finish.Base == PicassoItemFinish.Glass )
		{
			var glass = Section( "Effects", true );
			var why = glass.Content.AddChild( new Sandbox.UI.Label( "Glass can't hold effects, layers or motion: pick Shiny or Plain to add them." ) );
			why.AddClass( "pf-hint" );
			return;
		}

		var effects = Section( "Effects", true );
		System.Action<float> setIrid = v => { extras.Iridescence = v; Changed( false ); };
		Slider( effects, "Iridescence", "Colours that shift as it turns, like oil on water", 0f, 1f, 0f, extras.Iridescence, setIrid );
		System.Action<float> setFilm = v => { extras.Film = v; Changed( false ); };
		Slider( effects, "Film colour", "Which colours the iridescence shifts through", 0f, 1f, 0.5f, extras.Film, setFilm );
		System.Action<float> setHolo = v => { extras.Holographic = v; Changed( false ); };
		Slider( effects, "Holographic", "A rainbow foil that flashes and sparkles", 0f, 1f, 0f, extras.Holographic, setHolo );

		var layer = Section( "Layer", true );
		var pick = new PicassoDropdown();
		pick.Add( "0", "None" );
		for ( int i = 1; i < PicassoFinishLayers.Count; i++ ) pick.Add( i.ToString(), PicassoFinishLayers.Name( i ) );
		pick.Default = "0";
		pick.Set( extras.Layer.ToString(), false );
		System.Action<string> setLayer = value =>
		{
			var id = int.Parse( value );
			extras.Layer = id > PicassoFinishLayers.None && id < PicassoFinishLayers.Count ? id : PicassoFinishLayers.None;
			if ( extras.Motion == PicassoFinishNames.Flipbook && !PicassoFinishLayers.IsFlipbook( extras.Layer ) ) extras.Motion = PicassoFinishNames.Still;
			Build();
			Changed( true );
		};
		pick.Changed = setLayer;
		Row( layer, "Layer", "choice", PicassoFinishLayers.Summary( extras.Layer ) ).AddControl( pick );

		if ( extras.Layer > PicassoFinishLayers.None )
		{
			var layerColour = new PicassoWeaponColour( false );
			layerColour.Set( extras.LayerColour );
			System.Action<string> setLayerColour = value =>
			{
				if ( value == "" ) return;
				extras.LayerColour = value;
				Changed( false );
			};
			layerColour.Changed = setLayerColour;
			Row( layer, PicassoFinishLayers.HasOwnColours( extras.Layer ) ? "Tint" : "Colour", "colour", "" ).AddControl( layerColour );

			System.Action<float> setAmount = v => { extras.LayerAmount = v; Changed( false ); };
			Slider( layer, "Amount", "How much of the layer shows", 0f, 1f, 1f, extras.LayerAmount, setAmount );
			System.Action<float> setScale = v => { extras.LayerScale = v; Changed( false ); };
			var scale = Slider( layer, "Repeats", "How many times it repeats across the surface", PicassoFinishExtras.MinScale, 12f, 2f, extras.LayerScale, setScale );
			scale.Decimals = 1;

			var mode = new PicassoSegmented();
			for ( int i = 0; i < PicassoFinishNames.ModeCount; i++ ) mode.Add( i.ToString(), PicassoFinishNames.Mode( i ), "", PicassoFinishNames.ModeSummary( i ) );
			mode.Set( extras.LayerMode.ToString(), false );
			System.Action<string> setMode = value =>
			{
				extras.LayerMode = int.Parse( value );
				Changed( true );
			};
			mode.Changed = setMode;
			Row( layer, "Laid on as", "basis", "" ).AddControl( mode );
		}

		var motion = Section( "Motion", extras.Motion != PicassoFinishNames.Still );
		var moves = new PicassoSegmented();
		for ( int i = 0; i < PicassoFinishNames.MotionCount; i++ )
		{
			// Flipbook only plays the flipbook layers; Scroll needs a layer to slide
			if ( i == PicassoFinishNames.Flipbook && !PicassoFinishLayers.IsFlipbook( extras.Layer ) ) continue;
			if ( i == PicassoFinishNames.Scroll && extras.Layer == PicassoFinishLayers.None ) continue;
			moves.Add( i.ToString(), PicassoFinishNames.Motion( i ), "", PicassoFinishNames.MotionSummary( i ) );
		}
		moves.Set( extras.Motion.ToString(), false );
		System.Action<string> setMotion = value =>
		{
			extras.Motion = int.Parse( value );
			Build();
			Changed( true );
		};
		moves.Changed = setMotion;
		Row( motion, "Moves", "basis", PicassoFinishNames.MotionSummary( extras.Motion ) ).AddControl( moves );

		if ( extras.Motion != PicassoFinishNames.Still )
		{
			System.Action<float> setSpeed = v => { extras.Speed = v; Changed( false ); };
			Slider( motion, "Speed", "How fast it moves", 0f, PicassoFinishExtras.MaxSpeed, 1f, extras.Speed, setSpeed );
		}
		if ( extras.Motion == PicassoFinishNames.Scroll )
		{
			System.Action<float> setDirection = v => { extras.Direction = v; Changed( false ); };
			var direction = Slider( motion, "Direction", "Which way it slides, in degrees", 0f, 359f, 0f, extras.Direction, setDirection );
			direction.Decimals = 0;
			direction.Unit = "°";
		}
	}

	PicassoPropertySection Section( string title, bool open )
	{
		return _sections.AddChild( new PicassoPropertySection( title, open ) );
	}

	PicassoPropertyRow Row( PicassoPropertySection section, string title, string kind, string hint )
	{
		var row = section.Add( new PicassoPropertyRow( title, kind ) );
		if ( hint != "" ) row.SetHint( hint );
		return row;
	}

	PicassoSlider Slider( PicassoPropertySection section, string title, string hint, float min, float max, float start, float value, System.Action<float> changed )
	{
		var row = Row( section, title, "number", hint );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Default = start;
		slider.Set( value, false );
		slider.Changed = changed;
		return slider;
	}

	// ---- Telling

	void Changed( bool now )
	{
		_finish.Extras.Clamp();
		PicassoFinishMaterial.Fill( _ballMaterial, _finish );
		_ball.Redraw();
		MarkPreset();
		_pending = true;
		if ( now || _sinceTold >= TellSeconds ) Tell();
	}

	void Tell()
	{
		_pending = false;
		_sinceTold = 0f;
		var changed = _changed;
		if ( changed is not null ) changed.Invoke( _finish );
	}

	public override void Tick()
	{
		base.Tick();
		// A drag's last value reaches the owner once it settles
		if ( _pending && _sinceTold >= TellSeconds ) Tell();
	}
}
