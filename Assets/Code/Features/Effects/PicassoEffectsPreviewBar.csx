/// <summary>
/// The Effects workspace's preview strip (its bottom dock while previewing): back to editing (Esc) at the far left, a
/// First person / Third person switch (V), a button for each moment an effect answers (Shoot F, Jump Space, Land L,
/// Reload R, Hit H, Kill K), Walk (W) and Sprint (S) to hold while it plays "while moving" or "while sprinting", then
/// Pause (Enter) and Play from the start. Every button names its key; a key fires it too. The moments reach only the
/// preview (<see cref="PicassoEffectsSystem.FirePreview"/>); nothing is sent to anyone.
/// </summary>
public sealed class PicassoEffectsPreviewBar : Sandbox.UI.Panel
{
	PicassoEffectsSystem _effects;
	System.Action _restart;
	PicassoSegmented _view;
	PicassoIconButton _pause;
	Sandbox.UI.Panel _walk;
	Sandbox.UI.Panel _sprint;
	List<Sandbox.UI.Panel> _buttons = new List<Sandbox.UI.Panel>();
	List<string> _keys = new List<string>();
	List<string> _moments = new List<string>();
	List<float> _firedAt = new List<float>();
	bool _walking;
	bool _sprinting;

	/// <param name="back">Back to editing.</param>
	/// <param name="restart">Plays the effect from its start.</param>
	public PicassoEffectsPreviewBar( PicassoEffectsSystem effects, System.Action back, System.Action restart )
	{
		_effects = effects;
		_restart = restart;
		AddClass( "fx-preview-bar" );
		AddChild( new PicassoIconButton( "arrow-left", "Back to editing", "Esc", back ) ).AddClass( "fx-preview-back" );

		_view = AddChild( new PicassoSegmented() );
		_view.AddClass( "fx-preview-view" );
		_view.Add( "third", "Third person", "", "The camera behind you (V)" );
		_view.Add( "first", "First person", "", "The camera in your eyes, as you see your effects in play (V)" );
		_view.Set( PicassoUiMemory.Get( "effects/preview-view", "third" ) == "first" ? "first" : "third", false );
		_view.Changed = value => PicassoUiMemory.Set( "effects/preview-view", value );

		PicassoText.Separator( this );
		Moment( "Shoot", "F", "f", "shoot" );
		Moment( "Jump", "Space", "space", "jump" );
		Moment( "Land", "L", "l", "land" );
		Moment( "Reload", "R", "r", "reload" );
		Moment( "Hit", "H", "h", "hit" );
		Moment( "Kill", "K", "k", "kill" );
		PicassoText.Separator( this );
		System.Action walk = ToggleWalk;
		_walk = Button( "Walk", "W", "Hold walking on or off: plays effects set to while moving", walk );
		System.Action sprint = ToggleSprint;
		_sprint = Button( "Sprint", "S", "Hold sprinting on or off: plays effects set to while sprinting", sprint );
		PicassoText.Separator( this );
		System.Action pause = TogglePause;
		_pause = AddChild( new PicassoIconButton( "pause", "Pause", "Enter", pause ) );
		AddChild( new PicassoIconButton( "reset", "Play from the start", "Home", restart ) );
	}

	/// <summary>Whether the camera is in your eyes.</summary>
	public bool FirstPerson => _view.Value == "first";

	// A moment's button: its word and key chip; a click or its key fires it on the preview
	void Moment( string word, string chip, string key, string moment )
	{
		System.Action fire = () => Fire( moment );
		var button = Button( word, chip, word + " now: plays what your effect does then", fire );
		_buttons.Add( button );
		_keys.Add( key );
		_moments.Add( moment );
		_firedAt.Add( -1f );
	}

	Sandbox.UI.Panel Button( string word, string chip, string tip, System.Action action )
	{
		var button = AddChild<Sandbox.UI.Panel>( "fx-fire" );
		button.AddChild( new Sandbox.UI.Label( word ) ).AddClass( "fx-fire-word" );
		button.AddChild( new Sandbox.UI.Label( chip ) ).AddClass( "fx-kbd" );
		button.Tooltip = tip + " (" + chip + ")";
		button.TooltipClass = "picasso-tooltip";
		button.AddEventListener( "onclick", action );
		return button;
	}

	/// <summary>Fires <paramref name="moment"/> on the preview, its button lit for a moment.</summary>
	public void Fire( string moment )
	{
		_effects.FirePreview( moment );
		var at = _moments.IndexOf( moment );
		if ( at < 0 ) return;
		_firedAt[at] = RealTime.Now;
		_buttons[at].SetClass( "fired", true );
	}

	void ToggleWalk()
	{
		_walking = !_walking;
		_effects.FirePreview( _walking ? "startmoving" : "stopmoving" );
		_walk.SetClass( "on", _walking );
	}

	void ToggleSprint()
	{
		_sprinting = !_sprinting;
		_effects.FirePreview( _sprinting ? "sprint" : "stopsprint" );
		_sprint.SetClass( "on", _sprinting );
	}

	void TogglePause()
	{
		var paused = !_effects.PreviewPaused;
		_effects.PreviewPaused = paused;
		_pause.SetIcon( paused ? "play" : "pause" );
		_pause.Rename( paused ? "Play" : "Pause" );
	}

	/// <summary>Back as it starts: walking and sprinting let go, playing (leaving preview, another effect).</summary>
	public void LetGo()
	{
		if ( _walking ) ToggleWalk();
		if ( _sprinting ) ToggleSprint();
		if ( _effects.PreviewPaused ) TogglePause();
	}

	/// <summary>A key while previewing; true when used.</summary>
	public bool Key( PicassoKey key )
	{
		if ( key.Ctrl || key.Alt ) return false;
		var name = key.Button;
		var at = _keys.IndexOf( name );
		if ( at >= 0 )
		{
			Fire( _moments[at] );
			return true;
		}
		if ( name == "w" ) ToggleWalk();
		else if ( name == "s" ) ToggleSprint();
		else if ( name == "enter" || name == "pad_enter" || name == "kp_enter" ) TogglePause();
		else if ( name == "home" ) _restart();
		else if ( name == "v" ) _view.Set( FirstPerson ? "third" : "first", true );
		else return false;
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		// A fired button stays lit 0.2 s
		var now = RealTime.Now;
		for ( int i = 0; i < _firedAt.Count; i++ )
		{
			if ( _firedAt[i] < 0f || now - _firedAt[i] < 0.2f ) continue;
			_firedAt[i] = -1f;
			_buttons[i].SetClass( "fired", false );
		}
	}
}
