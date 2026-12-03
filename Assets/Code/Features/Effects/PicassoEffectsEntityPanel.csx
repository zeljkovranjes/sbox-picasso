/// <summary>
/// A thing's effects and behaviour in the Scenes inspector (<see cref="For"/>): first its own effects, when it has
/// some (<see cref="PicassoEffectsEntity.Has"/>): per effect, whether it shows, its colour (double-click the name for
/// as made) and a saved or preset Picasso effect to play in its place, following it on and off; then "Behaviour", its
/// "When ... then ..." rules (<see cref="PicassoFxThingRule"/>), each a short card, with Add rule. Every change tells
/// <c>changed</c> the whole design (<see cref="PicassoFxEntityDesign"/>) at once.
/// </summary>
public sealed class PicassoEffectsEntityPanel : Sandbox.UI.Panel
{
	const string NoEffect = "";
	const string SavedPrefix = "s";
	const string PresetPrefix = "p";

	List<PicassoFxEntityEdit> _edits;
	List<PicassoFxThingRule> _rules;
	System.Action<string> _changed;
	PicassoEffectsSystem _system;
	List<string> _savedNames = new List<string>();
	List<string> _savedSources = new List<string>();
	List<PicassoEffectPreset> _presets = new List<PicassoEffectPreset>();
	Sandbox.UI.Panel _ruleList;

	/// <summary>The panel for <paramref name="thing"/> showing <paramref name="design"/>; <paramref name="changed"/> hears each new design.</summary>
	public static Sandbox.UI.Panel For( GameObject thing, string design, System.Action<string> changed ) => new PicassoEffectsEntityPanel( thing, design, changed );

	public PicassoEffectsEntityPanel( GameObject thing, string design, System.Action<string> changed )
	{
		AddClass( "fx-entity" );
		StyleSheet.Load( "/Code/Features/Effects/PicassoEffectsSound.scss" );
		_changed = changed;
		design = PicassoFxEntityDesign.Safe( design );
		_edits = PicassoFxEntityDesign.Read( design );
		_rules = PicassoFxEntityDesign.ReadRules( design );
		_system = thing is null || thing.Scene is null ? null : thing.Scene.GetSystem<PicassoEffectsSystem>();
		if ( _system is not null )
		{
			for ( int i = 0; i < _system.EffectCount; i++ )
			{
				_savedNames.Add( _system.EffectName( i ) );
				_savedSources.Add( _system.EffectSource( i ) );
			}
		}
		_presets = new PicassoEffectPresets().All;

		var groups = PicassoEffectsEntity.Groups( thing );
		for ( int g = 0; g < groups.Count; g++ ) Group( g, PicassoEffectsEntity.NameOf( groups[g], g ) );

		AddChild( new Sandbox.UI.Label( "Behaviour" ) ).AddClass( "fx-entity-title" );
		_ruleList = AddChild<Sandbox.UI.Panel>( "fx-entity-rules" );
		System.Action add = AddRule;
		AddChild( new PicassoButton( "Add rule", "ghost", add ) ).AddClass( "fx-entity-add" );
		ShowRules();
	}

	// ---- Its own effects

	// One effect: its name, Shows, Colour and Replace with
	void Group( int group, string name )
	{
		var title = AddChild( new Sandbox.UI.Label( name ) );
		title.AddClass( "fx-entity-title" );
		PicassoText.Clip( title );

		var showsRow = AddChild( new PicassoPropertyRow( "Shows", "fx-entity-shows" ) );
		showsRow.SetTip( "Off hides this effect (Back to original brings it back)" );
		var shows = showsRow.AddToggle();
		shows.Default = true;
		shows.Set( Edit( group ).On, false );
		System.Action<bool> setShows = on =>
		{
			Edit( group ).On = on;
			Tell();
		};
		shows.Changed = setShows;

		var colourRow = AddChild( new PicassoPropertyRow( "Colour", "fx-entity-colour" ) );
		colourRow.SetTip( "Its particles and light in one colour. Double-click the name for its own colours" );
		System.Func<string> getColour = () => Edit( group ).Colour;
		System.Action<string> setColour = hex =>
		{
			Edit( group ).Colour = hex;
			Tell();
		};
		var swatch = Swatch( colourRow, getColour, setColour, "#ffffff" );
		System.Func<bool> colourChanged = () => Edit( group ).Colour != "";
		colourRow.ChangedWhen = colourChanged;
		System.Action resetColour = () =>
		{
			Edit( group ).Colour = "";
			swatch.Show( "#ffffff" );
			swatch.SetClass( "as-made", true );
			Tell();
		};
		colourRow.ResetWith = resetColour;

		var swapRow = AddChild( new PicassoPropertyRow( "Replace with", "fx-entity-swap" ) );
		swapRow.SetTip( "A saved or preset Picasso effect plays where this one was, while it would be on" );
		System.Func<string> getSwap = () => Edit( group ).Swap;
		System.Action<string> setSwap = source =>
		{
			Edit( group ).Swap = source;
			Tell();
		};
		EffectPicker( swapRow, getSwap, setSwap );
	}

