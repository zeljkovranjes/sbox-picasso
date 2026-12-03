/// <summary>
/// The chip over another player in play (its own <c>ScreenPanel</c>, over the game, never in the menu): their name and,
/// while closed, "Hold Alt for sound"; held open (<see cref="Show"/> with open), their effect sounds' volume and an "On"
/// switch (off mutes them), kept per player in <see cref="PicassoEffectsSoundVolumes"/>. Placed by
/// <see cref="PicassoEffectsSoundChip"/> each frame.
/// </summary>
public sealed class PicassoEffectsSoundChipPanel : PanelComponent
{
	const string ControlsPath = "/Code/Core/Controls/PicassoControls.scss";
	const string StyleSheetPath = "/Code/Features/Effects/PicassoEffectsSound.scss";

	Sandbox.UI.Panel _chip;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _hint;
	Sandbox.UI.Label _key;
	Sandbox.UI.Panel _controls;
	PicassoSlider _volume;
	PicassoToggle _on;
	string _who = "";
	string _shownName = "";
	bool _shown;
	bool _open;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.StyleSheet.Load( ControlsPath );
		Panel.StyleSheet.Load( StyleSheetPath );
		Panel.AddClass( "picasso-fx-sound-screen" );
		var dark = PicassoMenuPreferences.Load().IsDark;
		Panel.SetClass( "theme-dark", dark );
		Panel.SetClass( "theme-light", !dark );

		_chip = Panel.AddChild<Sandbox.UI.Panel>( "fx-sound-chip" );
		_name = _chip.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "fx-sound-name" );
		PicassoText.Clip( _name );

		_hint = _chip.AddChild<Sandbox.UI.Panel>( "fx-sound-hint" );
		_hint.AddChild( new Sandbox.UI.Label( "Hold" ) ).AddClass( "fx-sound-words" );
		_key = _hint.AddChild( new Sandbox.UI.Label( PicassoEffectsSoundChip.HintWords ) );
		_key.AddClass( "fx-sound-key" );
		_hint.AddChild( new Sandbox.UI.Label( "for their sound" ) ).AddClass( "fx-sound-words" );

		_controls = _chip.AddChild<Sandbox.UI.Panel>( "fx-sound-controls" );
		var volumeRow = _controls.AddChild<Sandbox.UI.Panel>( "fx-sound-row" );
		volumeRow.AddChild( new Sandbox.UI.Label( "Volume" ) ).AddClass( "fx-sound-words" );
		_volume = volumeRow.AddChild( new PicassoSlider() );
		_volume.Min = 0f;
		_volume.Max = 100f;
		_volume.Step = 1f;
		_volume.Decimals = 0;
		_volume.Unit = "%";
		_volume.Default = 100f;
		System.Action<float> setVolume = SetVolume;
		_volume.Changed = setVolume;
		var onRow = _controls.AddChild<Sandbox.UI.Panel>( "fx-sound-row" );
		onRow.AddChild( new Sandbox.UI.Label( "Hear their effects" ) ).AddClass( "fx-sound-words" );
		onRow.AddChild<Sandbox.UI.Panel>( "fx-sound-spacer" ).Style.FlexGrow = 1;
		_on = onRow.AddChild( new PicassoToggle() );
		_on.Default = true;
		System.Action<bool> setOn = SetOn;
		_on.Changed = setOn;
		_controls.SetClass( "hidden", true );
	}

	/// <summary>Shows the chip at <paramref name="screen"/> (screen pixels) for player <paramref name="who"/> (a Steam id); <paramref name="open"/> shows their controls.</summary>
	public void Show( Vector2 screen, string name, string who, bool open )
	{
		if ( _chip is null ) return;
		if ( name != _shownName )
		{
			_shownName = name;
			_name.Text = name;
		}
		if ( who != _who )
		{
			_who = who;
			Read();
		}
		if ( open != _open )
		{
			_open = open;
			if ( open ) Read();
			_chip.SetClass( "open", open );
			_controls.SetClass( "hidden", !open );
			_hint.SetClass( "hidden", open );
		}
		var scale = Panel.ScaleFromScreen;
		_chip.Style.Left = Sandbox.UI.Length.Pixels( MathF.Round( screen.x * scale ) );
		_chip.Style.Top = Sandbox.UI.Length.Pixels( MathF.Round( screen.y * scale ) );
		if ( !_shown )
		{
			_shown = true;
			_chip.SetClass( "shown", true );
		}
	}

	/// <summary>Whether the chip shows now, and whether its controls do.</summary>
	public bool Shown => _shown;
	public bool Open => _shown && _open;

	public void Hide()
	{
		if ( _chip is null || !_shown && !_open ) return;
		_shown = false;
		_open = false;
		_chip.SetClass( "shown", false );
		_chip.SetClass( "open", false );
		_controls.SetClass( "hidden", true );
		_hint.SetClass( "hidden", false );
	}

	void Read()
	{
		_volume.Set( PicassoEffectsSoundVolumes.VolumeOf( _who ) * 100f, false );
		_on.Set( !PicassoEffectsSoundVolumes.IsMuted( _who ), false );
	}

	void SetVolume( float value )
	{
		if ( _who != "" ) PicassoEffectsSoundVolumes.SetVolume( _who, value / 100f );
	}

	void SetOn( bool on )
	{
		if ( _who != "" ) PicassoEffectsSoundVolumes.SetMuted( _who, !on );
	}
}