	// The edit for a group, made (as made) when it has none yet
	PicassoFxEntityEdit Edit( int group )
	{
		var edit = PicassoFxEntityDesign.Find( _edits, group );
		if ( edit is not null ) return edit;
		edit = new PicassoFxEntityEdit();
		edit.Group = group;
		_edits.Add( edit );
		return edit;
	}

	// ---- Behaviour

	void AddRule()
	{
		if ( _rules.Count >= PicassoFxThingRules.MostRules ) return;
		var rule = new PicassoFxThingRule();
		rule.When = PicassoFxThingRule.WhenActive;
		rule.Then = PicassoFxThingRule.ThenColour;
		rule.Colour = "#ff5a47";
		_rules.Add( rule );
		ShowRules();
		Tell();
	}

	void ShowRules()
	{
		_ruleList.DeleteChildren( true );
		for ( int i = 0; i < _rules.Count; i++ ) Rule( _rules[i] );
		if ( _rules.Count == 0 ) _ruleList.AddChild( new Sandbox.UI.Label( "No rules: it does what it does in the game." ) ).AddClass( "fx-entity-empty" );
	}

	// One rule's card: When (and its number), Then (and what it needs), and remove
	void Rule( PicassoFxThingRule rule )
	{
		var card = _ruleList.AddChild<Sandbox.UI.Panel>( "fx-entity-rule" );
		var whenRow = card.AddChild( new PicassoPropertyRow( "When", "fx-rule-when" ) );
		var when = whenRow.AddDropdown();
		var whens = PicassoFxThingRule.WhenNames();
		for ( int w = 0; w < whens.Count; w++ ) when.Add( w.ToString(), whens[w] );
		when.Set( rule.When.ToString(), false );
		System.Action<string> setWhen = value =>
		{
			rule.When = Index( value );
			rule.Value = DefaultValue( rule.When );
			ShowRules();
			Tell();
		};
		when.Changed = setWhen;
		System.Action remove = () =>
		{
			_rules.Remove( rule );
			ShowRules();
			Tell();
		};
		whenRow.AddControl( new PicassoIconButton( "delete", "Remove rule", "", remove ) );
		if ( PicassoFxThingRule.WhenHasValue( rule.When ) )
		{
			var aliveFor = rule.When == PicassoFxThingRule.WhenAliveFor;
			var height = rule.When == PicassoFxThingRule.WhenHeightAbove || rule.When == PicassoFxThingRule.WhenHeightBelow;
			System.Action<float> setValue = v =>
			{
				rule.Value = v;
				Tell();
			};
			Number( card, aliveFor ? "Seconds" : height ? "Height" : "Speed", aliveFor ? "s" : height ? "in" : "in/s", 0f, aliveFor ? 120f : 2000f, rule.Value, setValue );
		}

		var thenRow = card.AddChild( new PicassoPropertyRow( "Then", "fx-rule-then" ) );
		var then = thenRow.AddDropdown();
		var thens = PicassoFxThingRule.ThenNames();
		for ( int t = 0; t < thens.Count; t++ ) then.Add( t.ToString(), thens[t] );
		then.Set( rule.Then.ToString(), false );
		System.Action<string> setThen = value =>
		{
			rule.Then = Index( value );
			rule.Text = DefaultText( rule.Then );
			rule.A = rule.Then == PicassoFxThingRule.ThenColourBySpeed ? 0f : 1f;
			rule.B = 400f;
			ShowRules();
			Tell();
		};
		then.Changed = setThen;
		Needs( card, rule );
	}

	// What a then needs: colours, numbers, a way, an effect, a sound or an action
	void Needs( Sandbox.UI.Panel card, PicassoFxThingRule rule )
	{
		System.Func<string> getFirst = () => rule.Colour;
		System.Action<string> setFirst = hex =>
		{
			rule.Colour = hex;
			Tell();
		};
		System.Func<string> getSecond = () => rule.Colour2;
		System.Action<string> setSecond = hex =>
		{
			rule.Colour2 = hex;
			Tell();
		};
		System.Action<float> setA = v =>
		{
			rule.A = v;
			Tell();
		};
		System.Action<float> setB = v =>
		{
			rule.B = v;
			Tell();
		};
		System.Action<string> setText = text =>
		{
			rule.Text = text;
			Tell();
		};
		switch ( rule.Then )
		{
			case PicassoFxThingRule.ThenColour:
			case PicassoFxThingRule.ThenEffectColour:
				Swatch( card.AddChild( new PicassoPropertyRow( "Colour", "fx-rule-colour" ) ), getFirst, setFirst, "#ffffff" );
				return;
			case PicassoFxThingRule.ThenGlow:
				Number( card, "Glow", "", 0f, 1f, rule.A, setA );
				return;
			case PicassoFxThingRule.ThenColourShift:
			{
				Swatch( card.AddChild( new PicassoPropertyRow( "From", "fx-rule-from" ) ), getFirst, setFirst, "#ffffff" );
				Swatch( card.AddChild( new PicassoPropertyRow( "To", "fx-rule-to" ) ), getSecond, setSecond, "#000000" );
				Number( card, "Speed", "/s", 0.05f, 5f, rule.A, setA );
				var wayRow = card.AddChild( new PicassoPropertyRow( "Way", "fx-rule-way" ) );
				var way = wayRow.AddDropdown();
				way.Add( "pulse", "Pulse" );
				way.Add( "shift", "Shift" );
				way.Add( "rainbow", "Rainbow" );
				way.Set( rule.Text == "" ? "pulse" : rule.Text, false );
				way.Changed = setText;
				return;
			}
			case PicassoFxThingRule.ThenColourBySpeed:
				Swatch( card.AddChild( new PicassoPropertyRow( "Slow", "fx-rule-slow" ) ), getFirst, setFirst, "#ffffff" );
				Swatch( card.AddChild( new PicassoPropertyRow( "Fast", "fx-rule-fast" ) ), getSecond, setSecond, "#000000" );
				Number( card, "From", "in/s", 0f, 2000f, rule.A, setA );
				Number( card, "To", "in/s", 1f, 3000f, rule.B, setB );
				return;
			case PicassoFxThingRule.ThenPlayEffect:
			{
				System.Func<string> getEffect = () => rule.Text;
				EffectPicker( card.AddChild( new PicassoPropertyRow( "Effect", "fx-rule-effect" ) ), getEffect, setText );
				return;
			}
			case PicassoFxThingRule.ThenPlaySound:
			{
				var soundRow = card.AddChild( new PicassoPropertyRow( "Sound", "fx-rule-sound" ) );
				var sound = soundRow.AddDropdown();
				foreach ( var name in PicassoFxSounds.Names() ) sound.Add( name, PicassoFxSounds.ShortName( name ) );
				sound.Set( rule.Text, false );
				sound.Changed = setText;
				return;
			}
			case PicassoFxThingRule.ThenAction:
			{
				var doRow = card.AddChild( new PicassoPropertyRow( "Action", "fx-rule-action" ) );
				doRow.SetTip( "What the thing itself does, when it can: a balloon pops, a thruster or hoverball turns on or off, a lamp toggles, a wheel brakes" );
				var action = doRow.AddDropdown();
				foreach ( var word in PicassoFxThing.ActionWords() ) action.Add( word, word.Substring( 0, 1 ).ToUpperInvariant() + word.Substring( 1 ) );
				action.Set( rule.Text, false );
				action.Changed = setText;
				return;
			}
		}
	}

	static float DefaultValue( int when ) => when == PicassoFxThingRule.WhenAliveFor ? 5f : when == PicassoFxThingRule.WhenHeightAbove || when == PicassoFxThingRule.WhenHeightBelow ? 200f : PicassoFxThingRule.WhenHasValue( when ) ? 200f : 0f;

	static string DefaultText( int then ) => then == PicassoFxThingRule.ThenColourShift ? "pulse" : then == PicassoFxThingRule.ThenPlaySound ? "zap" : then == PicassoFxThingRule.ThenAction ? "pop" : "";

	// ---- Controls shared by both parts

	PicassoSlider Number( Sandbox.UI.Panel parent, string title, string unit, float min, float max, float value, System.Action<float> changed )
	{
		var row = parent.AddChild( new PicassoPropertyRow( title, "fx-rule-number" ) );
		var slider = row.AddSlider();
		slider.Min = min;
		slider.Max = max;
		slider.Step = max <= 5f ? 0.05f : 1f;
		slider.Decimals = max <= 5f ? 2 : 0;
		slider.Unit = unit;
		slider.Default = Math.Clamp( value, min, max );
		slider.Set( Math.Clamp( value, min, max ), false );
		slider.Changed = changed;
		return slider;
	}

	// A swatch that opens the colour picker; "" shows as <paramref name="shownWhenNone"/>, struck as made
	PicassoColourSwatch Swatch( PicassoPropertyRow row, System.Func<string> current, System.Action<string> changed, string shownWhenNone )
	{
		var swatch = new PicassoColourSwatch();
		row.AddControl( swatch );
		var now = current.Invoke();
		swatch.Show( now == "" ? shownWhenNone : now );
		swatch.SetClass( "as-made", now == "" );
		System.Action<string> picked = hex =>
		{
			var clean = PicassoFxEntityDesign.CleanColour( hex );
			if ( clean is null || clean == "" ) return;
			swatch.Show( clean );
			swatch.SetClass( "as-made", false );
			changed.Invoke( clean );
		};
		System.Action open = () =>
		{
			var from = current.Invoke();
			PicassoColourPanel.OpenBelow( swatch, from == "" ? shownWhenNone : from, picked, picked );
		};
		swatch.Clicked = open;
		return swatch;
	}

	// A dropdown of None, your saved effects and the presets; tells the chosen script ("" for None)
	void EffectPicker( PicassoPropertyRow row, System.Func<string> current, System.Action<string> changed )
	{
		var picker = row.AddDropdown();
		picker.Add( NoEffect, "None" );
		for ( int i = 0; i < _savedSources.Count; i++ ) picker.Add( SavedPrefix + i, _savedNames[i] );
		for ( int i = 0; i < _presets.Count; i++ ) picker.Add( PresetPrefix + i, _presets[i].Name );
		picker.Default = NoEffect;
		picker.Set( ChoiceOf( current.Invoke() ), false );
		System.Action<string> picked = value => changed.Invoke( SourceOf( value ) );
		picker.Changed = picked;
	}

	void Tell()
	{
		var changed = _changed;
		if ( changed is not null ) changed.Invoke( PicassoFxEntityDesign.Write( _edits, _rules ) );
	}

	// The dropdown's choice for a script: the saved effect or preset with that source, else none
	string ChoiceOf( string source )
	{
		if ( source == "" ) return NoEffect;
		for ( int i = 0; i < _savedSources.Count; i++ )
		{
			if ( _savedSources[i] == source ) return SavedPrefix + i;
		}
		for ( int i = 0; i < _presets.Count; i++ )
		{
			if ( _presets[i].Source == source ) return PresetPrefix + i;
		}
		return NoEffect;
	}

	string SourceOf( string choice )
	{
		if ( choice is null || choice.Length < 2 ) return "";
		var index = Index( choice.Substring( 1 ) );
		if ( choice.StartsWith( SavedPrefix ) ) return index >= 0 && index < _savedSources.Count ? _savedSources[index] : "";
		if ( choice.StartsWith( PresetPrefix ) ) return index >= 0 && index < _presets.Count ? _presets[index].Source : "";
		return "";
	}

	static int Index( string digits )
	{
		var n = 0;
		if ( digits is null || digits.Length == 0 || digits.Length > 6 ) return -1;
		for ( int i = 0; i < digits.Length; i++ )
		{
			var c = digits[i];
			if ( c < '0' || c > '9' ) return -1;
			n = n * 10 + (c - '0');
		}
		return n;
	}
}
